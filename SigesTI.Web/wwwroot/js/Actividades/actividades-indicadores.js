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

// adornos de temporada en las barras y el pastel, solo se ven en pantalla (temporadas.css)
function ponerAdorno(svg, clase, x, y, ancho, alto) {
    const adorno = document.createElementNS('http://www.w3.org/2000/svg', 'foreignObject');
    adorno.setAttribute('class', clase);
    adorno.setAttribute('x', x);
    adorno.setAttribute('y', y);
    adorno.setAttribute('width', ancho);
    adorno.setAttribute('height', alto);
    adorno.append(document.createElement('div'));
    svg.append(adorno);
    return adorno;
}

// adorno cuadrado con su centro en ese punto
function ponerAdornoCentrado(svg, clase, cx, cy, lado) {
    ponerAdorno(svg, clase, cx - lado / 2, cy - lado / 2, lado, lado);
}

// serie de luces de un punto a otro, siempre de izquierda a derecha para que no queden de cabeza
function ponerLuces(svg, x1, y1, x2, y2) {
    if (x2 < x1) [x1, y1, x2, y2] = [x2, y2, x1, y1];
    const largo = Math.hypot(x2 - x1, y2 - y1);
    if (largo < 8) return;

    const luces = ponerAdorno(svg, `g-adorno g-adorno-luces${largo < 32 ? ' g-adorno-angosto' : ''}`, x1, y1 - 4, largo, 8);
    luces.setAttribute('transform', `rotate(${Math.atan2(y2 - y1, x2 - x1) * 180 / Math.PI} ${x1} ${y1})`);
}

// clientes frecuentes: luces en la linea y gorro en el circulo
function adornarPaletas(svg) {
    svg.querySelectorAll('line + circle').forEach(circulo => {
        const cx = circulo.cx.baseVal.value;
        const cy = circulo.cy.baseVal.value;
        const radio = circulo.r.baseVal.value;

        ponerLuces(svg, circulo.previousElementSibling.x1.baseVal.value, cy, cx - radio, cy);
        ponerAdorno(svg, 'g-adorno g-adorno-gorro', cx - radio * 1.2, cy - radio * 2.4, radio * 2.4, radio * 2);
    });
}

// escalados: luces en la orilla de la telaraña y una figura en cada punto
function adornarRadar(svg) {
    const orilla = [...svg.querySelectorAll('polygon.g-linea')].pop();
    if (!orilla) return;

    const puntas = [...orilla.points];
    puntas.forEach((punta, i) => {
        const siguiente = puntas[(i + 1) % puntas.length];
        ponerLuces(svg, punta.x, punta.y, siguiente.x, siguiente.y);
    });

    svg.querySelectorAll('circle').forEach(punto => {
        ponerAdornoCentrado(svg, 'g-adorno g-adorno-punto', punto.cx.baseVal.value, punto.cy.baseVal.value, 20);
    });
}

// servicios internos y externos: luces arriba y abajo de la franja y una figura donde se juntan las partes
function adornarFranja(svg) {
    const partes = [...svg.querySelectorAll('rect[rx="7"]')];
    if (!partes.length) return;

    const inicio = partes[0].x.baseVal.value;
    const fin = Math.max(...partes.map(p => p.x.baseVal.value + p.width.baseVal.value));
    const arriba = partes[0].y.baseVal.value;
    const alto = partes[0].height.baseVal.value;

    ponerLuces(svg, inicio + 4, arriba, fin - 4, arriba);
    ponerLuces(svg, inicio + 4, arriba + alto, fin - 4, arriba + alto);
    if (partes[1]) ponerAdornoCentrado(svg, 'g-adorno g-adorno-figura', partes[1].x.baseVal.value, arriba + alto / 2, 20);
}

function adornarGraficas() {
    document.querySelectorAll('.grafica-svg').forEach(svg => {
        adornarPaletas(svg);
        adornarRadar(svg);
        adornarFranja(svg);

        // barras y columnas; los cuadros de la leyenda no traen title
        svg.querySelectorAll('rect').forEach(barra => {
            const { x, y, width, height } = barra;
            const ancho = width.baseVal.value;
            if (ancho < 5 || barra.closest('g:has(rect[rx="7"])') || !barra.closest('g, rect:has(title)')) return;

            ponerAdorno(svg, ancho < 24 ? 'g-adorno g-adorno-angosto' : 'g-adorno',
                x.baseVal.value, y.baseVal.value - 2, ancho, Math.min(7, height.baseVal.value + 2));
        });

        // el pastel viene en partes, se juntan para saber donde queda el circulo
        const partes = [...svg.querySelectorAll('path.g-separador')].map(p => p.getBBox());
        if (!partes.length) return;

        const izquierda = Math.min(...partes.map(p => p.x));
        const arriba = Math.min(...partes.map(p => p.y));
        const radio = (Math.max(...partes.map(p => p.x + p.width)) - izquierda) / 2;
        // el dibujo mide 1.25 veces el pastel
        ponerAdornoCentrado(svg, 'g-adorno g-adorno-pastel', izquierda + radio, arriba + radio, radio * 2.5);
    });
}

document.addEventListener('DOMContentLoaded', adornarGraficas);
