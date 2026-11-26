// las graficas ya vienen en svg desde el servidor (GraficasSvg.cs)

// copia las observaciones al reporte, si no hay el panel no sale
function prepararObservaciones() {
    const texto = document.getElementById('txtObservaciones').value.trim();
    document.getElementById('printObservacionesText').innerText = texto;
    document.getElementById('panelObservaciones').classList.toggle('d-print-none', texto === '');
}

// al imprimir el tablero se pone en blanco con textos oscuros (el PDF se arma en IndicadoresPdf.cs)
function modoImpresion(activo) {
    document.getElementById('seccionImpresion').classList.toggle('modo-impresion', activo);
}

function imprimirReporte() {
    prepararObservaciones();
    imprimirConNombre('ReporteIndicadoresYMetricas');
}

window.addEventListener('beforeprint', () => modoImpresion(true));
window.addEventListener('afterprint', () => modoImpresion(false));

// los filtros se aplican solos al cambiar una fecha o el origen
function inicializarFiltrosAutomaticos() {
    const form = document.getElementById('formFiltros');
    if (!form) return;

    form.addEventListener('change', () => {
        // solo cuando ya estan las dos fechas
        if (form.FechaInicio.value && form.FechaFin.value) form.submit();
    });

    // el mes a comparar esta en la grafica, fuera del formulario
    document.getElementById('CompararCon')?.addEventListener('change', () => form.submit());
}

document.addEventListener('DOMContentLoaded', inicializarFiltrosAutomaticos);
