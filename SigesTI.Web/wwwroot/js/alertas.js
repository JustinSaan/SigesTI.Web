"use strict";

// alertas con el diseño del sistema; el mensaje acepta html

function mostrarAlerta(icono, titulo, mensaje) {
    return Swal.fire({
        icon: icono,
        title: titulo,
        html: mensaje,
        background: "#0f172a",
        color: "#f8fafc",
        confirmButtonText: "Aceptar",
        customClass: {
            popup: "swal-dark-blue",
            confirmButton: "swal-btn-confirm"
        },
        buttonsStyling: false
    });
}

function mostrarExito(mensaje, titulo) {
    return mostrarAlerta("success", titulo || "Operación exitosa", mensaje);
}

function mostrarError(mensaje, titulo) {
    return mostrarAlerta("error", titulo || "Ocurrió un problema", mensaje);
}

function mostrarAdvertencia(mensaje, titulo) {
    return mostrarAlerta("warning", titulo || "Advertencia", mensaje);
}

// ejecuta opciones.alConfirmar si el usuario acepta
function mostrarConfirmacion(opciones) {
    Swal.fire({
        icon: opciones.icono,
        title: opciones.titulo,
        html: opciones.mensaje,
        background: "#0f172a",
        color: "#f8fafc",
        showCancelButton: true,
        confirmButtonText: opciones.textoConfirmar,
        cancelButtonText: "Cancelar",
        customClass: {
            popup: "swal-dark-blue",
            confirmButton: "swal-btn-confirm",
            cancelButton: "swal-btn-cancel"
        },
        buttonsStyling: false
    }).then(resultado => {
        if (resultado.isConfirmed) opciones.alConfirmar();
    });
}

// para que un nombre como "<img onerror=...>" no se ejecute; las comillas tambien, porque se usa dentro de atributos
function escaparHtml(texto) {
    return String(texto ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#39;");
}

// mensajes de TempData que la pagina deja en campos ocultos
function mostrarMensajesServidor() {
    const leer = id => escaparHtml(document.getElementById(id)?.value);

    const exito = leer("mensajeExito");
    const error = leer("mensajeError");
    const password = leer("passwordGenerado");

    if (exito) {
        mostrarExito(password
            ? `${exito}<br><br><div class='swal-password-box'><span>Contraseña temporal:</span><strong>${password}</strong></div>`
            : exito);
    }

    if (error) mostrarError(error);
}

document.addEventListener("DOMContentLoaded", mostrarMensajesServidor);
