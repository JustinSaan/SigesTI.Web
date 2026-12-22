"use strict";

document.addEventListener('DOMContentLoaded', function () {
    const alCambiar = (id, accion) => document.getElementById(id).addEventListener('change', accion);
    const alDarClic = (id, accion) => document.getElementById(id)?.addEventListener('click', accion);

    aplicarColoresTiposTarea();
    cargarSoportesDelDia();

    alDarClic('btnNuevaTarea', () => abrirModalTarea(0));
    alDarClic('btnLimpiarFiltros', limpiarFiltros);
    alDarClic('btnImprimirReporte', abrirVistaPreviaImpresionTareas);
    alDarClic('btnConfirmarImpresion', () => imprimirSeccion('ReporteTareasProgramadasGenerales'));
    alDarClic('btnDescargarPdfTareas', descargarPdfTareas);

    alCambiar('ddlEstatusModal', evaluarEstadoFechaRealizacion);
    alCambiar('ddlMesCampana', cargarAvancesCampana);
    alCambiar('ddlAnioCampana', cargarAvancesCampana);
    alCambiar('switchActividadesAdicionales', function () {
        mostrarSi('panelActividadesAdicionales', this.checked);
    });
    alCambiar('switchCampanaRenovacion', function () {
        mostrarSi('panelCampanaRenovacion', this.checked);
        if (this.checked) cargarAvancesCampana();
    });
    alCambiar('ddlTipo', function () {
        mostrarSi('divNuevoTipo', this.value === '-1');
    });

    document.getElementById('formTarea').addEventListener('submit', guardarTarea);
    document.getElementById('txtSoportesInternos').addEventListener('blur', guardarSoportesAuto);

    document.querySelectorAll('.fila-tarea').forEach(fila => {
        fila.addEventListener('click', function (e) {
            if (!e.target.closest('select, button')) abrirModalTarea(this.dataset.id);
        });
    });

    document.querySelectorAll('.btn-editar-tarea').forEach(btn => {
        btn.addEventListener('click', () => abrirModalTarea(btn.dataset.id));
    });

    document.querySelectorAll('.btn-eliminar-tarea').forEach(btn => {
        btn.addEventListener('click', () => eliminarTarea(btn.dataset.id));
    });

    // se guarda el estatus anterior para regresarlo si falla
    document.querySelectorAll('.ddl-estatus-tabla').forEach(select => {
        select.dataset.anterior = select.value;
        aplicarEstiloSelectEstatus(select);
        select.addEventListener('change', () => cambiarEstatusTarea(select));
    });

    document.querySelectorAll('.filtro-auto').forEach(input => {
        input.addEventListener('change', aplicarFiltrosTabla);
        input.addEventListener('input', aplicarFiltrosTabla);
    });

    aplicarFiltrosTabla();
    window.addEventListener('resize', sincronizarScrollbars);
});

function mostrarSi(id, visible) {
    document.getElementById(id).classList.toggle('d-none', !visible);
}

function mostrarModal(id) {
    bootstrap.Modal.getOrCreateInstance(document.getElementById(id)).show();
}

function mostrarErrorConexion() {
    Swal.fire('Error de conexión', 'No se pudo comunicar con el servidor. Intenta de nuevo.', 'error');
}

async function pedirJson(url, opciones) {
    const respuesta = await fetch(url, opciones);
    return respuesta.json();
}

function enviarFormulario(handler, formData) {
    return pedirJson(`?handler=${handler}`, {
        method: 'POST',
        body: formData,
        headers: { 'RequestVerificationToken': obtenerToken() }
    });
}

// la fecha de realizacion solo se captura si esta Resuelta
function evaluarEstadoFechaRealizacion() {
    const txtFecha = document.getElementById('txtFechaRealizacion');
    const resuelta = document.getElementById('ddlEstatusModal').value === 'Resuelta';

    txtFecha.disabled = !resuelta;
    txtFecha.value = resuelta ? (txtFecha.value || fechaHoyIso()) : '';
}

function limpiarFiltros() {
    // las fechas filtran en el servidor, hay que recargar sin ellas
    if (document.getElementById('filtroFechaSolicitud').value || document.getElementById('filtroFechaRealizacion').value) {
        window.location.href = window.location.pathname;
        return;
    }

    document.getElementById('filtroGeneral').value = '';
    aplicarFiltrosTabla();
}

function aplicarFiltrosTabla() {
    const desde = document.getElementById('filtroFechaSolicitud').value;
    const hasta = document.getElementById('filtroFechaRealizacion').value;
    const busqueda = document.getElementById('filtroGeneral').value.trim().toLowerCase();
    const palabras = busqueda.split(/\s+/);
    const hoy = fechaHoyIso();

    const filas = document.querySelectorAll('#tablaTareasOriginal tbody tr.fila-tarea');
    let visibles = 0;

    filas.forEach(fila => {
        const solicitud = fila.querySelector('.text-fechasolicitud').dataset.fecha;
        const realizacion = fila.querySelector('.text-fechareal').dataset.fecha;
        const textoFila = fila.innerText.toLowerCase();

        // cada palabra debe aparecer (ej. "Juan ESET")
        let visible = palabras.every(palabra => textoFila.includes(palabra));

        if (desde || hasta) {
            if (desde && solicitud && solicitud < desde) visible = false;
            if (hasta && realizacion && realizacion > hasta) visible = false;
        } else if (!busqueda) {
            // sin fechas ni busqueda se ocultan las resueltas de dias pasados
            const resuelta = fila.querySelector('.ddl-estatus-tabla').value === 'Resuelta';
            if (fila.dataset.soloBusqueda === 'true') visible = false;
            if (resuelta && realizacion && realizacion !== hoy) visible = false;
        }

        fila.classList.toggle('d-none', !visible);
        if (visible) visibles++;
    });

    mostrarSi('rowSinResultados', filas.length > 0 && visibles === 0);
    sincronizarScrollbars();
}

function actualizarContadorPendientes() {
    const pendientes = Array.from(document.querySelectorAll('.ddl-estatus-tabla'))
        .filter(select => select.value === 'Pendiente' || select.value === 'En Curso').length;

    document.getElementById('badgeContadorTareas').innerText = `Pendientes: ${pendientes}`;
}

async function cambiarEstatusTarea(select) {
    const nuevoEstatus = select.value;
    const formData = new FormData();
    formData.append('id', select.dataset.id);
    formData.append('nuevoEstatus', nuevoEstatus);

    // si falla el combo regresa al estatus que tenia
    const regresarEstatus = () => {
        select.value = select.dataset.anterior;
        aplicarEstiloSelectEstatus(select);
    };

    try {
        const data = await enviarFormulario('CambiarEstatus', formData);

        if (!data.success) {
            regresarEstatus();
            Swal.fire('Error', data.message, 'error');
            return;
        }

        select.dataset.anterior = nuevoEstatus;
        aplicarEstiloSelectEstatus(select);

        // al cambiar el estatus hoy la tarea se queda visible
        const fila = select.closest('tr');
        fila.dataset.soloBusqueda = 'false';

        const celdaFecha = fila.querySelector('.text-fechareal');
        celdaFecha.innerText = data.fechaRealizacion;
        celdaFecha.dataset.fecha = data.fechaRealizacionIso;

        Swal.fire({
            icon: 'success',
            title: '¡Estatus Actualizado!',
            text: data.message,
            timer: 2000,
            showConfirmButton: false
        });

        actualizarContadorPendientes();
        aplicarFiltrosTabla();
    } catch {
        regresarEstatus();
        mostrarErrorConexion();
    }
}

function aplicarEstiloSelectEstatus(select) {
    const clases = { 'Resuelta': 'estatus-resuelta', 'En Curso': 'estatus-encurso' };

    select.classList.remove('estatus-resuelta', 'estatus-encurso', 'estatus-pendiente');
    select.classList.add(clases[select.value] || 'estatus-pendiente');
}

// cada comentario empieza con "Agregado el: {fecha} Por: {usuario}"
function renderizarHistorial(texto) {
    const contenedor = document.getElementById('contenedorHistorialComentarios');
    contenedor.innerHTML = '';

    if (!texto || texto.trim() === '') {
        contenedor.innerHTML = '<span class="text-muted small fst-italic">No hay observaciones registradas.</span>';
        return;
    }

    texto.split(/(?=Agregado el: )/).map(b => b.trim()).filter(b => b !== '').forEach(bloque => {
        const partes = bloque.match(/^Agregado el: (.+?) Por: (.*)\n?([\s\S]*)$/);

        contenedor.appendChild(partes
            ? crearTarjetaComentario(partes[3].trim(), partes[2], partes[1])
            : crearTarjetaComentario(bloque));
    });
}

// si la persona ya no es de Soporte (tareas antiguas) se agrega como opcion temporal para no perderla
function establecerPersonaAsignada(id, nombre) {
    const ddlUsuario = document.getElementById('ddlUsuario');
    const valor = String(id);
    const existe = Array.from(ddlUsuario.options).some(o => o.value === valor);

    if (!existe && nombre) {
        const opcion = new Option(`${nombre} (otra área)`, valor);
        opcion.dataset.temporal = 'true';
        ddlUsuario.add(opcion);
    }

    ddlUsuario.value = valor;
}

async function abrirModalTarea(id) {
    const esNueva = Number(id) === 0;
    const subtitulo = document.getElementById('modalTareaSubtitulo');

    document.getElementById('formTarea').reset();
    document.querySelectorAll('#ddlUsuario option[data-temporal="true"]').forEach(o => o.remove());
    document.getElementById('tareaId').value = id;
    mostrarSi('divNuevoTipo', false);

    // una tarea existente solo se guarda si el rol puede editar
    const puedeEditar = document.querySelector('.actividades-container').dataset.puedeEditar !== 'false';
    mostrarSi('btnGuardarTarea', esNueva || puedeEditar);

    document.getElementById('modalTareaTitulo').innerText = esNueva ? 'Nueva Tarea Programada' : 'Editar Tarea Programada';
    document.getElementById('modalTareaIcono').className = esNueva ? 'bi bi-plus-circle' : 'bi bi-pencil-square';
    subtitulo.innerText = esNueva ? 'Completa los datos para registrar la tarea' : '';

    if (esNueva) {
        document.getElementById('txtFechaSolicitud').value = fechaHoyIso();
        evaluarEstadoFechaRealizacion();
        renderizarHistorial('');
        mostrarModal('modalTarea');
        return;
    }

    try {
        const data = await pedirJson(`?handler=ObtenerTarea&id=${id}`);

        document.getElementById('tareaId').value = data.id;
        document.getElementById('txtTarea').value = data.tarea;
        document.getElementById('ddlTipo').value = data.tipoTareaId;
        document.getElementById('ddlPersonaSolicitante').value = data.personaSolicitante || '';
        establecerPersonaAsignada(data.personaAsignadaId, data.personaAsignadaNombre);
        document.getElementById('txtFechaSolicitud').value = data.fechaSolicitud;
        document.getElementById('txtObjetivo').value = data.objetivo || '';
        document.getElementById('ddlEstatusModal').value = data.estatus || 'Pendiente';
        document.getElementById('txtFechaRealizacion').value = data.fechaRealizacion || '';
        evaluarEstadoFechaRealizacion();

        const [anio, mes, dia] = data.fechaSolicitud.split('-');
        subtitulo.innerText = `Solicitada el ${dia}/${mes}/${anio} por ${data.personaSolicitante || 'Sin Especificar'}`;

        renderizarHistorial(data.observaciones);
        mostrarModal('modalTarea');
    } catch {
        mostrarErrorConexion();
    }
}

async function guardarTarea(e) {
    e.preventDefault();

    // con "+ Agregar tipo..." tiene que escribir el nombre
    const txtNuevoTipo = document.getElementById('txtNuevoTipo');
    if (document.getElementById('ddlTipo').value === '-1' && txtNuevoTipo.value.trim() === '') {
        Swal.fire('Falta el tipo', 'Escribe el nombre del nuevo tipo de tarea.', 'warning')
            .then(() => txtNuevoTipo.focus());
        return;
    }

    const formData = new FormData(e.target);
    const btnGuardar = document.getElementById('btnGuardarTarea');
    btnGuardar.disabled = true;

    try {
        const data = await enviarFormulario('GuardarTarea', formData);

        if (data.success) {
            Swal.fire({
                icon: 'success',
                title: '¡Guardado!',
                text: data.message,
                timer: 1800,
                showConfirmButton: false
            }).then(() => location.reload());
        } else {
            btnGuardar.disabled = false;
            Swal.fire('Error al Guardar', data.message, 'error');
        }
    } catch {
        btnGuardar.disabled = false;
        mostrarErrorConexion();
    }
}

async function eliminarTarea(id) {
    const confirmacion = await Swal.fire({
        title: '¿Eliminar tarea?',
        text: 'Esta acción no se puede deshacer.',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'Sí, eliminar',
        cancelButtonText: 'Cancelar'
    });
    if (!confirmacion.isConfirmed) return;

    const formData = new FormData();
    formData.append('id', id);

    try {
        const data = await enviarFormulario('EliminarTarea', formData);

        if (data.success) {
            Swal.fire('Eliminado', data.message, 'success').then(() => location.reload());
        } else {
            Swal.fire('No permitido', data.message, 'error');
        }
    } catch {
        mostrarErrorConexion();
    }
}

// los comentarios adicionales se guardan en el navegador y solo duran el dia
function cargarSoportesDelDia() {
    const hoy = fechaHoyIso();

    if (localStorage.getItem('soportes_fecha') !== hoy) {
        localStorage.removeItem('soportes_texto');
        localStorage.setItem('soportes_fecha', hoy);
    }

    const texto = localStorage.getItem('soportes_texto') || '';
    const hayTexto = texto.trim() !== '';

    document.getElementById('txtSoportesInternos').value = hayTexto ? texto : '';
    document.getElementById('switchActividadesAdicionales').checked = hayTexto;
    mostrarSi('panelActividadesAdicionales', hayTexto);
}

function guardarSoportesAuto() {
    localStorage.setItem('soportes_fecha', fechaHoyIso());
    localStorage.setItem('soportes_texto', document.getElementById('txtSoportesInternos').value.trim());

    const lbl = document.getElementById('lblEstadoGuardado');
    const hora = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' });
    lbl.innerText = `Guardado automáticamente (${hora})`;
    lbl.classList.replace('text-muted', 'text-info');

    setTimeout(() => lbl.classList.replace('text-info', 'text-muted'), 2500);
}

async function cargarAvancesCampana() {
    const mes = document.getElementById('ddlMesCampana').value;
    const anio = document.getElementById('ddlAnioCampana').value;

    try {
        const data = await pedirJson(`?handler=ResumenCampana&mes=${mes}&anio=${anio}`);

        // cada dato va en el panel y en la hoja que se imprime
        const datos = [
            ['campTotalClientes', 'printCampTotal', data.totalClientes],
            ['campEncuestasFin', 'printCampFin', data.encuestasFinalizadas],
            ['campSeguimientoPend', 'printCampPend', data.seguimientoPendiente],
            ['campEncuestasCurso', 'printCampCurso', data.encuestasEnCurso],
            ['campPorcentaje', 'printCampPorcentaje', data.porcentaje + '%'],
            ['campContactadosHoy', 'printCampContactados', data.contactadosHoy]
        ];

        datos.forEach(([idPanel, idImpresion, valor]) => {
            document.getElementById(idPanel).innerText = valor;
            document.getElementById(idImpresion).innerText = valor;
        });
        document.getElementById('barraAvanceCampana').style.width = Math.min(data.porcentaje, 100) + '%';
    } catch {
        mostrarErrorConexion();
    }
}

function aplicarColoresTiposTarea() {
    // tipos conocidos con color fijo
    const coloresFijos = {
        'Red': { bg: '#0f3d61', border: '#1d6fa5' },
        'Interno': { bg: '#3d2b0f', border: '#855b18' },
        'Plan de Respaldos': { bg: '#0f4229', border: '#1b7a4d' },
        'Mantenimiento': { bg: '#3b1f52', border: '#6b3ba4' },
        'Licenciamiento': { bg: '#521f3a', border: '#942b65' }
    };

    // tipos nuevos: el color sale del nombre para que siempre les toque el mismo
    const coloresExtra = [
        { bg: '#0f4044', border: '#166e75' },
        { bg: '#1e1b4b', border: '#4338ca' },
        { bg: '#3a3f0f', border: '#6b7a1b' },
        { bg: '#4a1d0f', border: '#9a3412' },
        { bg: '#1e293b', border: '#64748b' },
        { bg: '#0c3b2e', border: '#0f766e' }
    ];

    document.querySelectorAll('.badge-tipo-tabla').forEach(badge => {
        const nombre = badge.innerText.trim();
        let color = coloresFijos[nombre];

        if (!color) {
            let suma = 0;
            for (const letra of nombre) suma += letra.charCodeAt(0);
            color = coloresExtra[suma % coloresExtra.length];
        }

        // important para ganarle a .glass-panel span { background-color: transparent !important }
        badge.style.setProperty('background-color', color.bg, 'important');
        badge.style.setProperty('border-color', color.border, 'important');
    });
}

// barra de scroll arriba de la tabla, se mueve junto con la de abajo
function sincronizarScrollbars() {
    const tabla = document.getElementById('scrollTableContainer');
    const barra = document.getElementById('scrollTopContainer');

    if (tabla.scrollWidth <= tabla.clientWidth) {
        barra.style.display = 'none';
        return;
    }

    barra.style.display = 'block';
    document.getElementById('scrollTopDummy').style.width = tabla.scrollWidth + 'px';
    barra.onscroll = () => { tabla.scrollLeft = barra.scrollLeft; };
    tabla.onscroll = () => { barra.scrollLeft = tabla.scrollLeft; };
}

function abrirVistaPreviaImpresionTareas() {
    const comentarios = document.getElementById('txtSoportesInternos').value.trim();
    const verComentarios = document.getElementById('switchActividadesAdicionales').checked && comentarios !== '';

    if (verComentarios) document.getElementById('printSoportesTexto').innerText = comentarios;
    mostrarSi('printSoportesContainer', verComentarios);

    const verCampana = document.getElementById('switchCampanaRenovacion').checked;
    const textoElegido = id => document.getElementById(id).selectedOptions[0]?.text ?? '';

    if (verCampana) {
        document.getElementById('printCampanaTitulo').innerText =
            `Avances Campaña de Renovación - ${textoElegido('ddlMesCampana')} ${textoElegido('ddlAnioCampana')}`;
    }
    mostrarSi('printCampanaContainer', verCampana);

    const filas = Array.from(document.querySelectorAll('#tablaTareasOriginal tbody tr.fila-tarea:not(.d-none)'));
    const estatusDe = fila => fila.querySelector('.ddl-estatus-tabla').value || 'Pendiente';
    const contar = estatus => filas.filter(fila => estatusDe(fila) === estatus).length;

    document.getElementById('repTotalTareas').innerText = filas.length;
    document.getElementById('repPendientes').innerText = contar('Pendiente');
    document.getElementById('repEnCurso').innerText = contar('En Curso');
    document.getElementById('repResueltas').innerText = contar('Resuelta');

    const tbody = document.getElementById('tbodyTareasPrint');
    tbody.innerHTML = filas.length === 0
        ? '<tr><td colspan="9" class="rep-sin-tareas">No hay tareas para mostrar en el reporte.</td></tr>'
        : '';
    filas.forEach(fila => tbody.appendChild(crearFilaImpresion(fila, estatusDe(fila))));

    mostrarModal('modalVistaPreviaReporte');
}

function crearFilaImpresion(fila, estatus) {
    const texto = selector => fila.querySelector(selector).innerText.trim() || '-';
    const observaciones = fila.querySelector('.text-obs');
    const clasesEstatus = { 'Resuelta': 'badge-print-cerrado', 'En Curso': 'badge-print-encurso' };

    const celdas = [
        [texto('.text-index'), 'rep-col-num'],
        [texto('.text-tarea'), 'rep-col-tarea'],
        [texto('.text-tipo'), ''],
        [texto('.text-asignado'), ''],
        [texto('.text-fechasolicitud'), ''],
        [texto('.text-fechareal'), ''],
        [fila.querySelector('.text-objetivo').innerText.trim(), 'rep-col-texto'],
        [observaciones.title || observaciones.innerText.trim(), 'rep-col-texto']
    ];

    // textContent para que lo que escribe el usuario no se interprete como HTML
    const tr = document.createElement('tr');
    celdas.forEach(([contenido, clase]) => {
        const td = tr.insertCell();
        td.className = clase;
        td.textContent = contenido;
    });

    const badge = document.createElement('span');
    badge.className = clasesEstatus[estatus] || 'badge-print-pendiente';
    badge.textContent = estatus;
    tr.insertCell().appendChild(badge);

    return tr;
}

// el PDF lo arma el servidor con lo mismo que se ve en la vista previa
function descargarPdfTareas() {
    const form = document.getElementById('formPdfTareas');
    const texto = id => document.getElementById(id).textContent.trim();
    const visible = id => !document.getElementById(id).classList.contains('d-none');

    const datos = {
        comentarios: visible('printSoportesContainer') ? texto('printSoportesTexto') : null,
        campana: visible('printCampanaContainer') ? {
            titulo: texto('printCampanaTitulo'),
            total: texto('printCampTotal'),
            finalizadas: texto('printCampFin'),
            pendientes: texto('printCampPend'),
            enCurso: texto('printCampCurso'),
            porcentaje: texto('printCampPorcentaje'),
            contactadosHoy: texto('printCampContactados')
        } : null,
        tareas: []
    };

    document.querySelectorAll('#tbodyTareasPrint tr').forEach(tr => {
        const celdas = tr.querySelectorAll('td');
        if (celdas.length < 9) return; // fila de "No hay tareas"

        const valor = i => celdas[i].textContent.trim();
        datos.tareas.push({
            numero: valor(0),
            tarea: valor(1),
            tipo: valor(2),
            asignado: valor(3),
            fechaSolicitud: valor(4),
            fechaRealizacion: valor(5),
            objetivo: valor(6),
            observaciones: valor(7),
            estatus: valor(8)
        });
    });

    form.elements['datos'].value = JSON.stringify(datos);
    form.submit();
}
