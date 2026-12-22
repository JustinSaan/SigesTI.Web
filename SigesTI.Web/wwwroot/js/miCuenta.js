"use strict";

// menu del usuario: cambiar contraseña y cerrar sesion

document.addEventListener("DOMContentLoaded", function () {
    const form = document.getElementById("formCambiarPassword");
    const modal = document.getElementById("modalCambiarPassword");
    const formCerrarSesion = document.getElementById("formCerrarSesion");

    modal?.addEventListener("hidden.bs.modal", () => form.reset());

    form?.addEventListener("submit", async function (evento) {
        evento.preventDefault();

        const boton = document.getElementById("btnGuardarPassword");
        boton.disabled = true;

        try {
            const respuesta = await fetch(form.action, { method: "POST", body: new FormData(form) });
            const datos = await respuesta.json();

            if (!datos.success) {
                mostrarError(datos.message);
                return;
            }

            bootstrap.Modal.getInstance(modal).hide();
            mostrarExito(datos.message, "Contraseña actualizada");
        } catch {
            mostrarError("No fue posible cambiar la contraseña. Intenta de nuevo.");
        } finally {
            boton.disabled = false;
        }
    });

    formCerrarSesion?.addEventListener("submit", function (evento) {
        evento.preventDefault();

        Swal.fire({
            title: "Cerrando sesión",
            html: "Espera un momento...",
            background: "#0f172a",
            color: "#f8fafc",
            allowOutsideClick: false,
            allowEscapeKey: false,
            showConfirmButton: false,
            customClass: { popup: "swal-dark-blue" },
            didOpen: () => Swal.showLoading()
        });

        // se espera un poco para que se alcance a ver el aviso
        setTimeout(() => formCerrarSesion.submit(), 900);
    });
});
