// animaciones de temporada; los colores y los demas adornos siguen en css/temporadas.css.
// Lo que vuela y cae lo mueve GSAP en temporadas-escena.js, que corre en un worker para no frenar la pagina.
// La clase con-escena la pone el head cuando el navegador puede con la escena
(() => {
    const temporada = document.documentElement.dataset.temporada || 'general';
    if (!document.documentElement.classList.contains('con-escena')) return;

    const claro = () => document.documentElement.dataset.tema === 'claro';

    // ---- dibujos ----
    const HOJA = 'M0-11L3-6L8-8L7-3L12-1L7 3L8 7L2 6L0 9L-2 6L-8 7L-7 3L-12-1L-7-3L-8-8L-3-6Z';
    const HOJA_LARGA = 'M0-11Q9-2 0 10Q-9-2 0-11Z';
    const MURCIELAGO = 'M0-4L2-7L3-3Q10-12 20-8Q15-5 15 1Q10-2 7 3Q3 1 0 7Q-3 1-7 3Q-10-2-15 1Q-15-5-20-8Q-10-12-3-3L-2-7Z';
    const COPO = [0, 60, 120].map(g => `<path transform="rotate(${g})" d="M0-10V10M-3.5-8L0-5L3.5-8M-3.5 8L0 5L3.5 8"/>`).join('');

    // los svg se pasan a mapa de bits, en el worker no se pueden abrir y pintarlos en cada cuadro es muy pesado
    function aMapa(src, w, h) {
        return new Promise(listo => {
            const img = new Image();
            img.onload = () => {
                const c = document.createElement('canvas');
                c.width = w;
                c.height = h;
                c.getContext('2d').drawImage(img, 0, 0, w, h);
                listo(createImageBitmap(c));
            };
            img.onerror = () => listo(null);
            img.src = src;
        });
    }

    const aUrl = svg => 'data:image/svg+xml,' + encodeURIComponent(svg);
    const dibujo = svg => aMapa(aUrl(`<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" viewBox="-24 -24 48 48">${svg}</svg>`), 96, 96);

    const hoja = (d, color) => dibujo(`<path transform="scale(1.6)" d="${d}" fill="${color}"/><path d="M0-10V22" stroke="#7c2d12" stroke-width="1.6"/>`);
    const copo = color => dibujo(`<g transform="scale(1.9)" fill="none" stroke="${color}" stroke-width="1.3" stroke-linecap="round">${COPO}</g>`);
    const papel = color => dibujo(`<rect x="-12" y="-7" width="24" height="14" rx="2" fill="${color}"/>`);
    const bola = color => dibujo(`<circle r="9" fill="${color}"/>`);
    const regalo = (caja, moño) => dibujo(`<rect x="-14" y="-8" width="28" height="24" rx="2" fill="${caja}"/><path d="M0-8V16M-14 1H14" stroke="${moño}" stroke-width="5"/><path d="M0-9Q-14-20-9-9ZM0-9Q14-20 9-9Z" fill="${moño}"/>`);
    const dulce = color => dibujo(`<path d="M-9 0L-20-8V8ZM9 0L20-8V8Z" fill="#fbbf24"/><circle r="10" fill="${color}"/><path d="M-6-7Q2 0-4 9M3-9Q9 0 4 9" stroke="#fff" stroke-width="3" fill="none"/>`);
    const calabaza = () => dibujo('<ellipse rx="19" ry="14" cy="3" fill="#ea7a1c"/><ellipse rx="9" ry="14" cy="3" fill="#f59331"/><path d="M0-10Q0-18 6-19" stroke="#3f7d2b" stroke-width="4" fill="none"/><path d="M-11 0L-7-6L-3 0ZM3 0L7-6L11 0ZM-11 6Q0 15 11 6Q0 10-11 6Z" fill="#3b1a08"/>');
    const sombrero = () => dibujo('<path d="M-22 6Q0 20 22 6Q20 15 0 15T-22 6Z" fill="#c98a3c"/><path d="M-10 10Q-9-12 0-13Q9-12 10 10Q0 15-10 10Z" fill="#dba04e"/><path d="M-10 6Q0 11 10 6V2Q0 7-10 2Z" fill="#0a8f5b"/>');

    // iconos de soporte para el resto del año
    const icono = (d, color) => dibujo(`<g transform="scale(1.15)" fill="none" stroke="${color}" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">${d}</g>`);
    const ICONOS = [
        ['<path d="M-3-15H3L4-10L9-8L13-11L16-7L12-3V3L16 7L13 11L9 8L4 10L3 15H-3L-4 10L-9 8L-13 11L-16 7L-12 3V-3L-16-7L-13-11L-9-8L-4-10Z"/><circle r="4.5"/>', '#0ea5e9'],
        ['<rect x="-13" y="-11" width="26" height="17" rx="2"/><path d="M-18 10H18M-6-5L-9-2.5L-6 0M6-5L9-2.5L6 0"/>', '#6366f1'],
        ['<path d="M0-15L13-10V-1Q12 10 0 15Q-12 10-13-1V-10ZM-6 0L-1 5L7-5"/>', '#14b8a6'],
        ['<path d="M-16-4Q0-18 16-4M-10 2Q0-7 10 2"/><circle cy="8" r="2.5"/>', '#14b8a6'],
        ['<path d="M-16-9H16V-4Q11 0 16 4V9H-16V4Q-11 0-16-4ZM-4-4H8M-4 3H4"/>', '#0ea5e9'],
        ['<path d="M-11 9Q-19 8-17 0Q-15-6-8-5Q-5-14 4-12Q11-10 11-4Q19-3 18 4Q17 9 11 9Z"/>', '#6366f1'],
        ['<path d="M-15-11H15V6H-3L-10 13V6H-15ZM-7-2.5H-6M0-2.5H1M7-2.5H8"/>', '#0ea5e9'],
        ['<path d="M-7-12L9 2L1 3L5 11L1 13L-3 5L-8 10Z"/>', '#14b8a6']
    ];
    const boleto = color => dibujo(`<path d="M-20-12H20V-5Q14 0 20 5V12H-20V5Q-14 0-20-5Z" fill="${color}"/><path d="M-8-4H10M-8 4H4" stroke="#fff" stroke-width="3" stroke-linecap="round"/>`);
    const resuelto = () => dibujo('<circle r="16" fill="#10b981"/><path d="M-7 0L-2 6L8-5" fill="none" stroke="#fff" stroke-width="4" stroke-linecap="round" stroke-linejoin="round"/>');

    const EPOCAS = {
        general: {
            cae: () => ICONOS.map(([d, color]) => icono(d, color)),
            suelta: () => [boleto('#0284c7'), boleto('#6366f1'), resuelto()],
            chispas: ['#38bdf8', '#14b8a6', '#818cf8'], giro: 0, vaiven: 22, caida: [-16, -44]
        },
        navidad: {
            cae: claro => claro ? [copo('#8dbde8'), copo('#a9cdee'), bola('#b7d6f1')] : [copo('#e8f4ff'), copo('#a5cdf0'), bola('#d6e9fa')],
            suelta: () => [regalo('#d42a2a', '#fbbf24'), regalo('#1f8a5a', '#fff'), regalo('#2f7fc0', '#fde68a')],
            chispas: ['#f2c14e', '#e8505b', '#5fb4e8'], giro: 0.4, vaiven: 26, caida: [22, 62]
        },
        otono: {
            cae: () => [hoja(HOJA, '#ea580c'), hoja(HOJA, '#b91c1c'), hoja(HOJA_LARGA, '#f59e0b'), hoja(HOJA_LARGA, '#c2410c')],
            suelta: () => [calabaza(), dulce('#9b5fd0'), dulce('#ea580c')],
            chispas: ['#a855f7', '#84cc16', '#f97316'], giro: 1.3, vaiven: 60, caida: [28, 70]
        },
        independencia: {
            cae: claro => [papel('#0a8f5b'), papel('#d4213d'), papel(claro ? '#dfe5e1' : '#ffffff'), bola('#e8b93c')],
            suelta: () => [sombrero(), regalo('#0a8f5b', '#fff'), regalo('#d4213d', '#fff')],
            chispas: ['#16a34a', '#e8b93c', '#d4213d'], giro: 2.2, vaiven: 34, caida: [32, 80]
        }
    };
    const epoca = EPOCAS[temporada];

    // ---- escena ----
    function lienzo(clase) {
        const c = document.createElement('canvas');
        c.className = 'temp-lienzo ' + clase;
        c.setAttribute('aria-hidden', 'true');
        document.body.append(c);
        return c.transferControlToOffscreen();
    }

    const medidas = () => ({ ancho: innerWidth, alto: innerHeight, escala: Math.min(devicePixelRatio || 1, 1.25) });

    // el personaje va en dos cuadros, uno por cada posicion de las patas, las alas o las luces
    async function cuadrosPersonaje() {
        const url = getComputedStyle(document.documentElement).getPropertyValue('--temp-vuelo').match(/url\(["']?([^"')]+)/)[1];
        const svg = await (await fetch(new URL(url, document.querySelector('link[href*="css/temporadas."]').href))).text();
        const [, w, h] = svg.match(/viewBox="0 0 (\d+) (\d+)"/).map(Number);
        const quieto = svg.replace(/<style>[\s\S]*?<\/style>/, '');
        const sinGrupo = clase => quieto.replace('>', `><style>.${clase}{display:none}</style>`);
        return Promise.all((temporada === 'navidad' ? ['p1', 'p2'] : temporada === 'independencia' ? ['a1', 'a2'] : temporada === 'general' ? ['x', 'luz'] : ['x']).map(c => aMapa(aUrl(sinGrupo(c)), w * 2, h * 2)));
    }

    async function iniciarEscena() {
        const [oscuros, claros, suelta, personaje, murcielagos] = await Promise.all([
            Promise.all(epoca.cae(false)), Promise.all(epoca.cae(true)), Promise.all(epoca.suelta()), cuadrosPersonaje(),
            Promise.all(['#a56be0', '#6d3496'].map(color => dibujo(`<path transform="scale(1.15)" d="${MURCIELAGO}" fill="${color}"/>`)))
        ]);

        const escena = new Worker(document.querySelector('script[data-escena]').dataset.escena);
        const fondo = lienzo(''), frente = lienzo('temp-lienzo-frente');
        const { chispas, giro, vaiven, caida } = epoca;
        escena.postMessage({
            tipo: 'inicio', temporada, fondo, frente, claro: claro(), ...medidas(),
            epoca: { chispas, giro, vaiven, caida }, oscuros, claros, suelta, personaje, murcielagos
        }, [fondo, frente]);

        const avisar = (tipo, datos) => escena.postMessage({ tipo, ...datos });
        addEventListener('resize', () => avisar('medidas', medidas()));
        addEventListener('pointermove', e => avisar('cursor', { x: e.clientX, y: e.clientY }), { passive: true });
        document.documentElement.addEventListener('pointerleave', () => avisar('cursor', { x: -999, y: -999 }));

        let antes = scrollY;
        addEventListener('scroll', () => { avisar('desplaza', { salto: scrollY - antes }); antes = scrollY; }, { passive: true });

        document.addEventListener('click', e => {
            if (e.clientX && e.target.closest('button, .btn, .layout-link, .opc-item, .activity-card')) avisar('clic', { x: e.clientX, y: e.clientY });
        });

        new MutationObserver(() => avisar('tema', { claro: claro() })).observe(document.documentElement, { attributeFilter: ['data-tema'] });
        // con un modal abierto el fondo no se ve, se deja de pintar
        new MutationObserver(() => avisar('modal', { abierto: document.body.matches('.modal-open, .swal2-shown') })).observe(document.body, { attributeFilter: ['class'] });
    }

    // primero abre la pantalla y ya que quedo libre arranca la escena
    const enCalma = window.requestIdleCallback || (f => setTimeout(f, 200));
    addEventListener('load', () => enCalma(() => iniciarEscena().catch(e => console.warn('Temporada:', e)), { timeout: 1500 }));

    // ---- entrada: la hace el navegador con animate(), los paneles entran por css ----
    const entradas = [];
    const RESORTE = 'cubic-bezier(0.34, 1.4, 0.64, 1)';

    function entra(elemento, desde, duration, delay, origen) {
        if (origen) {
            elemento.style.transformBox = 'fill-box';
            elemento.style.transformOrigin = origen;
        }
        entradas.push(elemento.animate([desde, {}], { duration, delay, easing: RESORTE, fill: 'backwards' }));
    }

    // se crean hasta que la grafica se ve; dejarlas en pausa pone a trabajar a la pagina todo el tiempo
    const observador = new IntersectionObserver(vistos => vistos.filter(v => v.isIntersecting).forEach(({ target }) => {
        observador.unobserve(target);
        animarGrafica(target);
        target.classList.remove('temp-por-ver');
    }), { threshold: 0.15 });

    function animarGrafica(svg) {
        const medida = (b, lado) => parseFloat(b.getAttribute(lado)) || 0;
        const barras = [...svg.querySelectorAll('rect')].filter(b => b.closest('g, rect:has(title)') && medida(b, 'width') > 2);
        const partes = [...svg.querySelectorAll('path.g-separador')];
        const puntos = partes.length ? [] : [...svg.querySelectorAll('circle[r]')];

        barras.forEach((b, i) => {
            const deLado = medida(b, 'width') > medida(b, 'height') || medida(b, 'height') < 20;
            entra(b, { scale: deLado ? '0 1' : '1 0' }, 700, i * 60, deLado ? 'left' : 'bottom');
        });
        partes.forEach((p, i) => entra(p, { scale: '0', opacity: 0 }, 600, i * 80, 'center'));
        puntos.forEach((p, i) => entra(p, { scale: '0' }, 450, 150 + i * 50, 'center'));
        svg.querySelectorAll('polygon:not(.g-linea)').forEach(p => entra(p, { scale: '0' }, 700, 80, 'center'));
        svg.querySelectorAll('.g-adorno').forEach((a, i) => entra(a, { opacity: 0 }, 300, 500 + i * 30));
    }

    // el numero cuenta desde cero y al final queda el texto original
    const numeros = [];

    function contar(valor) {
        const nodo = [...valor.childNodes].find(n => n.nodeType === 3 && /^\s*\d+([.,]\d+)?\s*$/.test(n.data));
        if (!nodo) return;
        const original = nodo.data, meta = parseFloat(original.replace(',', '.')), decimales = /[.,]\d/.test(original) ? 1 : 0;
        const inicio = performance.now(), numero = { termina() { nodo.data = original; numero.listo = true; } };
        numeros.push(numero);
        (function paso() {
            if (numero.listo) return;
            const f = Math.min((performance.now() - inicio) / 900, 1);
            if (f === 1) return numero.termina();
            nodo.data = (meta * (1 - (1 - f) ** 3)).toFixed(decimales);
            requestAnimationFrame(paso);
        })();
    }

    // despues de que la pagina ponga sus adornos en las graficas
    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('.grafica-svg').forEach(svg => {
            svg.classList.add('temp-por-ver');
            observador.observe(svg);
        });
        document.querySelectorAll('.ind-kpi-valor').forEach(contar);
    });

    // al imprimir todo queda en su estado final
    addEventListener('beforeprint', () => {
        entradas.forEach(a => a.finish());
        numeros.forEach(n => n.termina());
    });
})();
