// escena de temporada: corre en un worker y dibuja en los dos lienzos que manda temporadas.js
self.window = self;
importScripts('../lib/gsap/gsap.min.js', '../lib/gsap/MotionPathPlugin.min.js');
gsap.registerPlugin(MotionPathPlugin);
gsap.ticker.fps(30);

const azar = gsap.utils.random;
const cursor = { x: -999, y: -999 };
let avisos = {};

onmessage = ({ data }) => data.tipo === 'inicio' ? iniciar(data) : avisos[data.tipo]?.(data);

function iniciar({ temporada, epoca, oscuros, claros, suelta: queSuelta, personaje, murcielagos, ...inicio }) {
    const fondo = inicio.fondo.getContext('2d'), frente = inicio.frente.getContext('2d');
    let { ancho, alto, claro } = inicio, modal = false, salto = 0;
    let dibujos = claro ? claros : oscuros;
    const chico = ancho < 768;

    function medir({ ancho: w, alto: h, escala }) {
        ancho = w;
        alto = h;
        [fondo, frente].forEach(ctx => {
            ctx.canvas.width = w * escala;
            ctx.canvas.height = h * escala;
            ctx.setTransform(escala, 0, 0, escala, 0, 0);
        });
    }

    medir(inicio);

    // ---- lo que cae: cada pieza lleva su velocidad, su vaiven y su giro ----
    // de enero a agosto son iconos que suben, derechos y unidos con lineas como una red
    const red = temporada === 'general';
    const piezas = Array.from({ length: chico ? 24 : 48 }, () => {
        const cerca = Math.random();
        return {
            cerca, img: azar(dibujos), x: azar(0, ancho), y: azar(-40, alto), vx: 0, vy: 0,
            baja: gsap.utils.interpolate(epoca.caida[0], epoca.caida[1], cerca), lado: red ? 22 + cerca * 24 : 12 + cerca * 26,
            fase: azar(0, 6.28), ritmo: azar(0.5, 1.2), angulo: red ? azar(-0.3, 0.3) : azar(0, 6.28), giro: azar(-1, 1) * epoca.giro
        };
    });

    // rafagas de viento de vez en cuando
    const viento = { x: 0 };
    (function sopla() {
        gsap.timeline({ onComplete: sopla })
            .to(viento, { x: azar([-1, 1]) * azar(40, 130), duration: 1.6, ease: 'sine.inOut' }, azar(4, 9))
            .to(viento, { x: 0, duration: 2.6, ease: 'sine.inOut' }, '>0.8');
    })();

    function unirPiezas() {
        const largo = 170;
        fondo.lineWidth = 1.2;
        fondo.strokeStyle = claro ? '#0284c7' : '#38bdf8';
        piezas.forEach((a, i) => {
            for (const b of piezas.slice(i + 1)) {
                const d = Math.hypot(a.x - b.x, a.y - b.y);
                if (d > largo) continue;
                fondo.globalAlpha = (1 - d / largo) * 0.45;
                fondo.beginPath();
                fondo.moveTo(a.x, a.y);
                fondo.lineTo(b.x, b.y);
                fondo.stroke();
            }
        });
        fondo.globalAlpha = 1;
    }

    function moverPiezas(dt, t) {
        if (red) unirPiezas();

        for (const p of piezas) {
            // el cursor las empuja
            const dx = p.x - cursor.x, dy = p.y - cursor.y, d = Math.hypot(dx, dy);
            if (d < 130 && d > 0) {
                p.vx += dx / d * (130 - d) * 9 * dt;
                p.vy += dy / d * (130 - d) * 9 * dt;
            }
            p.vx *= 1 - 2.2 * dt;
            p.vy *= 1 - 2.2 * dt;

            p.x += (Math.sin(t * p.ritmo + p.fase) * epoca.vaiven + viento.x * (0.4 + p.cerca) + p.vx) * dt;
            p.y += (p.baja + p.vy) * dt - salto * (0.08 + p.cerca * 0.22);
            p.angulo += (p.giro + p.vx * 0.01) * dt;

            if (p.y > alto + 40) { p.y = -40; p.x = azar(0, ancho); }
            if (p.y < -60) { p.y = alto + 30; if (red) p.x = azar(0, ancho); }
            if (p.x > ancho + 40) p.x = -40;
            if (p.x < -40) p.x = ancho + 40;

            // el papel y las hojas voltean al caer
            const volteo = temporada === 'navidad' || red ? 1 : Math.cos(t * p.ritmo * 2 + p.fase);
            pinta(fondo, p.img, p.x, p.y, p.lado, p.angulo, 0.35 + p.cerca * 0.5, volteo);
        }
        salto = 0;
    }

    function pinta(ctx, img, x, y, lado, angulo, opaco, sx = 1, sy = 1) {
        if (opaco <= 0) return;
        ctx.save();
        ctx.globalAlpha = opaco;
        ctx.translate(x, y);
        ctx.rotate(angulo);
        ctx.scale(sx, sy);
        ctx.drawImage(img, -lado / 2, -lado / 2, lado, lado);
        ctx.restore();
    }

    // ---- chispas y piezas sueltas: GSAP mueve los valores y aqui solo se pintan ----
    const sueltas = new Set();

    function suelta(datos, cambios) {
        const s = { ctx: fondo, opaco: 1, angulo: 0, sx: 1, sy: 1, ...datos };
        sueltas.add(s);
        return gsap.to(s, { ...cambios, onComplete: () => sueltas.delete(s) });
    }

    function pintarSueltas() {
        for (const s of sueltas) {
            if (s.img) { pinta(s.ctx, s.img, s.x, s.y, s.lado, s.angulo, s.opaco, s.sx, s.sy); continue; }
            s.ctx.globalAlpha = Math.max(s.opaco, 0);
            s.ctx.fillStyle = s.color;
            s.ctx.beginPath();
            s.ctx.arc(s.x, s.y, Math.max(s.radio, 0), 0, 6.29);
            s.ctx.fill();
        }
        fondo.globalAlpha = frente.globalAlpha = 1;
    }

    function estallido(ctx, x, y, cuantas, fuerza) {
        const color = azar(epoca.chispas);
        for (let i = 0; i < cuantas; i++) {
            const a = i / cuantas * 6.28 + azar(-0.1, 0.1), r = fuerza * azar(0.55, 1), dura = azar(1, 1.7);
            const s = { ctx, x, y, radio: azar(1.8, 3.2), color: i % 3 ? color : azar(epoca.chispas), opaco: 1 };
            sueltas.add(s);
            gsap.to(s, { x: x + Math.cos(a) * r, duration: dura, ease: 'power3.out' });
            // sale disparada y luego la gana el peso
            gsap.timeline({ onComplete: () => sueltas.delete(s) })
                .to(s, { y: y + Math.sin(a) * r, duration: dura * 0.6, ease: 'power3.out' })
                .to(s, { y: `+=${fuerza * 0.35}`, duration: dura * 0.6, ease: 'power1.in' })
                .to(s, { opaco: 0, radio: 0.4, duration: dura * 0.6 }, '<');
        }
    }

    // ---- personaje: vuela en curvas distintas cada vez, deja chispas y va soltando cosas ----
    const w = chico ? 220 : 300, h = w * personaje[0].height / personaje[0].width;
    const heroe = { x: -999, y: 0, angulo: 0, sentido: 1 };

    function vuela(sentido) {
        const sale = sentido > 0 ? -w : ancho + w, llega = sentido > 0 ? ancho + w : -w;
        const altura = () => azar(130, Math.max(alto - 170, 160));
        const puntos = [0, 0.22, 0.45, 0.7, 1].map(f => ({ x: sale + (llega - sale) * f, y: altura() }));

        // la bruja y el aguila a veces dan una vuelta completa a medio camino
        const vuelta = temporada !== 'navidad' && !chico && Math.random() < 0.6;
        if (vuelta) {
            const { x } = puntos[2], r = 110, y = Math.max(alto * 0.62, 2 * r + 110);
            puntos.splice(2, 1, { x, y }, { x: x + r * sentido, y: y - r }, { x, y: y - 2 * r }, { x: x - r * sentido, y: y - r }, { x: x + 20 * sentido, y });
        }

        Object.assign(heroe, puntos[0], { sentido, angulo: 0 });
        let antes = { ...puntos[0] }, chispa = 0;

        gsap.to(heroe, {
            duration: (chico ? 9 : gsap.utils.clamp(11, 20, ancho / 95)) + (vuelta ? 4 : 0),
            ease: 'none',
            motionPath: { path: puntos, curviness: 1.3 },
            onUpdate() {
                const vx = heroe.x - antes.x, vy = heroe.y - antes.y;
                if (vx || vy) {
                    const meta = gsap.utils.clamp(-0.35, 0.35, Math.atan2(vy, Math.abs(vx) + 0.01) * 0.55) * sentido;
                    heroe.angulo += (meta - heroe.angulo) * 0.07;
                }
                antes = { x: heroe.x, y: heroe.y };

                if (++chispa % 4 === 0) {
                    suelta({ x: heroe.x - sentido * w * 0.43, y: heroe.y + h * azar(0, 0.3), radio: azar(1.5, 3.4), color: azar(epoca.chispas) },
                        { y: `+=${azar(15, 50)}`, x: `-=${azar(0, 30) * sentido}`, radio: 0, opaco: 0, duration: azar(0.8, 1.6), ease: 'power1.out' });
                }
            },
            onComplete: () => gsap.delayedCall(azar(1.5, 4), vuela, [-sentido])
        });
    }

    function pintarHeroe(t) {
        if (heroe.x < -w || heroe.x > ancho + w) return;
        const img = personaje[Math.floor(t * 4) % personaje.length];
        fondo.save();
        fondo.translate(heroe.x, heroe.y + Math.sin(t * 3) * 4);
        fondo.rotate(heroe.angulo);
        fondo.scale(heroe.sentido, 1);
        fondo.drawImage(img, -w / 2, -h / 2, w, h);
        fondo.restore();
    }

    vuela(1);

    (function dejaCaer() {
        gsap.delayedCall(azar(1.8, 3.4), () => {
            if (heroe.x > 60 && heroe.x < ancho - 60) {
                const s = { ctx: fondo, img: azar(queSuelta), x: heroe.x, y: heroe.y + 20, lado: 34, angulo: 0, opaco: 1, sx: 1, sy: 1 };
                const piso = alto - 24, dura = 0.6 + (piso - s.y) / 420;
                sueltas.add(s);
                gsap.to(s, { x: `+=${azar(-70, 70)}`, angulo: azar(-1, 1) * 6.28, duration: dura + 0.9, ease: 'power1.out' });
                // rebota, se aplasta tantito y desaparece
                gsap.timeline({ onComplete: () => sueltas.delete(s) })
                    .to(s, { y: piso, duration: dura + 0.9, ease: 'bounce.out' })
                    .to(s, { sx: 1.2, sy: 0.8, duration: 0.1, yoyo: true, repeat: 1 }, dura * 0.45)
                    .to(s, { opaco: 0, duration: 0.8 }, '+=2');
            }
            dejaCaer();
        });
    })();

    // ---- lo propio de cada epoca ----
    const especial = {
        // una señal que va brincando de un icono a otro por la red
        general() {
            let aqui = azar(piezas);
            const pasadas = [aqui], s = { ctx: fondo, x: aqui.x, y: aqui.y, radio: 4, color: '#f59e0b', opaco: 1 };
            const lejos = p => Math.hypot(p.x - aqui.x, p.y - aqui.y);
            sueltas.add(s);

            (function brinca() {
                const sigue = piezas.filter(p => !pasadas.includes(p) && lejos(p) < 240).sort((a, b) => lejos(a) - lejos(b))[0];
                if (!sigue || pasadas.length > 6) {
                    sueltas.delete(s);
                    return estallido(fondo, s.x, s.y, 18, 60);
                }
                const de = { x: s.x, y: s.y }, paso = { f: 0 };
                pasadas.push(aqui = sigue);
                gsap.to(paso, {
                    f: 1, duration: 0.45, ease: 'sine.inOut', onComplete: brinca,
                    onUpdate() {
                        s.x = de.x + (sigue.x - de.x) * paso.f;
                        s.y = de.y + (sigue.y - de.y) * paso.f;
                        suelta({ x: s.x, y: s.y, radio: 2.6, color: '#fbbf24' }, { radio: 0, opaco: 0, duration: 0.5 });
                    }
                });
            })();
            return azar(1.8, 3.5);
        },
        // cohetes que suben y truenan
        independencia() {
            const x = azar(ancho * 0.06, ancho * 0.94), y = azar(alto * 0.12, alto * 0.5);
            suelta({ x, y: alto, radio: 2.6, color: '#e8b93c' }, { y, x: x + azar(-20, 20), radio: 1.4, duration: 1.1, ease: 'power2.out' })
                .then(() => estallido(fondo, x, y, chico ? 26 : 44, azar(80, 150)));
            return azar(1.6, 3.4);
        },
        // parvada de murcielagos que cruza aleteando
        otono() {
            const sentido = azar([-1, 1]), y = azar(alto * 0.15, alto * 0.7);
            const img = murcielagos[+claro];
            for (let i = 0; i < (chico ? 5 : 9); i++) {
                const sale = sentido > 0 ? -60 : ancho + 60, dura = azar(4.5, 6.5), espera = i * 0.18;
                const m = { ctx: fondo, img, x: sale - sentido * azar(0, 90), y: y + azar(-70, 70), lado: azar(26, 50), angulo: 0, opaco: 0.9, sx: 1, sy: 1 };
                sueltas.add(m);
                gsap.to(m, { sy: 0.35, duration: azar(0.12, 0.18), yoyo: true, repeat: 50, ease: 'sine.inOut' });
                gsap.to(m, { y: `+=${azar(-130, 130)}`, duration: dura / 2, yoyo: true, repeat: 1, ease: 'sine.inOut', delay: espera });
                gsap.to(m, { x: sale + sentido * (ancho + 220), duration: dura, delay: espera, ease: 'none', onComplete: () => { gsap.killTweensOf(m); sueltas.delete(m); } });
            }
            return azar(7, 12);
        },
        // estrella fugaz
        navidad() {
            const x = azar(ancho * 0.1, ancho * 0.7), y = azar(20, alto * 0.35), largo = azar(260, 460);
            for (let i = 0; i < 26; i++) {
                suelta({ x, y, radio: 3.2 - i * 0.11, color: i < 3 ? (claro ? '#f2a81d' : '#ffffff') : '#f2c14e', opaco: 1 - i / 28 },
                    { x: x + largo, y: y + largo * 0.42, opaco: 0, duration: 1.3, delay: i * 0.014, ease: 'power1.in' });
            }
            return azar(3.5, 7);
        }
    }[temporada];

    (function otraVez() {
        gsap.delayedCall(especial(), otraVez);
    })();

    // ---- lo que avisa la pagina ----
    avisos = {
        medidas: medir,
        cursor: ({ x, y }) => Object.assign(cursor, { x, y }),
        desplaza: d => salto += d.salto,
        modal: d => modal = d.abierto,
        tema(d) {
            claro = d.claro;
            dibujos = claro ? claros : oscuros;
            piezas.forEach(p => p.img = azar(dibujos));
        },
        // al dar clic en un boton salen piezas de la epoca
        clic({ x, y }) {
            estallido(frente, x, y, 16, 70);
            for (let i = 0; i < 8; i++) {
                const a = azar(-2.8, -0.35), r = azar(50, 120);
                suelta({ ctx: frente, img: azar(dibujos), x, y, lado: azar(14, 26), angulo: azar(0, 6) },
                    { x: x + Math.cos(a) * r, y: y + Math.sin(a) * r, angulo: '+=4', opaco: 0, duration: azar(0.8, 1.3), ease: 'power2.out' });
            }
        }
    };

    // ---- cada cuadro ----
    let pasado = 0, frenteLimpio = true;
    gsap.ticker.add(t => {
        const dt = Math.min(t - pasado, 0.05);
        pasado = t;

        const hayFrente = [...sueltas].some(s => s.ctx === frente);
        if (hayFrente || !frenteLimpio) frente.clearRect(0, 0, ancho, alto);
        frenteLimpio = !hayFrente;

        if (!modal) {
            fondo.clearRect(0, 0, ancho, alto);
            moverPiezas(dt, t);
            pintarHeroe(t);
        }
        pintarSueltas();
    });
}
