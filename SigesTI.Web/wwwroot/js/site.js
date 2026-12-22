"use strict";

// funciones que usan varias paginas

function obtenerToken() {
    return document.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
}

const dosDigitos = numero => String(numero).padStart(2, "0");

// hoy en yyyy-MM-dd con la hora local, no UTC
function fechaHoyIso() {
    const hoy = new Date();
    return `${hoy.getFullYear()}-${dosDigitos(hoy.getMonth() + 1)}-${dosDigitos(hoy.getDate())}`;
}

// ReporteDiarioDeTickets_27-10-2026
function nombreReporte(nombre) {
    const hoy = new Date();
    return `${nombre}_${dosDigitos(hoy.getDate())}-${dosDigitos(hoy.getMonth() + 1)}-${hoy.getFullYear()}`;
}

// ReporteBitacora_27102026153045
function nombreConFechaHora(nombre) {
    const ahora = new Date();
    return `${nombre}_` +
        dosDigitos(ahora.getDate()) + dosDigitos(ahora.getMonth() + 1) + ahora.getFullYear() +
        dosDigitos(ahora.getHours()) + dosDigitos(ahora.getMinutes()) + dosDigitos(ahora.getSeconds());
}

// el titulo de la pagina es el nombre que propone "Guardar como PDF"
function imprimirConNombre(nombre) {
    const tituloAnterior = document.title;
    document.title = nombreReporte(nombre);
    window.print();
    document.title = tituloAnterior;
}

// imprime solo la hoja de la vista previa: se saca del modal y despues se regresa
function imprimirSeccion(nombre) {
    const seccion = document.getElementById("seccionImpresion");
    const padreOriginal = seccion.parentNode;

    document.body.appendChild(seccion);
    imprimirConNombre(nombre);
    setTimeout(() => padreOriginal.appendChild(seccion), 500);
}

// tarjeta de un comentario del historial (tareas y solicitudes); sin autor ni fecha solo lleva el texto
function crearTarjetaComentario(texto, autor, fecha) {
    const tarjeta = document.createElement("div");
    tarjeta.className = "comentario-item";

    if (fecha) {
        tarjeta.innerHTML = `
            <div class="comentario-cabecera">
                <span class="comentario-autor"><i class="bi bi-person-circle me-1"></i></span>
                <span class="comentario-fecha"></span>
            </div>`;
        tarjeta.querySelector(".comentario-autor").append(autor.trim() || "Sin usuario");
        tarjeta.querySelector(".comentario-fecha").textContent = fecha;
    }

    const cuerpo = document.createElement("div");
    cuerpo.className = "comentario-texto";
    cuerpo.textContent = texto;
    tarjeta.appendChild(cuerpo);
    return tarjeta;
}

// en celular y tableta la hoja de la vista previa conserva su ancho de computadora
// y se reduce completa al ancho del modal (el css la escala con --escala)
function ajustarHojaVistaPrevia() {
    document.querySelectorAll(".modal.show #seccionImpresion").forEach(hoja => {
        if (window.innerWidth >= 992) {
            hoja.style.removeProperty("--escala");
            return;
        }

        const fondo = getComputedStyle(hoja.parentElement);
        const disponible = hoja.parentElement.clientWidth - parseFloat(fondo.paddingLeft) - parseFloat(fondo.paddingRight);
        hoja.style.setProperty("--escala", Math.min(1, disponible / parseFloat(getComputedStyle(hoja).width)));
    });
}

document.addEventListener("shown.bs.modal", ajustarHojaVistaPrevia);
window.addEventListener("resize", ajustarHojaVistaPrevia);

// menu del celular: el boton muestra u oculta las opciones debajo de la barra
const btnMenuMovil = document.getElementById("btnMenuMovil");

function abrirMenuMovil(abrir) {
    document.querySelector(".layout-navbar").classList.toggle("menu-abierto", abrir);
    btnMenuMovil.setAttribute("aria-expanded", abrir);
    btnMenuMovil.querySelector("i").className = abrir ? "bi bi-x-lg" : "bi bi-list";
}

if (btnMenuMovil) {
    btnMenuMovil.addEventListener("click", function () {
        const abrir = this.getAttribute("aria-expanded") !== "true";

        // si estaban abiertas las notificaciones o el menu del usuario, se cierran
        if (abrir) {
            document.querySelectorAll(".layout-derecha [data-bs-toggle='dropdown']").forEach(boton => {
                bootstrap.Dropdown.getInstance(boton)?.hide();
            });
        }

        abrirMenuMovil(abrir);
    });

    // al abrir las notificaciones o el usuario se cierra el menu para que no queden encimados
    document.querySelectorAll(".layout-derecha .dropdown").forEach(dropdown => {
        dropdown.addEventListener("show.bs.dropdown", () => abrirMenuMovil(false));
    });
}
