// impresion y excel

function abrirVistaPreviaImpresion() {
    const chkActividades = document.getElementById("chkActividades")?.checked;
    const txtActividades = document.getElementById("txtSoportesInternos")?.value;

    const printPuntos = document.getElementById("printPuntosRelevantes");
    if (printPuntos) {
        puntosRelevantes.pintarEn(printPuntos);
    }

    const tablaInd = document.getElementById("tablaIndicadores");
    const printInd = document.getElementById("contenedorIndicadoresPrint");
    if (tablaInd && printInd) {
        const clonTabla = tablaInd.cloneNode(true);
        clonTabla.className = "tabla-print-indicadores";
        clonTabla.removeAttribute("id");
        printInd.innerHTML = clonTabla.outerHTML;
    }

    const printAct = document.getElementById("contenedorActividadesPrint");
    const printSoportes = document.getElementById("printSoportesInternos");

    if (printAct && printSoportes) {
        if (chkActividades && txtActividades && txtActividades.trim() !== "") {
            printSoportes.innerText = txtActividades;
            printAct.classList.remove("d-none");
        } else {
            printAct.classList.add("d-none");
        }
    }

    const modalElem = document.getElementById("modalVistaPreviaReporte");
    if (modalElem) {
        const modal = new bootstrap.Modal(modalElem);
        modal.show();
    }
}

function imprimirContenidoLimpio() {
    const seccion = document.getElementById("seccionImpresion");
    if (!seccion) {
        window.print();
        return;
    }

    const padreOriginal = seccion.parentNode;
    document.body.appendChild(seccion);

    imprimirConNombre("ReporteDiarioDeTickets");

    setTimeout(function () {
        padreOriginal.appendChild(seccion);
    }, 500);
}

// el PDF lo arma el servidor con los filtros actuales y los puntos relevantes
function descargarPdfTickets() {
    const form = document.getElementById("formPdfTickets");
    if (!form) return;

    form.elements["FechaReporte"].value = document.getElementById("fechaReporteConsulta")?.value || "";
    form.elements["FiltroSistema"].value = document.getElementById("FiltroSistema")?.value || "";
    form.elements["Busqueda"].value = document.getElementById("txtBusqueda")?.value || "";
    form.elements["PuntosRelevantes"].value = puntosRelevantes.json();
    form.submit();
}

// la libreria no escribe celdas con varios formatos, por eso se cambia la celda de la hoja 1 ya dentro del archivo
function ponerFormatoEnCelda(wb, celda, tramos, fuente) {
    const archivo = XLSX.CFB.read(new Uint8Array(XLSX.write(wb, { type: 'array', bookType: 'xlsx' })), { type: 'array' });
    const hoja = XLSX.CFB.find(archivo, '/xl/worksheets/sheet1.xml');

    const escapar = texto => texto
        .replace(/[\u0000-\u0008\u000b-\u001f]/g, '')
        .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

    const contenido = tramos.map(t =>
        `<r><rPr>${t.negritas ? '<b/>' : ''}${t.cursiva ? '<i/>' : ''}${t.subrayado ? '<u/>' : ''}` +
        `<sz val="${fuente.sz}"/><rFont val="${fuente.name}"/></rPr>` +
        `<t xml:space="preserve">${escapar(t.texto)}</t></r>`).join('');

    const xml = new TextDecoder().decode(new Uint8Array(hoja.content));
    const nuevo = xml.replace(new RegExp(`<c r="${celda}"([^>]*?) t="str"[^>]*>.*?</c>`, 's'),
        (_, antes) => `<c r="${celda}"${antes} t="inlineStr"><is>${contenido}</is></c>`);

    hoja.content = new TextEncoder().encode(nuevo);
    hoja.size = hoja.content.length;
    return XLSX.CFB.write(archivo, { type: 'array', fileType: 'zip', compression: true });
}

function descargarExcel(datos, nombre) {
    const enlace = document.createElement('a');
    enlace.href = URL.createObjectURL(new Blob([new Uint8Array(datos)], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }));
    enlace.download = nombre;
    enlace.click();
    setTimeout(() => URL.revokeObjectURL(enlace.href), 1000);
}

function exportarExcelLocal() {
    if (typeof XLSX === "undefined") {
        console.error("La librería XLSX (xlsx-js-style) no está cargada.");
        return;
    }

    try {
        const fecha = typeof fechaReporteActual !== 'undefined' ? fechaReporteActual : "Reporte";
        const wb = XLSX.utils.book_new();

        const borderNegro = {
            top: { style: 'thin', color: { rgb: '000000' } },
            bottom: { style: 'thin', color: { rgb: '000000' } },
            left: { style: 'thin', color: { rgb: '000000' } },
            right: { style: 'thin', color: { rgb: '000000' } }
        };

        const fontGeneral = { name: 'Segoe UI', sz: 9 };
        const fontHeader = { name: 'Segoe UI', sz: 9, bold: true, color: { rgb: 'FFFFFF' } };
        const fontBlackBold = { name: 'Segoe UI', sz: 8.5, bold: true, color: { rgb: '000000' } };
        const alignCenter = { vertical: 'center', horizontal: 'center' };
        const alignLeft = { vertical: 'top', horizontal: 'left', wrapText: true };

        const colorHeaderExcel = '2563eb';

        let rows = [];

        rows.push([{ v: 'REPORTE DIARIO DE TICKETS - ' + fecha, s: { font: { name: 'Segoe UI', sz: 14, bold: true, color: { rgb: '0F172A' } } } }]);
        rows.push([{ v: 'Área de Soporte Técnico', s: { font: { name: 'Segoe UI', sz: 10, italic: true, color: { rgb: '475569' } } } }]);
        rows.push([]);

        // 1. indicadores
        rows.push([{ v: '1. RESUMEN DE INDICADORES', s: { font: { name: 'Segoe UI', sz: 10, bold: true, color: { rgb: '0F172A' } } } }]);

        // encabezados copiados de la tabla de la pagina, el color depende del grupo
        const coloresGrupo = {
            'th-tickets': '8EA9DB', 'th-total': '8EA9DB', 'th-tipo': 'DB6E6E', 'th-sistemas-ext': 'A9D18E',
            'th-sistema-int': 'FFD966', 'th-origen': 'FCE4D6', 'th-escalados': 'B4A7D6', 'th-estatus': 'FFF2CC'
        };
        const colorDeEncabezado = th => coloresGrupo[[...th.classList].find(c => coloresGrupo[c])] || 'FFFFFF';
        const encabezado = (texto, color) => ({ v: texto, s: { fill: { fgColor: { rgb: color } }, font: fontBlackBold, alignment: alignCenter, border: borderNegro } });

        const filasEncabezado = document.querySelectorAll('#tablaIndicadores thead tr');
        // celdas combinadas de los encabezados (filas 5 y 6)
        const headerInd1 = [];
        const combinadasIndicadores = [];
        filasEncabezado[0].querySelectorAll('th').forEach(th => {
            const color = colorDeEncabezado(th);
            const columna = headerInd1.length;
            if (th.rowSpan > 1) combinadasIndicadores.push({ s: { r: 4, c: columna }, e: { r: 5, c: columna } });
            if (th.colSpan > 1) combinadasIndicadores.push({ s: { r: 4, c: columna }, e: { r: 4, c: columna + th.colSpan - 1 } });

            headerInd1.push(encabezado(th.textContent.replace(/\s+/g, " ").trim(), color));
            for (let i = 1; i < th.colSpan; i++) headerInd1.push(encabezado('', color));
        });
        rows.push(headerInd1);

        const headerInd2 = [encabezado('', '8EA9DB'), encabezado('', '8EA9DB')];
        filasEncabezado[1].querySelectorAll('th').forEach(th => headerInd2.push(encabezado(th.textContent.replace(/\s+/g, " ").trim(), colorDeEncabezado(th))));
        rows.push(headerInd2);

        const tablaIndHTML = document.getElementById('tablaIndicadores');
        if (tablaIndHTML) {
            const bodyRows = tablaIndHTML.querySelectorAll('tbody tr');
            bodyRows.forEach(tr => {
                let rowData = [];
                tr.querySelectorAll('td').forEach((td, idx) => {
                    const textVal = td.innerText.trim();
                    const numVal = !isNaN(textVal) && textVal !== '' ? Number(textVal) : textVal;
                    const isLabelCol = idx < 2;
                    rowData.push({
                        v: numVal,
                        s: {
                            fill: { fgColor: { rgb: isLabelCol ? 'D9E1F2' : 'FFFFFF' } },
                            font: isLabelCol ? fontBlackBold : fontGeneral,
                            alignment: alignCenter,
                            border: borderNegro
                        }
                    });
                });
                rows.push(rowData);
            });
        }

        rows.push([]);

        // 2. puntos relevantes
        const tramosPuntos = puntosRelevantes.tramos();
        if (!tramosPuntos.length) tramosPuntos.push({ texto: 'Sin observaciones registradas.' });
        const txtPuntos = tramosPuntos.map(t => t.texto).join('');
        rows.push([{ v: '2. PUNTOS RELEVANTES DEL DÍA', s: { font: { name: 'Segoe UI', sz: 10, bold: true, color: { rgb: '0F172A' } } } }]);
        rows.push([{ v: txtPuntos, s: { font: fontGeneral, alignment: { wrapText: true, vertical: 'top' }, fill: { fgColor: { rgb: 'F1F5F9' } }, border: borderNegro } }]);
        const filaPuntos = rows.length;
        rows.push([]);

        // 3. actividades adicionales
        const chkActividades = document.getElementById("chkActividades")?.checked;
        const txtActividades = document.getElementById("txtSoportesInternos")?.value;
        if (chkActividades && txtActividades) {
            rows.push([{ v: '3. SOPORTES INTERNOS / ACTIVIDADES ADICIONALES', s: { font: { name: 'Segoe UI', sz: 10, bold: true, color: { rgb: '0F172A' } } } }]);
            rows.push([{ v: txtActividades, s: { font: fontGeneral, alignment: { wrapText: true, vertical: 'top' }, fill: { fgColor: { rgb: 'F1F5F9' } }, border: borderNegro } }]);
            rows.push([]);
        }

        // 4. detalle completo
        rows.push([{ v: 'DETALLE COMPLETO DE TICKETS', s: { font: { name: 'Segoe UI', sz: 10, bold: true, color: { rgb: '0F172A' } } } }]);

        // mismo orden de columnas que el reporte que se hacia a mano en excel
        const headersDetalle = [
            'Fecha de apertura del Ticket', 'Fecha de Solución', 'Hora del reporte', 'No. de Cliente', 'Nombre del Cliente',
            'Ejecutivo', 'Ticket', 'Estatus', 'Contacto', 'Sistema', 'Entrada', 'Tipo',
            'Descripción', 'Comentarios', 'Solución', 'Escalado', 'Área Escalada'
        ];
        rows.push(headersDetalle.map(h => ({
            v: h,
            s: { fill: { fgColor: { rgb: colorHeaderExcel } }, font: fontHeader, alignment: { ...alignCenter, wrapText: true }, border: borderNegro }
        })));

        // yyyy-MM-dd -> dd/MM/yyyy
        const fechaCorta = (valor) => valor ? valor.split('-').reverse().join('/') : '';

        const tablaDetalleHTML = document.getElementById('tablaDetalleTickets');
        if (tablaDetalleHTML) {
            const trs = tablaDetalleHTML.querySelectorAll('tbody tr[data-id]');
            trs.forEach((tr, rowIdx) => {
                const bgRow = rowIdx % 2 === 0 ? 'FFFFFF' : 'F8FAFC';
                const d = tr.dataset;
                const estatus = d.estatus || '';

                const celda = (valor, font = fontGeneral, alineacion = alignCenter) =>
                    ({ v: valor || '', s: { fill: { fgColor: { rgb: bgRow } }, font: font, alignment: alineacion, border: borderNegro } });

                rows.push([
                    celda(fechaCorta(d.fechaentrada)),
                    celda(fechaCorta(d.fechasolucion)),
                    celda(d.hora),
                    celda(d.clavecliente),
                    celda(d.cliente, fontBlackBold),
                    celda(d.ejecutivo),
                    celda(d.numticket, fontBlackBold),
                    {
                        v: estatus,
                        s: {
                            fill: { fgColor: { rgb: estatus === 'Cerrado' ? 'DCFCE7' : 'FEF9C3' } },
                            font: { name: 'Segoe UI', sz: 8.5, bold: true, color: { rgb: estatus === 'Cerrado' ? '166534' : '854D0E' } },
                            alignment: alignCenter,
                            border: borderNegro
                        }
                    },
                    celda(d.reporto),
                    celda(normalizarSistema(d.sistema), fontBlackBold),
                    celda(d.origen),
                    celda(d.tipo),
                    celda(d.descripcion, fontGeneral, alignLeft),
                    celda(d.comentarios, fontGeneral, alignLeft),
                    celda(d.solucion, fontGeneral, alignLeft),
                    celda(d.escalado === 'true' ? 'Sí' : 'No'),
                    celda(d.areaescalada || 'Ninguna')
                ]);
            });
        }

        const ws = XLSX.utils.aoa_to_sheet(rows);

        ws['!merges'] = [
            { s: { r: 3, c: 0 }, e: { r: 3, c: headerInd2.length - 1 } },
            ...combinadasIndicadores,
            { s: { r: 9, c: 0 }, e: { r: 9, c: 16 } },
            { s: { r: 10, c: 0 }, e: { r: 10, c: 16 } }
        ];

        ws['!cols'] = [
            { wch: 12 },
            { wch: 12 },
            { wch: 11 },
            { wch: 10 },
            { wch: 26 },
            { wch: 18 },
            { wch: 8 },
            { wch: 10 },
            { wch: 18 },
            { wch: 14 },
            { wch: 9 },
            { wch: 10 },
            { wch: 45 },
            { wch: 45 },
            { wch: 45 },
            { wch: 9 },
            { wch: 13 }
        ];

        // Excel no ajusta solo el alto de las celdas combinadas; a lo ancho caben unos 280 caracteres (409 es el alto maximo)
        const renglonesPuntos = txtPuntos.split('\n').reduce((total, r) => total + Math.max(1, Math.ceil(r.length / 280)), 0);
        ws['!rows'] = [];
        ws['!rows'][filaPuntos - 1] = { hpt: Math.min(409, renglonesPuntos * 13 + 4) };

        XLSX.utils.book_append_sheet(wb, ws, 'Reporte Diario');

        // hoja 2: concentrado por sistema, mismas columnas que la pantalla
        const ws2_rows = [];
        ws2_rows.push([{ v: 'CONCENTRADO DE TICKETS POR SISTEMA - ' + fecha, s: { font: { name: 'Segoe UI', sz: 12, bold: true, color: { rgb: '0F172A' } } } }]);
        ws2_rows.push([]);

        const headersWs2 = [
            'Sistema', 'Total',
            'Incidencias', 'Servicios', 'Otros (Ajuste/Mejora)',
            'Teléfono', 'Correo', 'Interno',
            'Tiempo y forma', 'Atrasados', 'En curso',
            '% en tiempo'
        ];
        ws2_rows.push(headersWs2.map(h => ({ v: h, s: { fill: { fgColor: { rgb: colorHeaderExcel } }, font: fontHeader, alignment: { ...alignCenter, wrapText: true }, border: borderNegro } })));

        // columnas de estatus con los colores de la grafica
        const colorEstatusColumna = {
            8: colorPaleta('--estatus-tiempo'),
            9: colorPaleta('--estatus-atrasado'),
            10: colorPaleta('--estatus-encurso')
        };
        const sinGato = (color) => (color || '#FFFFFF').replace('#', '').toUpperCase();

        const filasConcentrado = document.querySelectorAll('#tablaConcentradoSistema tbody tr.fila-concentrado, #tablaConcentradoSistema tfoot tr');
        filasConcentrado.forEach((tr, rowIdx) => {
            const esTotal = tr.parentElement.tagName === 'TFOOT';
            const bgRow = esTotal ? 'E2E8F0' : (rowIdx % 2 === 0 ? 'FFFFFF' : 'F8FAFC');
            const sistema = tr.dataset.sistema || 'TOTAL';

            const rData = [...tr.querySelectorAll('td')].map((td, colIdx) => {
                const txt = td.innerText.trim();
                const estilo = { fill: { fgColor: { rgb: bgRow } }, font: esTotal ? fontBlackBold : fontGeneral, alignment: alignCenter, border: borderNegro };

                if (colIdx === 0) {
                    if (!esTotal) {
                        estilo.fill = { fgColor: { rgb: sinGato(colorSistema(sistema)) } };
                        estilo.font = { ...fontBlackBold, color: { rgb: sinGato(colorTextoSistema(sistema)) } };
                    }
                    return { v: sistema, s: estilo };
                }

                if (colIdx === 11) {
                    return txt.endsWith('%')
                        ? { v: Number(txt.replace('%', '')) / 100, t: 'n', z: '0%', s: estilo }
                        : { v: '—', s: estilo };
                }

                const valor = (txt === '—' || txt === '') ? 0 : Number(txt);
                if (colorEstatusColumna[colIdx] && valor > 0 && !esTotal) {
                    estilo.fill = { fgColor: { rgb: sinGato(colorEstatusColumna[colIdx]) } };
                    estilo.font = fontBlackBold;
                }
                return { v: valor, t: 'n', s: estilo };
            });

            ws2_rows.push(rData);
        });

        const wsConcentrado = XLSX.utils.aoa_to_sheet(ws2_rows);
        wsConcentrado['!cols'] = [
            { wch: 24 }, { wch: 8 },
            { wch: 12 }, { wch: 11 }, { wch: 14 },
            { wch: 11 }, { wch: 9 }, { wch: 9 },
            { wch: 15 }, { wch: 11 }, { wch: 10 },
            { wch: 12 }
        ];

        XLSX.utils.book_append_sheet(wb, wsConcentrado, 'Concentrado por Sistema');

        const nombreArchivo = nombreReporte("ReporteDiarioDeTickets") + ".xlsx";
        descargarExcel(ponerFormatoEnCelda(wb, `A${filaPuntos}`, tramosPuntos, fontGeneral), nombreArchivo);
    } catch (err) {
        console.error('Error al exportar Excel estilizado:', err);
        alert('Ocurrió un error al generar la exportación a Excel.');
    }
}

// registro de tickets

// correo de cada persona del cliente elegido, para llenarlo al elegirla
let correosContacto = {};

async function cambiarCliente(elem) {
    const combo = document.getElementById("ddlContactos").tomselect;
    combo.clear(true);
    combo.clearOptions();
    correosContacto = {};
    document.getElementById("txtCorreoReporto").value = "";
    document.getElementById("btnNuevaPersona").disabled = !elem.value;

    if (!elem.value) return;

    try {
        const res = await fetch(`?handler=ContactosPorCliente&clienteId=${elem.value}`);
        const contactos = await res.json();
        contactos.forEach(c => agregarContacto(c.nombreContacto, c.correo));
    } catch (err) {
        console.error("Error al obtener los contactos:", err);
    }
}

function agregarContacto(nombre, correo) {
    correosContacto[nombre] = correo || "";
    document.getElementById("ddlContactos").tomselect.addOption({ value: nombre, text: nombre });
}

// al elegirla se dispara cambiarContacto y se llena el correo
function elegirContacto(nombre) {
    document.getElementById("ddlContactos").tomselect.setValue(nombre);
}

function cambiarContacto(elem) {
    document.getElementById("txtCorreoReporto").value = correosContacto[elem.value] || "";
}

// el numero de ticket son 4 digitos y no se puede repetir
function marcarFolio(mensaje) {
    const input = document.getElementById("regNumeroTicket");
    input.classList.toggle("is-invalid", !!mensaje);
    input.setCustomValidity(mensaje);
    document.getElementById("msgNumeroTicket").textContent = mensaje;
}

async function revisarNumeroTicket() {
    const input = document.getElementById("regNumeroTicket");
    input.value = input.value.replace(/\D/g, "").slice(0, 4);
    const numero = input.value;

    marcarFolio("");
    if (numero.length < 4) return;

    try {
        const res = await fetch(`?handler=ExisteTicket&numero=${numero}`);
        const data = await res.json();
        // si mientras tanto cambio el numero se ignora esta respuesta
        if (input.value !== numero) return;
        if (data.existe) marcarFolio(`Ya existe un ticket con el número ${numero}.`);
    } catch (err) {
        console.error("Error al revisar el número de ticket:", err);
    }
}

function inicializarNumeroTicket() {
    const input = document.getElementById("regNumeroTicket");
    if (!input) return;

    input.addEventListener("input", revisarNumeroTicket);

    // con menos de 4 digitos el navegador no deja guardar; aqui solo se resalta
    input.addEventListener("invalid", () => {
        if (input.value.length < 4) marcarFolio("El número de ticket debe tener 4 dígitos.");
    });
}

// los modales de nuevo cliente y nueva persona se abren en lugar del ticket
// y al cerrarse regresan a el con lo que ya se habia capturado
let volverATicket = false;

function abrirSubmodal(idModal) {
    volverATicket = true;
    document.getElementById("txtPersonaClienteId").value = document.getElementById("ddlClientes").value;
    bootstrap.Modal.getInstance(document.getElementById("modalNuevoTicket")).hide();
    bootstrap.Modal.getOrCreateInstance(document.getElementById(idModal)).show();
}

// alGuardar recibe la respuesta del servidor para elegir lo nuevo en el ticket
function inicializarSubmodal(idModal, alGuardar) {
    const modal = document.getElementById(idModal);
    if (!modal) return;
    const form = modal.querySelector("form");
    const msg = modal.querySelector(".msg-submodal");

    modal.addEventListener("shown.bs.modal", () => form.querySelector("input:not([type=hidden])").focus());
    modal.addEventListener("hidden.bs.modal", () => {
        form.reset();
        msg.classList.add("d-none");
        if (volverATicket) {
            volverATicket = false;
            bootstrap.Modal.getOrCreateInstance(document.getElementById("modalNuevoTicket")).show();
        }
    });

    form.addEventListener("submit", async (e) => {
        e.preventDefault();
        try {
            const res = await fetch(form.action, { method: "POST", body: new FormData(form) });
            const data = await res.json();
            if (!data.success) {
                msg.textContent = data.message;
                msg.classList.remove("d-none");
                return;
            }
            await alGuardar(data);
            bootstrap.Modal.getInstance(modal).hide();
        } catch (err) {
            msg.textContent = "Ocurrió un error al guardar.";
            msg.classList.remove("d-none");
        }
    });
}

function inicializarSubmodales() {
    // el cliente nuevo queda elegido junto con su usuario
    inicializarSubmodal("modalNuevoCliente", async (data) => {
        const ddlClientes = document.getElementById("ddlClientes");
        ddlClientes.tomselect.addOption({ value: String(data.id), text: `${data.clave} - ${data.nombre}` });
        ddlClientes.tomselect.setValue(String(data.id), true);
        await cambiarCliente(ddlClientes);
        elegirContacto(data.usuario);
    });

    inicializarSubmodal("modalNuevaPersona", (data) => {
        agregarContacto(data.usuario, data.correo);
        elegirContacto(data.usuario);
    });
}

// el area solo se pide cuando se escala
function cambiarEscalado(elem) {
    const escala = elem.value === "true";
    const area = document.getElementById("regAreaEscalada");
    document.getElementById("boxAreaEscalada").classList.toggle("d-none", !escala);
    area.required = escala;
    if (!escala) area.tomselect.clear(true);
}

// hoy en yyyy-MM-dd con la hora local, no UTC
function fechaLocalHoy() {
    const hoy = new Date();
    const mes = String(hoy.getMonth() + 1).padStart(2, "0");
    const dia = String(hoy.getDate()).padStart(2, "0");
    return `${hoy.getFullYear()}-${mes}-${dia}`;
}

function normalizarSistema(sistema) {
    return (sistema || "").trim();
}

function evaluarFechaSolucionNuevo(estatus) {
    const inputFecha = document.getElementById("regFechaSolucion");
    if (!inputFecha) return;

    if (estatus === "Cerrado") {
        inputFecha.removeAttribute("disabled");
        if (!inputFecha.value) {
            inputFecha.value = fechaLocalHoy();
        }
    } else {
        inputFecha.setAttribute("disabled", "true");
        inputFecha.value = "";
    }
}

function evaluarFechaSolucion(estatus) {
    const inputFecha = document.getElementById("editFechaSolucion");
    if (!inputFecha) return;

    if (estatus === "Cerrado") {
        inputFecha.removeAttribute("disabled");
        if (!inputFecha.value) {
            inputFecha.value = fechaLocalHoy();
        }
    } else {
        inputFecha.setAttribute("disabled", "true");
        inputFecha.value = "";
    }
}

function evaluarAreaEscaladaEdit(valorEscalado) {
    const boxArea = document.getElementById("boxEditAreaEscalada");
    const selectArea = document.getElementById("editAreaEscalada");

    if (!boxArea) return;

    if (valorEscalado === "true" || valorEscalado === true) {
        boxArea.classList.remove("d-none");
    } else {
        boxArea.classList.add("d-none");
        selectArea.tomselect.clear(true);
    }
}

// pone el valor en un combo sin disparar su onchange
function ponerValor(idSelect, valor) {
    document.getElementById(idSelect).tomselect.setValue(valor, true);
}

// sistema deshabilitado que se agrego para mostrar el ticket abierto
let sistemaAgregado = null;

function abrirModalDetalleDesdeFila(filaElem) {
    const id = filaElem.dataset.id;
    const fechaEntrada = filaElem.dataset.fechaentrada;
    const hora = filaElem.dataset.hora;
    const numTicket = filaElem.dataset.numticket;
    const cliente = filaElem.dataset.cliente;
    const reporto = filaElem.dataset.reporto;
    const ejecutivo = filaElem.dataset.ejecutivo;
    const sistema = filaElem.dataset.sistema;
    const tipo = filaElem.dataset.tipo;
    const estatus = filaElem.dataset.estatus;
    const escalado = filaElem.dataset.escalado;
    const areaEscalada = filaElem.dataset.areaescalada;
    const fechaSolucion = filaElem.dataset.fechasolucion;
    const descripcion = filaElem.dataset.descripcion;
    const comentarios = filaElem.dataset.comentarios;
    const solucion = filaElem.dataset.solucion;

    document.getElementById("editTicketId").value = id;
    document.getElementById("lblNumTicket").textContent = "#" + numTicket;
    document.getElementById("editFechaEntrada").value = fechaEntrada || "";

    const inputHora = document.getElementById("editHora");
    if (inputHora) {
        inputHora.value = convertir12a24(hora);
    }

    seleccionarClienteDetalle(cliente, reporto);
    ponerValor("editEjecutivo", ejecutivo || "");

    // si el sistema ya no se puede elegir el ticket conserva su nombre
    const comboSistema = document.getElementById("editSistema").tomselect;
    const valorSistema = normalizarSistema(sistema);
    if (sistemaAgregado) comboSistema.removeOption(sistemaAgregado);
    sistemaAgregado = comboSistema.options[valorSistema] ? null : valorSistema;
    if (sistemaAgregado) comboSistema.addOption({ value: valorSistema, text: valorSistema });
    comboSistema.setValue(valorSistema, true);
    aplicarColorSelectSistema(document.getElementById("editSistema"));

    ponerValor("editTipo", tipo || "Servicio");
    ponerValor("editEstatus", estatus || "En curso");

    const categoria = filaElem.dataset.categoria || "";
    cargarCategorias(comboEditCategoria, valorSistema);
    // si ya tenia categoria no se puede quedar sin ella al cambiar de sistema
    document.getElementById("editCategoria").required = !!categoria;
    if (categoria) comboEditCategoria.addOption({ value: categoria, text: categoria });
    ponerValor("editCategoria", categoria);

    const subcategoria = filaElem.dataset.subcategoria || "";
    cargarSubcategorias(comboEditCategoria);
    document.getElementById("editSubcategoria").required = !!subcategoria;
    if (subcategoria) comboEditSubcategoria.addOption({ value: subcategoria, text: subcategoria });
    ponerValor("editSubcategoria", subcategoria);

    const esEscalado = (escalado === "true");
    ponerValor("editEscalado", esEscalado ? "true" : "false");
    ponerValor("editAreaEscalada", areaEscalada || "");
    evaluarAreaEscaladaEdit(esEscalado);

    const inputFecha = document.getElementById("editFechaSolucion");
    if (inputFecha) inputFecha.value = fechaSolucion || "";
    evaluarFechaSolucion(estatus);

    document.getElementById("txtDetalleDescripcion").value = descripcion || "";
    document.getElementById("txtDetalleComentarios").value = comentarios || "";
    document.getElementById("txtDetalleSolucion").value = solucion || "";

    const esAdmin = (typeof rolUsuario !== 'undefined' && rolUsuario === "Admin");
    const ejecutivoMinus = (ejecutivo || "").toLowerCase();
    const esMio = (typeof usuarioSesion !== 'undefined' && ejecutivoMinus === usuarioSesion.toLowerCase())
        || (typeof nombreSesion !== 'undefined' && nombreSesion !== "" && ejecutivoMinus === nombreSesion.toLowerCase());
    const estaAbierto = (estatus !== "Cerrado");

    const campos = [
        "editFechaEntrada", "editHora", "editCliente", "editReporto", "editEjecutivo", "editSistema",
        "editTipo", "editCategoria", "editSubcategoria", "editEstatus", "editEscalado", "editAreaEscalada",
        "txtDetalleDescripcion", "txtDetalleComentarios", "txtDetalleSolucion"
    ];

    const btnGuardar = document.getElementById("btnGuardarCambios");

    // sin permiso Editar solo se consulta; el Admin edita todo y los demas solo sus tickets abiertos
    const editable = permisoEditarTickets && (esAdmin || (estaAbierto && esMio));

    if (editable) {
        campos.forEach(idCampo => {
            const el = document.getElementById(idCampo);
            if (el) {
                el.removeAttribute("readonly");
                el.removeAttribute("disabled");
            }
        });
        if (btnGuardar) btnGuardar.classList.remove("d-none");
    } else {
        campos.forEach(idCampo => {
            const el = document.getElementById(idCampo);
            if (el) {
                if (el.tagName === "SELECT") el.setAttribute("disabled", "true");
                else el.setAttribute("readonly", "true");
            }
        });
        if (inputFecha) inputFecha.setAttribute("disabled", "true");
        if (btnGuardar) btnGuardar.classList.add("d-none");
    }

    // los combos se bloquean junto con los demas campos
    campos.forEach(idCampo => {
        const combo = document.getElementById(idCampo).tomselect;
        if (combo) editable ? combo.enable() : combo.disable();
    });
    if (!categoria) comboEditSubcategoria.disable();

    const modalElem = document.getElementById("modalDetalleTicket");
    if (modalElem) {
        bootstrap.Modal.getOrCreateInstance(modalElem).show();
    }
}

let comboNuevoCliente = null;
let comboEditCliente = null;
let comboEditReporto = null;
let comboNuevoCategoria = null;
let comboEditCategoria = null;
let comboNuevoSubcategoria = null;
let comboEditSubcategoria = null;

// convierte un <select> en combo donde se puede escribir para buscar
function crearComboBuscable(select, opciones) {
    if (!select || typeof TomSelect === 'undefined') return null;

    return new TomSelect(select, Object.assign({
        maxOptions: null,
        allowEmptyOption: false,
        dropdownParent: 'body',
        // al elegir se quita el cursor de busqueda, si no queda un renglon de mas
        onItemAdd() { this.blur(); },
        render: {
            no_results: () => '<div class="no-results">Sin coincidencias</div>'
        }
    }, opciones));
}

function inicializarCombosCliente() {
    comboNuevoCliente = crearComboBuscable(document.getElementById('ddlClientes'), {
        placeholder: 'Escribe para buscar el cliente...'
    });

    const selectEditCliente = document.getElementById('editCliente');
    comboEditCliente = crearComboBuscable(selectEditCliente, {
        placeholder: 'Escribe para buscar el cliente...'
    });

    // se puede escribir un nombre que no este en los contactos
    comboEditReporto = crearComboBuscable(document.getElementById('editReporto'), {
        placeholder: 'Escribe o elige quien reporta...',
        create: true,
        createOnBlur: true,
        render: {
            option_create: (data, escape) => `<div class="create">+ Usar "<strong>${escape(data.input)}</strong>"</div>`,
            no_results: () => '<div class="no-results">Sin coincidencias</div>'
        }
    });

    // al cambiar de empresa se quita la persona y se cargan los contactos de la nueva
    if (comboEditCliente) {
        comboEditCliente.on('change', (valor) => cargarContactosDetalle(idClienteDetalle(valor), ''));
    }

    // categoria y subcategoria: se elige una que ya existe o se escribe una nueva.
    // si lo escrito ya existe con otras mayusculas o espacios, se avisa y se elige la existente
    const opcionesCatalogo = (tipo, placeholder) => ({
        placeholder,
        createOnBlur: true,
        create(texto, callback) {
            const nombre = normalizarCategoria(texto);
            const existente = categoriaExistente(this, nombre);
            avisarCategoria(this, existente ? `La ${tipo} "${existente}" ya existe, se eligió esa.` : '');
            if (existente) {
                this.setValue(existente);
                callback();
            } else {
                callback({ value: nombre, text: nombre });
            }
        },
        onType() { avisarCategoria(this, ''); },
        render: {
            option_create(data, escape) {
                const existente = categoriaExistente(this, data.input);
                return existente
                    ? `<div class="create">Ya existe "<strong>${escape(existente)}</strong>"</div>`
                    : `<div class="create">+ Nueva ${tipo} "<strong>${escape(normalizarCategoria(data.input))}</strong>"</div>`;
            },
            no_results: () => '<div class="no-results">Sin coincidencias</div>'
        }
    });
    const opcionesCategoria = opcionesCatalogo('categoría', 'Primero elige el sistema');
    const opcionesSubcategoria = opcionesCatalogo('subcategoría', 'Primero elige la categoría');
    comboNuevoCategoria = crearComboBuscable(document.getElementById('regCategoria'), opcionesCategoria);
    comboEditCategoria = crearComboBuscable(document.getElementById('editCategoria'), opcionesCategoria);
    comboNuevoSubcategoria = crearComboBuscable(document.getElementById('regSubcategoria'), opcionesSubcategoria);
    comboEditSubcategoria = crearComboBuscable(document.getElementById('editSubcategoria'), opcionesSubcategoria);

    // cada categoria sabe cual es su combo de subcategorias
    comboNuevoCategoria.comboSub = comboNuevoSubcategoria;
    comboEditCategoria.comboSub = comboEditSubcategoria;
    [comboNuevoCategoria, comboEditCategoria].forEach(combo =>
        combo.on('change', () => cargarSubcategorias(combo)));

    // los demas combos de los modales con el mismo diseño
    document.querySelectorAll('.modal-ticket select.form-select:not(.tomselected)').forEach(select => {
        crearComboBuscable(select, { placeholder: select.querySelector('option[value=""]')?.textContent });
    });
}

// cambia las opciones del combo y lo bloquea si todavia no se puede usar
function llenarCombo(combo, nombres, habilitado, placeholder) {
    combo.clear(true);
    combo.clearOptions();
    avisarCategoria(combo, '');
    nombres.forEach(nombre => combo.addOption({ value: nombre, text: nombre }));

    combo.settings.placeholder = placeholder;
    combo.inputState();
    habilitado ? combo.enable() : combo.disable();
}

// deja en el combo solo las categorias del sistema; sin sistema queda bloqueado
function cargarCategorias(combo, sistema) {
    combo.idSistema = claveSistema(sistema);
    const nombres = categoriasTicket.filter(c => c.idSistema === combo.idSistema).map(c => c.nombre);

    llenarCombo(combo, nombres, !!sistema, sistema ? 'Elige o escribe una categoría...' : 'Primero elige el sistema');
    cargarSubcategorias(combo);
}

// subcategorias de la categoria elegida. Solo es obligatoria si la categoria tiene alguna
function cargarSubcategorias(comboCategoria) {
    const combo = comboCategoria.comboSub;
    const nombre = comboCategoria.getValue();
    const categoria = categoriasTicket.find(c => c.idSistema === comboCategoria.idSistema && c.nombre === nombre);
    const nombres = categoria ? categoria.subcategorias : [];

    combo.input.required = nombres.length > 0;
    llenarCombo(combo, nombres, !!nombre,
        !nombre ? 'Primero elige la categoría' : nombres.length ? 'Elige o escribe una subcategoría...' : 'Opcional, escribe una nueva...');
}

function cambiarSistema(selectSistema, comboCategoria) {
    aplicarColorSelectSistema(selectSistema);
    cargarCategorias(comboCategoria, selectSistema.value);
}

// igual que CategoriaTicket.Normalizar del servidor
function normalizarCategoria(texto) {
    return (texto || '').trim().replace(/\s+/g, ' ');
}

// categoria del combo que es la misma sin importar mayusculas ni espacios
function categoriaExistente(combo, texto) {
    const buscado = normalizarCategoria(texto).toLowerCase();
    return Object.keys(combo.options).find(valor => valor.toLowerCase() === buscado);
}

function avisarCategoria(combo, mensaje) {
    const aviso = combo.wrapper.parentElement.querySelector('.aviso-categoria');
    aviso.textContent = mensaje;
    aviso.classList.toggle('d-none', !mensaje);
}

function idClienteDetalle(nombreCliente) {
    const opcion = [...document.querySelectorAll('#editCliente option')].find(o => o.value === nombreCliente);
    return opcion ? opcion.dataset.id || '' : '';
}

async function cargarContactosDetalle(clienteId, reportoActual) {
    if (!comboEditReporto) return;

    comboEditReporto.clear(true);
    comboEditReporto.clearOptions();

    if (clienteId) {
        try {
            const respuesta = await fetch(`?handler=ContactosPorCliente&clienteId=${clienteId}`);
            const contactos = await respuesta.json();
            contactos.forEach(c => comboEditReporto.addOption({ value: c.nombreContacto, text: c.nombreContacto }));
        } catch (error) {
            console.error('Error al obtener los contactos:', error);
        }
    }

    if (reportoActual) {
        comboEditReporto.addOption({ value: reportoActual, text: reportoActual });
        comboEditReporto.setValue(reportoActual, true);
    }
}

// pone cliente y persona sin que se borre la persona al cambiar el cliente
function seleccionarClienteDetalle(cliente, reporto) {
    if (!comboEditCliente) {
        document.getElementById('editCliente').value = cliente || '';
        document.getElementById('editReporto').value = reporto || '';
        return;
    }

    if (cliente && !comboEditCliente.options[cliente]) {
        comboEditCliente.addOption({ value: cliente, text: cliente });
    }
    comboEditCliente.setValue(cliente || '', true);
    cargarContactosDetalle(idClienteDetalle(cliente), reporto || '');
}

// color de la paleta de reporte-tickets.css
function colorPaleta(nombreVariable) {
    return getComputedStyle(document.documentElement).getPropertyValue(nombreVariable).trim();
}

// igual que ClaseSistema del servidor: el id del catalogo o "otro" si ya no existe
function claveSistema(sistema) {
    const valor = normalizarSistema(sistema).toUpperCase();
    const encontrado = (window.catalogoSistemas || []).find(s => s.nombre.toUpperCase() === valor);
    return encontrado ? encontrado.id : 'otro';
}

function colorSistema(sistema) {
    return colorPaleta(`--sis-${claveSistema(sistema)}`);
}

function colorTextoSistema(sistema) {
    return colorPaleta(`--sis-${claveSistema(sistema)}-texto`);
}

// con combo el color va en su contenedor, que es lo que se ve
function aplicarColorSelectSistema(selectElement) {
    if (!selectElement) return;
    const destino = selectElement.tomselect ? selectElement.tomselect.wrapper : selectElement;

    [...destino.classList]
        .filter(clase => clase.startsWith('badge-sistema-'))
        .forEach(clase => destino.classList.remove(clase));

    if (selectElement.value) destino.classList.add(`badge-sistema-${claveSistema(selectElement.value)}`);
}

window.chartSistemasInstance = null;
window.chartEstatusInstance = null;

document.addEventListener('DOMContentLoaded', function () {
    // los filtros se mandan solos al cambiar
    const formFiltros = document.getElementById('formFiltros');
    if (formFiltros) {
        const inputsFiltro = formFiltros.querySelectorAll('select, input[type="date"]');
        inputsFiltro.forEach(input => {
            input.addEventListener('change', () => {
                formFiltros.submit();
            });
        });

        inicializarBuscador(formFiltros);
    }

    document.getElementById('chkVerMes')?.addEventListener('change', cargarTicketsDelMes);
    document.getElementById('mesTickets')?.addEventListener('change', cargarTicketsDelMes);
    document.getElementById('txtClienteMes')?.addEventListener('input', filtrarMesPorCliente);

    const regSys = document.getElementById('regSistema');
    const editSys = document.getElementById('editSistema');
    if (regSys) aplicarColorSelectSistema(regSys);
    if (editSys) aplicarColorSelectSistema(editSys);

    inicializarCombosCliente();
    inicializarNumeroTicket();
    inicializarSubmodales();

    // los puntos relevantes se guardan en el navegador por fecha consultada
    const inputFecha = document.getElementById("fechaReporteConsulta");
    if (inputFecha) puntosRelevantes.iniciar(`sigesti_puntos_${inputFecha.value}`);

    const btnGenerar = document.getElementById("btnGenerarReporte");
    if (btnGenerar) btnGenerar.addEventListener("click", abrirVistaPreviaImpresion);

    const btnExcel = document.getElementById("btnExportarExcel");
    if (btnExcel) btnExcel.addEventListener("click", exportarExcelLocal);

    // hora actual por defecto en el ticket nuevo
    const modalNuevoElem = document.getElementById("modalNuevoTicket");
    if (modalNuevoElem) {
        modalNuevoElem.addEventListener("show.bs.modal", function () {
            const regHoraInput = document.getElementById("regHora");
            if (regHoraInput && !regHoraInput.value) {
                const ahora = new Date();
                const hh = String(ahora.getHours()).padStart(2, "0");
                const mm = String(ahora.getMinutes()).padStart(2, "0");
                regHoraInput.value = `${hh}:${mm}`;
            }
        });
    }

    if (typeof Chart !== 'undefined' && typeof ChartDataLabels !== 'undefined') {
        Chart.register(ChartDataLabels);
    }

    inicializarGraficasConcentrado();
    inicializarFiltroPorSistema();
});

// colores de las graficas segun el tema oscuro o claro
function temaGrafica() {
    return document.documentElement.getAttribute('data-tema') === 'claro'
        ? { texto: '#0f172a', rejilla: 'rgba(15, 23, 42, 0.1)', borde: '#ffffff' }
        : { texto: '#e2e8f0', rejilla: 'rgba(255, 255, 255, 0.1)', borde: '#111c33' };
}

function porcentajeDe(valor, datos) {
    const total = datos.reduce((suma, n) => suma + n, 0);
    return total === 0 ? 0 : Math.round(valor * 100 / total);
}

// total en el centro de la dona; con la leyenda a la derecha se deja el mismo espacio a la izquierda para que quede centrada
const pluginCentrarDona = {
    id: 'centrarDona',
    afterLayout(chart) {
        const leyenda = chart.legend;
        if (!leyenda || leyenda.options.position !== 'right') return;

        const area = chart.chartArea;
        area.left += leyenda.width;
        area.width = area.right - area.left;
    }
};

const pluginTotalCentro = {
    id: 'totalCentro',
    afterDraw(chart, args, opciones) {
        const { ctx, chartArea } = chart;
        const total = chart.data.datasets[0].data.reduce((suma, n) => suma + n, 0);
        const x = (chartArea.left + chartArea.right) / 2;
        const y = (chartArea.top + chartArea.bottom) / 2;

        ctx.save();
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.fillStyle = opciones.color;
        ctx.font = 'bold 26px "Segoe UI", sans-serif';
        ctx.fillText(total, x, y - 8);
        ctx.font = '12px "Segoe UI", sans-serif';
        ctx.fillText(total === 1 ? 'ticket' : 'tickets', x, y + 16);
        ctx.restore();
    }
};

// adornos de temporada encima de la grafica, solo se ven en pantalla (temporadas.css)
const pluginAdornos = {
    id: 'adornos',
    afterUpdate(chart) {
        const caja = chart.canvas.parentElement;
        caja.querySelectorAll('.g-adorno').forEach(a => a.remove());

        const poner = (clase, x, y, ancho, alto) => {
            const adorno = document.createElement('div');
            adorno.className = clase;
            adorno.style.cssText = `position:absolute;left:${x}px;top:${y}px;width:${ancho}px;height:${alto}px`;
            adorno.append(document.createElement('div'));
            caja.append(adorno);
        };

        if (chart.config.type === 'doughnut') {
            const parte = chart.getDatasetMeta(0).data[0];
            const lado = parte.outerRadius * 2.5;
            poner('g-adorno g-adorno-pastel', parte.x - lado / 2, parte.y - lado / 2, lado, lado);
            return;
        }

        chart.getSortedVisibleDatasetMetas().forEach(serie => serie.data.forEach(barra => {
            const ancho = barra.x - barra.base;
            if (ancho >= 14) poner('g-adorno', barra.base, barra.y - barra.height / 2 - 3, ancho, 9);
        }));
    }
};

function cursorDeClic(evento, elementos) {
    evento.native.target.style.cursor = elementos.length ? 'pointer' : 'default';
}

// en las partes pequeñas la etiqueta va girada a lo largo de la parte para que quepa
function girarEtiquetaDona(ctx) {
    if (porcentajeDe(ctx.dataset.data[ctx.dataIndex], ctx.dataset.data) >= 5) return 0;

    const parte = ctx.chart.getDatasetMeta(ctx.datasetIndex).data[ctx.dataIndex];
    const grados = (parte.startAngle + parte.endAngle) * 90 / Math.PI;
    return grados > 90 ? grados - 180 : grados;
}

// leyenda a un lado si cabe, abajo en pantallas angostas
function posicionLeyendaDona(ancho) {
    return ancho < 520 ? 'bottom' : 'right';
}

function crearGraficaSistemas(canvas) {
    const tema = temaGrafica();

    return new Chart(canvas, {
        type: 'doughnut',
        data: {
            labels: labelsSistemas,
            datasets: [{
                data: dataTotales,
                backgroundColor: labelsSistemas.map(colorSistema),
                borderColor: tema.borde,
                borderWidth: 2
            }]
        },
        plugins: [pluginTotalCentro, pluginCentrarDona, pluginAdornos],
        options: {
            responsive: true,
            maintainAspectRatio: false,
            animation: false,
            cutout: '58%',
            layout: { padding: 6 },
            onResize: (chart, tamano) => {
                chart.options.plugins.legend.position = posicionLeyendaDona(tamano.width);
            },
            onHover: cursorDeClic,
            onClick: (evento, elementos) => {
                if (elementos.length) filtrarDetallePorSistema(labelsSistemas[elementos[0].index]);
            },
            plugins: {
                legend: {
                    position: posicionLeyendaDona(canvas.parentElement.clientWidth),
                    labels: {
                        color: tema.texto,
                        usePointStyle: true,
                        pointStyle: 'circle',
                        boxWidth: 10,
                        padding: 10,
                        font: { size: 11, weight: 'bold' }
                    }
                },
                totalCentro: { color: tema.texto },
                tooltip: {
                    callbacks: {
                        label: (ctx) => ` ${ctx.label}: ${ctx.parsed} tickets · ${porcentajeDe(ctx.parsed, ctx.dataset.data)}%`
                    }
                },
                datalabels: {
                    color: (ctx) => colorTextoSistema(labelsSistemas[ctx.dataIndex]),
                    font: (ctx) => ({ weight: 'bold', size: porcentajeDe(ctx.dataset.data[ctx.dataIndex], ctx.dataset.data) < 3 ? 8 : 11 }),
                    textAlign: 'center',
                    formatter: (valor, ctx) => {
                        const porcentaje = porcentajeDe(valor, ctx.dataset.data);
                        if (valor === 0) return '';
                        return porcentaje < 5 ? `${valor} · ${porcentaje}%` : `${valor}\n${porcentaje}%`;
                    },
                    rotation: girarEtiquetaDona
                }
            }
        }
    });
}

function crearGraficaEstatus(canvas) {
    const tema = temaGrafica();
    const estatus = [
        { nombre: 'Tiempo y forma', datos: dataTiempoForma, variable: '--estatus-tiempo' },
        { nombre: 'Atrasados', datos: dataCerradosAtrasados, variable: '--estatus-atrasado' },
        { nombre: 'En curso', datos: dataEnCurso, variable: '--grafica-encurso' }
    ];

    return new Chart(canvas, {
        type: 'bar',
        data: {
            labels: labelsSistemas,
            datasets: estatus.map(e => ({
                label: e.nombre,
                data: e.datos,
                backgroundColor: colorPaleta(e.variable),
                borderRadius: 4,
                maxBarThickness: 26,
                datalabels: { color: colorPaleta(e.variable + '-texto') }
            }))
        },
        plugins: [pluginAdornos],
        options: {
            indexAxis: 'y',
            responsive: true,
            maintainAspectRatio: false,
            animation: false,
            onHover: cursorDeClic,
            onClick: (evento, elementos) => {
                if (elementos.length) filtrarDetallePorSistema(labelsSistemas[elementos[0].index]);
            },
            scales: {
                x: {
                    stacked: true,
                    beginAtZero: true,
                    ticks: { color: tema.texto, precision: 0 },
                    grid: { color: tema.rejilla },
                    title: { display: true, text: 'Tickets', color: tema.texto }
                },
                y: {
                    stacked: true,
                    ticks: {
                        color: tema.texto,
                        font: { size: 11, weight: 'bold' },
                        // en celular los nombres largos se cortaban, se parten en renglones
                        callback: function (valor) {
                            const nombre = this.getLabelForValue(valor);
                            return window.innerWidth < 768 ? nombre.split(' ') : nombre;
                        }
                    },
                    grid: { display: false }
                }
            },
            plugins: {
                legend: {
                    position: 'top',
                    labels: { color: tema.texto, boxWidth: 12, font: { size: 11, weight: 'bold' } }
                },
                datalabels: {
                    font: { weight: 'bold', size: 10 },
                    formatter: (valor) => valor > 0 ? valor : ''
                }
            }
        }
    });
}

function inicializarGraficasConcentrado() {
    if (typeof Chart === 'undefined' || typeof labelsSistemas === 'undefined' || labelsSistemas.length === 0) return;

    const canvasSistemas = document.getElementById('chartSistemas');
    if (canvasSistemas) window.chartSistemasInstance = crearGraficaSistemas(canvasSistemas);

    const canvasEstatus = document.getElementById('chartEstatusSistema');
    if (canvasEstatus) window.chartEstatusInstance = crearGraficaEstatus(canvasEstatus);
}

// al cambiar el tema se vuelven a dibujar con los colores nuevos
document.addEventListener('temaCambiado', () => {
    window.chartSistemasInstance?.destroy();
    window.chartEstatusInstance?.destroy();
    inicializarGraficasConcentrado();
});

window.sistemaFiltrado = '';

function claveFiltroSistema(sistema) {
    return normalizarSistema(sistema).trim().toUpperCase() || 'SIN SISTEMA';
}

// filtra el detalle por sistema, un segundo clic quita el filtro
function filtrarDetallePorSistema(sistema) {
    const tabla = document.getElementById('tablaDetalleTickets');
    if (!tabla) return;

    const clave = sistema ? claveFiltroSistema(sistema) : '';
    window.sistemaFiltrado = (clave === window.sistemaFiltrado) ? '' : clave;
    const filtro = window.sistemaFiltrado;

    let visibles = 0;
    tabla.querySelectorAll('tbody tr[data-id]').forEach(fila => {
        const coincide = !filtro || claveFiltroSistema(fila.dataset.sistema) === filtro;
        fila.classList.toggle('d-none', !coincide);
        if (coincide) visibles++;
    });

    document.querySelectorAll('#tablaConcentradoSistema .fila-concentrado').forEach(fila => {
        fila.classList.toggle('activa', filtro !== '' && fila.dataset.sistema === filtro);
    });

    const chip = document.getElementById('chipFiltroSistema');
    if (chip) {
        chip.textContent = filtro ? `Sistema: ${filtro}  ✕` : '';
        chip.classList.toggle('d-none', !filtro);
    }

    const lblRegistros = document.getElementById('lblRegistrosDetalle');
    if (lblRegistros) lblRegistros.textContent = `Registros: ${visibles}`;
}

function inicializarFiltroPorSistema() {
    document.querySelectorAll('#tablaConcentradoSistema .fila-concentrado').forEach(fila => {
        fila.addEventListener('click', () => filtrarDetallePorSistema(fila.dataset.sistema));
    });

    activarChipFiltroSistema();
}

function activarChipFiltroSistema() {
    const chip = document.getElementById('chipFiltroSistema');
    if (chip) chip.addEventListener('click', () => filtrarDetallePorSistema(window.sistemaFiltrado));
}

let temporizadorBusqueda = null;
let peticionBusqueda = null;

// busca mientras se escribe: pide la pagina con el termino y solo reemplaza el detalle
function inicializarBuscador(formFiltros) {
    const txtBusqueda = document.getElementById('txtBusqueda');
    const btnLimpiar = document.getElementById('btnLimpiarBusqueda');
    if (!txtBusqueda) return;

    txtBusqueda.addEventListener('input', () => {
        btnLimpiar?.classList.toggle('d-none', txtBusqueda.value === '');
        clearTimeout(temporizadorBusqueda);
        temporizadorBusqueda = setTimeout(() => buscarTickets(formFiltros), 400);
    });

    txtBusqueda.addEventListener('keydown', (evento) => {
        if (evento.key === 'Enter') {
            evento.preventDefault();
            clearTimeout(temporizadorBusqueda);
            buscarTickets(formFiltros);
        }
    });

    btnLimpiar?.addEventListener('click', () => {
        txtBusqueda.value = '';
        btnLimpiar.classList.add('d-none');
        buscarTickets(formFiltros);
        txtBusqueda.focus();
    });
}

async function buscarTickets(formFiltros) {
    const parametros = new URLSearchParams(new FormData(formFiltros));
    if (!parametros.get('Busqueda')) parametros.delete('Busqueda');

    if (peticionBusqueda) peticionBusqueda.abort();
    peticionBusqueda = new AbortController();

    const cargando = document.getElementById('buscadorCargando');
    const btnLimpiar = document.getElementById('btnLimpiarBusqueda');
    cargando?.classList.remove('d-none');
    btnLimpiar?.classList.add('d-none');

    try {
        const respuesta = await fetch(`?${parametros}`, { signal: peticionBusqueda.signal });
        const html = await respuesta.text();
        const pagina = new DOMParser().parseFromString(html, 'text/html');

        // el detalle de pantalla y su copia para imprimir
        ['panelDetalle', 'tablaDetallePrint'].forEach(id => {
            const nuevo = pagina.getElementById(id);
            const actual = document.getElementById(id);
            if (nuevo && actual) actual.replaceWith(nuevo);
        });

        window.sistemaFiltrado = '';
        document.querySelectorAll('#tablaConcentradoSistema .fila-concentrado.activa').forEach(f => f.classList.remove('activa'));
        activarChipFiltroSistema();

        history.replaceState(null, '', `?${parametros}`);
    } catch (error) {
        if (error.name !== 'AbortError') console.error('Error al buscar tickets:', error);
    } finally {
        cargando?.classList.add('d-none');
        const txtBusqueda = document.getElementById('txtBusqueda');
        btnLimpiar?.classList.toggle('d-none', !txtBusqueda || txtBusqueda.value === '');
    }
}

// tickets del mes: vista aparte para consultar, no cambia el reporte
function cargarTicketsDelMes() {
    const parametros = new URLSearchParams(location.search);
    const mes = document.getElementById('mesTickets').value;

    if (document.getElementById('chkVerMes').checked && mes) parametros.set('Mes', mes);
    else parametros.delete('Mes');

    location.href = `?${parametros}#panelMes`;
}

// solo oculta las filas, busca por nombre o clave del cliente
function filtrarMesPorCliente() {
    const texto = this.value.trim().toUpperCase();
    let visibles = 0;

    document.querySelectorAll('#panelMes tbody tr[data-id]').forEach(fila => {
        const coincide = `${fila.dataset.cliente} ${fila.dataset.clavecliente}`.toUpperCase().includes(texto);
        fila.classList.toggle('d-none', !coincide);
        if (coincide) visibles++;
    });

    document.getElementById('lblRegistrosMes').textContent = `Registros: ${visibles}`;
}
