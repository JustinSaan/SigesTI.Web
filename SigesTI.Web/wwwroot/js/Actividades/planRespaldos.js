"use strict";

document.addEventListener('DOMContentLoaded', function () {
    inicializarDragAndDrop();
    aplicarColoresAreas();

    document.getElementById('selectEstadoEquipoNuevo')?.addEventListener('change', alternarFechasNuevo);
    document.getElementById('selectEstadoEquipoEditar')?.addEventListener('change', alternarFechasEditar);

    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(el => new bootstrap.Tooltip(el));
});

function mostrarAviso(icono, titulo, texto, opciones) {
    return Swal.fire({ icon: icono, title: titulo, text: texto, background: '#0b132b', color: '#fff', ...opciones });
}

function enviarJson(handler, datos) {
    return fetch(`?handler=${handler}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': obtenerToken() },
        body: JSON.stringify(datos)
    });
}

// guarda, avisa y recarga la pagina; si el servidor lo rechaza solo avisa cuando hay mensajeError
async function guardarYRecargar(handler, datos, titulo, texto, mensajeError) {
    try {
        const response = await enviarJson(handler, datos);

        if (response.ok) {
            mostrarAviso('success', titulo, texto, { confirmButtonColor: '#0284c7' }).then(() => location.reload());
        } else if (mensajeError) {
            mostrarAviso('error', 'Error', mensajeError);
        }
    } catch (error) {
        console.error(error);
    }
}

// ejecutivos por area, con la opcion "Otro (escribir nombre)" para quien no esta en Personal
async function cargarEjecutivos(tipo, personalIdSeleccionado = null, ejecutivoManual = '') {
    const area = document.getElementById(`selectArea${tipo}`).value;
    const selectEjecutivo = document.getElementById(`selectEjecutivo${tipo}`);

    // "Otro" siempre esta aunque no haya area
    selectEjecutivo.innerHTML = `
        <option value="">Sin Ejecutivo Asignado</option>
        <option value="manual">Otro (escribir nombre)...</option>`;
    selectEjecutivo.disabled = false;

    // si el equipo tenia un nombre a mano queda seleccionado "Otro" con ese nombre
    document.getElementById(`txtEjecutivoManual${tipo}`).value = ejecutivoManual || '';
    if (!personalIdSeleccionado && ejecutivoManual) selectEjecutivo.value = 'manual';
    alternarEjecutivoManual(tipo);

    if (!area) return;

    try {
        const response = await fetch(`?handler=EjecutivosPorArea&area=${encodeURIComponent(area)}`);
        if (!response.ok) throw new Error('Error al consultar ejecutivos');

        const ejecutivos = await response.json();
        const opcionManual = selectEjecutivo.querySelector('option[value="manual"]');

        ejecutivos.forEach(e => {
            const option = new Option(e.nombre, e.id);
            selectEjecutivo.insertBefore(option, opcionManual);
            if (personalIdSeleccionado && e.id == personalIdSeleccionado) option.selected = true;
        });
    } catch (error) {
        console.error('Error al cargar ejecutivos:', error);
    }
}

// la caja del nombre solo se ve con "Otro"
function alternarEjecutivoManual(tipo) {
    const txtManual = document.getElementById(`txtEjecutivoManual${tipo}`);
    const esManual = document.getElementById(`selectEjecutivo${tipo}`).value === 'manual';

    txtManual.classList.toggle('d-none', !esManual);
    if (esManual) txtManual.focus();
}

// ejecutivo con el que se abrio el modal, para saber si se cambio
let ejecutivoOriginalEditar = '';

function alternarAsignadoDesde() {
    const cambio = document.getElementById('selectEjecutivoEditar').value !== ejecutivoOriginalEditar
        || ejecutivoOriginalEditar === 'manual';
    document.getElementById('divAsignadoDesde').classList.toggle('d-none', !cambio);
}

// se manda el id de Personal o el nombre a mano, nunca los dos
function obtenerEjecutivoSeleccionado(tipo) {
    const valor = document.getElementById(`selectEjecutivo${tipo}`).value;
    const nombreManual = document.getElementById(`txtEjecutivoManual${tipo}`).value.trim();

    if (valor === 'manual') {
        return { personalId: null, ejecutivoManual: nombreManual || null };
    }
    return { personalId: valor ? parseInt(valor) : null, ejecutivoManual: null };
}

// datos del equipo que comparten el modal Nuevo y el de Editar
function leerDatosEquipo(tipo) {
    return {
        area: document.getElementById(`selectArea${tipo}`).value || null,
        ...obtenerEjecutivoSeleccionado(tipo),
        hostname: document.getElementById(`txtHostname${tipo}`).value.trim(),
        direccionIP: document.getElementById(`txtIp${tipo}`).value.trim(),
        activo: document.getElementById(`selectEstadoEquipo${tipo}`).value === 'true'
    };
}

// solo los equipos activos llevan fechas
function alternarFechasNuevo() {
    const activo = document.getElementById('selectEstadoEquipoNuevo').value === 'true';

    document.getElementById('contenedorSeccionFechasNuevo').classList.toggle('d-none', !activo);
    document.querySelectorAll('.fecha-input-nuevo').forEach(input => input.required = activo);
}

function alternarFechasEditar() {
    const activo = document.getElementById('selectEstadoEquipoEditar').value === 'true';
    document.getElementById('panelGestionFechasEditar').classList.toggle('d-none', !activo);
}

function abrirModalEditarDesdeFila(elemento) {
    const tr = elemento.closest('tr');
    if (!tr || !tr.dataset.id) return;

    const { id, area, hostname, ip, activo } = tr.dataset;
    const personalId = tr.dataset.personalid;
    const ejecutivoManual = tr.dataset.ejecutivomanual || '';
    const programaciones = JSON.parse(tr.dataset.programaciones || '[]');

    document.getElementById('txtEquipoIdEditar').value = id;
    document.getElementById('selectAreaEditar').value = (area === 'Sin Área / General' || area === 'N/A') ? '' : area;
    document.getElementById('txtHostnameEditar').value = hostname;
    document.getElementById('txtIpEditar').value = ip;
    document.getElementById('selectEstadoEquipoEditar').value = activo === 'true' ? 'true' : 'false';
    document.getElementById('lblEquipoEditar').textContent = `${hostname} · ${ip}`;

    document.getElementById('txtAsignadoDesde').value = fechaHoyIso();
    ejecutivoOriginalEditar = personalId || (ejecutivoManual ? 'manual' : '');
    cargarEjecutivos('Editar', personalId, ejecutivoManual).then(alternarAsignadoDesde);

    const selectFechas = document.getElementById('selectFechaProgramacion');
    selectFechas.innerHTML = '<option value="">Seleccione una fecha...</option>';

    programaciones.forEach(p => {
        const fecha = new Date(p.FechaProgramada).toLocaleDateString('es-MX', { timeZone: 'UTC' });
        const option = new Option(`${fecha} - [${p.Estado}]`, p.Id);
        option.dataset.rawdate = p.FechaProgramada.split('T')[0];
        selectFechas.appendChild(option);
    });

    document.getElementById('selectNuevoEstatus').value = 'Pendiente';
    document.getElementById('txtObservaciones').value = '';
    document.getElementById('divObservaciones').classList.add('d-none');
    document.getElementById('divEditarFechaDirecta').classList.add('d-none');

    alternarFechasEditar();
    new bootstrap.Modal(document.getElementById('modalEditarRespaldo')).show();
}

// fechas y estatus de cada respaldo
function cargarFechaSeleccionadaParaEditar() {
    const opcion = document.getElementById('selectFechaProgramacion').selectedOptions[0];
    const hayFecha = !!opcion?.value;

    document.getElementById('divEditarFechaDirecta').classList.toggle('d-none', !hayFecha);
    if (hayFecha) document.getElementById('txtModificarFechaInput').value = opcion.dataset.rawdate || '';

    evaluarEstadoProgramacion();
}

async function guardarCambioFechaIndividual() {
    const programacionId = document.getElementById('selectFechaProgramacion').value;
    const nuevaFecha = document.getElementById('txtModificarFechaInput').value;

    if (!programacionId || !nuevaFecha) {
        mostrarAviso('warning', 'Atención', 'Seleccione una fecha válida.');
        return;
    }

    await guardarYRecargar('EditarFechaProgramada',
        { programacionId: parseInt(programacionId), nuevaFecha },
        '¡Fecha Actualizada!', 'La fecha programada se ha actualizado correctamente.',
        'No se pudo actualizar la fecha.');
}

function agregarCampoFechaNuevo() {
    const div = document.createElement('div');
    div.className = 'input-group mb-2';
    div.innerHTML = `
        <input type="date" class="form-control fecha-input-nuevo" required />
        <button type="button" class="btn mer-btn-quitar-fecha" title="Quitar fecha" onclick="this.parentElement.remove()"><i class="bi bi-trash3"></i></button>
    `;
    document.getElementById('contenedorFechasNuevo').appendChild(div);
}

async function guardarNuevoEquipo() {
    const equipo = leerDatosEquipo('Nuevo');
    const fechas = Array.from(document.querySelectorAll('.fecha-input-nuevo')).map(input => input.value).filter(Boolean);

    if (!equipo.hostname || !equipo.direccionIP) {
        mostrarAviso('warning', 'Campos requeridos', 'Por favor ingrese Hostname e IP.');
        return;
    }

    if (equipo.activo && fechas.length === 0) {
        mostrarAviso('warning', 'Fechas requeridas', 'Debe agregar al menos una fecha programada para equipos activos.');
        return;
    }

    await guardarYRecargar('GuardarEquipo',
        { ...equipo, fechas: equipo.activo ? fechas : [] },
        '¡Equipo Agregado!', 'El equipo y sus fechas de respaldo se han registrado correctamente.');
}

// las observaciones solo se piden con "En Curso"
function evaluarEstadoProgramacion() {
    const enCurso = document.getElementById('selectNuevoEstatus').value === 'En Curso';
    document.getElementById('divObservaciones').classList.toggle('d-none', !enCurso);
}

async function guardarEstatusRespaldo() {
    const programacionId = document.getElementById('selectFechaProgramacion').value;
    const estado = document.getElementById('selectNuevoEstatus').value;
    const observaciones = document.getElementById('txtObservaciones').value.trim();

    if (!programacionId) {
        mostrarAviso('warning', 'Atención', 'Seleccione una fecha de respaldo.');
        return;
    }

    if (estado === 'En Curso' && !observaciones) {
        mostrarAviso('warning', 'Observación requerida', 'Ingrese las observaciones si el respaldo está "En Curso".');
        return;
    }

    const realizado = estado === 'Realizado';
    await guardarYRecargar('CambiarEstadoRespaldo',
        { programacionId: parseInt(programacionId), estado, observaciones },
        realizado ? '¡Respaldo Completado!' : '¡Estatus Actualizado!',
        realizado ? 'El respaldo se ha marcado como completado correctamente.' : 'El estatus del respaldo se actualizó con éxito.');
}

function leerEquipoEditado() {
    return {
        id: parseInt(document.getElementById('txtEquipoIdEditar').value),
        ...leerDatosEquipo('Editar'),
        asignadoDesde: document.getElementById('txtAsignadoDesde').value || null
    };
}

async function guardarEdicionEquipo() {
    await guardarYRecargar('ActualizarEquipo', leerEquipoEditado(),
        '¡Datos Actualizados!', 'La información y/o estado del equipo se ha actualizado correctamente.');
}

async function agregarFechaAEquipoExistente() {
    const nuevaFecha = document.getElementById('txtNuevaFechaEditar').value;

    if (!nuevaFecha) {
        mostrarAviso('warning', 'Atención', 'Seleccione una fecha.');
        return;
    }

    await guardarYRecargar('ActualizarEquipo', { ...leerEquipoEditado(), nuevasFechas: [nuevaFecha] },
        '¡Fecha Agregada!', 'Se ha añadido la nueva fecha al plan correctamente.');
}

async function eliminarEquipo() {
    const equipoId = document.getElementById('txtEquipoIdEditar').value;
    const hostname = document.getElementById('txtHostnameEditar').value.trim();

    const confirmacion = await Swal.fire({
        icon: 'warning',
        title: '¿Eliminar equipo?',
        html: `Se eliminará <b>${escaparHtml(hostname)}</b> y todas sus fechas de respaldo.<br/>Esta acción no se puede deshacer.`,
        showCancelButton: true,
        confirmButtonText: 'Sí, eliminar',
        cancelButtonText: 'Cancelar',
        background: '#0b132b',
        color: '#fff',
        confirmButtonColor: '#dc2626',
        cancelButtonColor: '#334155'
    });

    if (!confirmacion.isConfirmed) return;

    await guardarYRecargar('EliminarEquipo', { id: parseInt(equipoId) },
        '¡Equipo Eliminado!', 'El equipo se eliminó del plan de respaldos.',
        'No se pudo eliminar el equipo.');
}

// consulta de respaldos: calendario que se filtra solo al cambiar algo
const NOMBRES_MESES = ['', 'Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];

// el orden de aqui es el orden del resumen de arriba del calendario
const ESTATUS_CALENDARIO = {
    'Realizado': { clase: 'chip-realizado', icono: 'bi-check-circle-fill', plural: 'Realizados' },
    'En Curso': { clase: 'chip-encurso', icono: 'bi-clock-history', plural: 'En Curso' },
    'Pendiente': { clase: 'chip-pendiente', icono: 'bi-clock', plural: 'Pendientes' },
    'Atrasado': { clase: 'chip-atrasado', icono: 'bi-exclamation-triangle-fill', plural: 'Atrasados' }
};

// respaldos visibles por dia antes del boton "+N mas"
const MAX_CHIPS_POR_DIA = 3;

let consultaRespaldosActual = 0;

// ejecutivos de la tabla principal y los que tuvieron un equipo antes, solo los del area elegida si hay una
function cargarEjecutivosFiltroConsulta() {
    const areaSeleccionada = document.getElementById('filtroConsultaArea').value.toLowerCase();
    const selectEjecutivo = document.getElementById('filtroConsultaEjecutivo');
    const ejecutivos = new Map();

    document.querySelectorAll('#tablaEquiposBody tr[data-id]').forEach(tr => {
        const personalId = tr.dataset.personalid;
        if (!personalId) return;
        if (areaSeleccionada && (tr.dataset.area || '').toLowerCase() !== areaSeleccionada) return;
        if (!ejecutivos.has(personalId)) ejecutivos.set(personalId, tr.dataset.ejecutivo || '');
    });

    JSON.parse(selectEjecutivo.dataset.historicos || '[]').forEach(h => {
        if (areaSeleccionada && h.Area.toLowerCase() !== areaSeleccionada) return;
        if (!ejecutivos.has(String(h.Id))) ejecutivos.set(String(h.Id), h.Nombre);
    });

    selectEjecutivo.innerHTML = '<option value="">-- Todos los Ejecutivos --</option>';
    Array.from(ejecutivos.entries())
        .sort((a, b) => a[1].localeCompare(b[1], 'es'))
        .forEach(([id, nombre]) => {
            const option = document.createElement('option');
            option.value = id;
            option.textContent = nombre;
            selectEjecutivo.appendChild(option);
        });
}

async function ejecutarFiltroConsultaRespaldos() {
    const anio = parseInt(document.getElementById('filtroConsultaAnio').value);
    const mes = parseInt(document.getElementById('filtroConsultaMes').value);
    const area = document.getElementById('filtroConsultaArea').value;
    const personalId = document.getElementById('filtroConsultaEjecutivo').value;
    const contenedor = document.getElementById('calendarioRespaldos');

    const idConsulta = ++consultaRespaldosActual;
    limpiarTooltipsCalendario();
    contenedor.innerHTML = '<div class="text-muted text-center py-4">Cargando respaldos...</div>';

    const params = new URLSearchParams({ handler: 'ConsultaRespaldos', anio: anio, mes: mes });
    if (area) params.append('area', area);
    if (personalId) params.append('personalId', personalId);

    try {
        const response = await fetch(`?${params.toString()}`);
        if (!response.ok) throw new Error('Error al consultar respaldos');

        const respaldos = await response.json();
        if (idConsulta !== consultaRespaldosActual) return; // ya llego una consulta mas reciente, esta se ignora

        dibujarCalendarioRespaldos(anio, mes, respaldos, !!personalId);
    } catch (error) {
        console.error(error);
        contenedor.innerHTML = '<div class="text-danger text-center py-4">No se pudieron cargar los respaldos.</div>';
    }
}

function dibujarCalendarioRespaldos(anio, mes, respaldos, ejecutivoSeleccionado) {
    const contenedor = document.getElementById('calendarioRespaldos');
    const respaldosPorDia = {};
    respaldos.forEach(r => {
        (respaldosPorDia[r.dia] = respaldosPorDia[r.dia] || []).push(r);
    });

    const diasEnMes = new Date(anio, mes, 0).getDate();
    const primerDiaSemana = (new Date(anio, mes - 1, 1).getDay() + 6) % 7; // 0 = lunes
    const hoy = new Date();

    document.getElementById('lblMesCalendario').textContent = `${NOMBRES_MESES[mes]} ${anio}`;
    dibujarResumenCalendario(respaldos);

    let html = '<div class="cal-grid">';
    ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'].forEach((d, i) => {
        html += `<div class="cal-encabezado${i >= 5 ? ' cal-finde' : ''}">${d}</div>`;
    });

    for (let i = 0; i < primerDiaSemana; i++) {
        html += '<div class="cal-dia cal-vacio"></div>';
    }

    for (let dia = 1; dia <= diasEnMes; dia++) {
        const esHoy = hoy.getFullYear() === anio && hoy.getMonth() + 1 === mes && hoy.getDate() === dia;
        const diaSemana = (primerDiaSemana + dia - 1) % 7; // 5 = sabado, 6 = domingo
        const clases = 'cal-dia' + (esHoy ? ' cal-hoy' : '') + (diaSemana >= 5 ? ' cal-finde' : '');
        const respaldosDelDia = respaldosPorDia[dia] || [];

        html += `<div class="${clases}"><div class="cal-numero">${dia}</div>`;

        respaldosDelDia.forEach((r, indice) => {
            const estatus = ESTATUS_CALENDARIO[r.estatus] || ESTATUS_CALENDARIO['Pendiente'];
            // con ejecutivo filtrado se ve el estatus, sin filtro el nombre del ejecutivo
            const texto = ejecutivoSeleccionado ? r.estatus : r.ejecutivo;
            // se escapa cada dato porque el tooltip acepta HTML
            const detalle = `<b>${escaparHtml(r.estatus)}</b> - ${escaparHtml(r.ejecutivo)} (${escaparHtml(r.area)})`
                + `<br/>Equipo: ${escaparHtml(r.hostname)} (${escaparHtml(r.ip)})`
                + (r.observaciones ? `<br/>Observaciones: ${escaparHtml(r.observaciones)}` : '');
            // los que pasan del maximo se ocultan hasta dar clic en "+N mas"
            const oculto = indice >= MAX_CHIPS_POR_DIA ? ' chip-oculto' : '';

            html += `<div class="chip-cal ${estatus.clase}${oculto}" data-bs-toggle="tooltip" data-bs-html="true" data-bs-title="${escaparHtml(detalle)}">`
                + `<i class="bi ${estatus.icono} me-1"></i>${escaparHtml(texto)}</div>`;
        });

        const restantes = respaldosDelDia.length - MAX_CHIPS_POR_DIA;
        if (restantes > 0) {
            html += `<button type="button" class="chip-mas" data-restantes="${restantes}" onclick="alternarChipsDia(this)">+${restantes} más</button>`;
        }

        html += '</div>';
    }

    html += '</div>';

    if (respaldos.length === 0) {
        html += '<div class="text-muted text-center small mt-3">No hay respaldos programados en este mes con los filtros seleccionados.</div>';
    }

    limpiarTooltipsCalendario();
    contenedor.innerHTML = html;
    activarTooltipsCalendario();
}

function dibujarResumenCalendario(respaldos) {
    const resumen = document.getElementById('resumenCalendario');
    let html = '';

    Object.entries(ESTATUS_CALENDARIO).forEach(([nombre, estatus]) => {
        const total = respaldos.filter(r => r.estatus === nombre).length;
        html += `<span class="chip-cal chip-resumen ${estatus.clase}"><i class="bi ${estatus.icono} me-1"></i>${estatus.plural} <b>${total}</b></span>`;
    });

    resumen.innerHTML = html;
}

function alternarChipsDia(boton) {
    const dia = boton.closest('.cal-dia');
    const expandido = dia.classList.toggle('cal-expandido');
    boton.textContent = expandido ? 'Ver menos' : `+${boton.dataset.restantes} más`;
}

// se quitan antes de redibujar para que no se queden colgados
function activarTooltipsCalendario() {
    document.querySelectorAll('#calendarioRespaldos [data-bs-toggle="tooltip"]').forEach(el => {
        new bootstrap.Tooltip(el, { customClass: 'tooltip-respaldo', container: '#modalConsultarRespaldos' });
    });
}

function limpiarTooltipsCalendario() {
    document.querySelectorAll('#calendarioRespaldos [data-bs-toggle="tooltip"]').forEach(el => {
        bootstrap.Tooltip.getInstance(el)?.dispose();
    });
}

function cambiarMesConsulta(cambio) {
    const selectAnio = document.getElementById('filtroConsultaAnio');
    const selectMes = document.getElementById('filtroConsultaMes');

    const fecha = new Date(parseInt(selectAnio.value), parseInt(selectMes.value) - 1 + cambio, 1);
    seleccionarMesConsulta(fecha.getFullYear(), fecha.getMonth() + 1);
}

function irAMesActualConsulta() {
    const hoy = new Date();
    seleccionarMesConsulta(hoy.getFullYear(), hoy.getMonth() + 1);
}

function seleccionarMesConsulta(anio, mes) {
    const selectAnio = document.getElementById('filtroConsultaAnio');

    // si el año no esta en la lista (por las flechas) se agrega
    if (!Array.from(selectAnio.options).some(o => o.value === String(anio))) {
        const option = document.createElement('option');
        option.value = anio;
        option.textContent = anio;
        selectAnio.appendChild(option);
        Array.from(selectAnio.options)
            .sort((a, b) => a.value - b.value)
            .forEach(o => selectAnio.appendChild(o));
    }

    selectAnio.value = String(anio);
    document.getElementById('filtroConsultaMes').value = String(mes);
    ejecutarFiltroConsultaRespaldos();
}

document.addEventListener('DOMContentLoaded', function () {
    const modalConsulta = document.getElementById('modalConsultarRespaldos');
    if (!modalConsulta) return;

    cargarEjecutivosFiltroConsulta();

    document.getElementById('filtroConsultaArea').addEventListener('change', function () {
        cargarEjecutivosFiltroConsulta();
        ejecutarFiltroConsultaRespaldos();
    });
    ['filtroConsultaAnio', 'filtroConsultaMes', 'filtroConsultaEjecutivo'].forEach(id => {
        document.getElementById(id).addEventListener('change', ejecutarFiltroConsultaRespaldos);
    });

    modalConsulta.addEventListener('shown.bs.modal', ejecutarFiltroConsultaRespaldos);
    // al cerrar se quitan los tooltips para que no se queden visibles
    modalConsulta.addEventListener('hide.bs.modal', limpiarTooltipsCalendario);
});

function inicializarDragAndDrop() {
    const el = document.getElementById('tablaEquiposBody');
    if (!el || typeof Sortable === 'undefined') return;

    Sortable.create(el, {
        handle: '.drag-handle',
        animation: 150,
        ghostClass: 'sortable-ghost',
        // forceFallback para poder mostrar el cursor de mano agarrando al arrastrar
        forceFallback: true,
        onStart: function () {
            document.body.classList.add('arrastrando-fila');
        },
        onEnd: async function () {
            document.body.classList.remove('arrastrando-fila');

            const filas = el.querySelectorAll('tr[data-id]');
            const ordenIds = Array.from(filas).map(tr => parseInt(tr.dataset.id));

            try {
                await enviarJson('GuardarOrden', ordenIds);
            } catch (err) {
                console.error('Error al guardar el nuevo orden:', err);
            }
        }
    });
}

// color de cada area, igual que en Administracion de Personal
function aplicarColoresAreas() {
    const badges = document.querySelectorAll('.badge-area-sigest');

    badges.forEach(badge => {
        const area = (badge.dataset.area || badge.textContent || '').toLowerCase().trim();
        let clase = 'area-general';

        if (area.includes('dirección') || area.includes('direccion')) clase = 'area-direccion-general';
        else if (area.includes('ventas')) clase = 'area-ventas';
        else if (area.includes('cobranza')) clase = 'area-cobranza';
        else if (area.includes('consultor')) clase = 'area-consultoria';
        else if (area.includes('desarrollo')) clase = 'area-desarrollo';
        else if (area.includes('sistemas') || area.includes('ti')) clase = 'area-sistemas';
        else if (area.includes('soporte')) clase = 'area-soporte';
        else if (area.includes('admin') || area.includes('capital')) clase = 'area-administracion';
        else if (area.includes('conta') || area.includes('finanz')) clase = 'area-contabilidad';

        badge.classList.add(clase);
    });
}
