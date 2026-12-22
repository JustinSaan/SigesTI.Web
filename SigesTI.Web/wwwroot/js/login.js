"use strict";

document.addEventListener("DOMContentLoaded", function () {
    const password = document.getElementById("password");
    const formLogin = document.getElementById("formLogin");
    const formCambiarPassword = document.getElementById("formCambiarPassword");
    const passwordNueva = document.getElementById("passwordNueva");
    const confirmarPassword = document.getElementById("confirmarPassword");
    const errorCoincidencia = document.getElementById("errorCoincidencia");

    const btnMostrarPassword = document.getElementById("btnMostrarPassword");
    btnMostrarPassword.addEventListener("click", () => cambiarVisibilidadPassword(password, btnMostrarPassword));

    document.querySelectorAll(".btn-mostrar-modal").forEach(boton => {
        boton.addEventListener("click", () =>
            cambiarVisibilidadPassword(document.getElementById(boton.dataset.input), boton));
    });

    // aviso de Bloq Mayus mientras se escribe la contraseña
    const avisoMayusculas = document.getElementById("avisoMayusculas");
    const revisarMayusculas = evento =>
        avisoMayusculas.classList.toggle("activo", Boolean(evento.getModifierState?.("CapsLock")));

    password.addEventListener("keydown", revisarMayusculas);
    password.addEventListener("keyup", revisarMayusculas);
    password.addEventListener("blur", () => avisoMayusculas.classList.remove("activo"));

    // solo se guarda el nombre de usuario en este navegador, nunca la contraseña
    const usuario = document.getElementById("Login_Usuario");
    const recordarUsuario = document.getElementById("recordarUsuario");
    const usuarioGuardado = leerUsuarioRecordado();

    if (usuarioGuardado) {
        recordarUsuario.checked = true;
        // si el servidor regreso la pagina con un usuario escrito, se respeta
        if (!usuario.value) usuario.value = usuarioGuardado;
        password.focus();
    }

    formLogin.addEventListener("submit", function () {
        if (formLogin.checkValidity()) {
            const boton = document.getElementById("btnIniciarSesion");
            boton.disabled = true;
            boton.innerHTML = "<span>Iniciando sesión...</span>";
        }

        guardarUsuarioRecordado(recordarUsuario.checked ? usuario.value.trim() : "");
    });

    formCambiarPassword.addEventListener("submit", function (evento) {
        const rechazar = (mensaje, campo) => {
            evento.preventDefault();
            errorCoincidencia.textContent = mensaje;
            campo.focus();
        };

        errorCoincidencia.textContent = "";

        if (passwordNueva.value.length < 6) {
            rechazar("La contraseña debe tener al menos 6 caracteres.", passwordNueva);
        } else if (passwordNueva.value !== confirmarPassword.value) {
            rechazar("Las contraseñas no coinciden.", confirmarPassword);
        } else {
            const boton = document.getElementById("btnCambiarPassword");
            boton.disabled = true;
            boton.textContent = "Cambiando contraseña...";
        }
    });

    [passwordNueva, confirmarPassword].forEach(campo =>
        campo.addEventListener("input", () => errorCoincidencia.textContent = ""));

    // avisos que manda el servidor en campos ocultos
    const activo = id => document.getElementById(id).value === "true";

    if (activo("passwordCambiada")) {
        mostrarExito(
            "Contraseña cambiada con éxito. La página se recargará y deberás iniciar sesión nuevamente con tu contraseña nueva.",
            "Contraseña cambiada"
        ).then(() => window.location.replace("/InicioSesion/Login"));
    }

    if (activo("sesionEnOtroEquipo")) {
        mostrarAdvertencia(
            "Tu cuenta ya tiene una sesión abierta en otro equipo o navegador.<br>" +
            "Ciérrala ahí para poder entrar aquí. Si no puedes cerrarla, " +
            "se cerrará sola después de un tiempo sin actividad.",
            "Sesión activa en otro equipo"
        );
    }

    if (activo("sesionCaducada")) {
        mostrarAdvertencia(
            "Tu sesión ha caducado por inactividad.<br>Vuelve a iniciar sesión.",
            "Sesión caducada"
        ).then(() => {
            // se quita ?caducada de la direccion para que no se repita al recargar
            history.replaceState(null, "", "/InicioSesion/Login");
        });
    }

    // Acerca del sistema: se cierra con la X, con Esc o dando clic fuera de la ventana
    const modalAcercaDe = document.getElementById("modalAcercaDe");

    function mostrarAcercaDe(mostrar) {
        modalAcercaDe.classList.toggle("mostrar", mostrar);
        modalAcercaDe.setAttribute("aria-hidden", !mostrar);
    }

    document.getElementById("btnAcercaDe").addEventListener("click", () => mostrarAcercaDe(true));
    document.getElementById("btnCerrarAcercaDe").addEventListener("click", () => mostrarAcercaDe(false));
    modalAcercaDe.addEventListener("click", evento => {
        if (evento.target === modalAcercaDe) mostrarAcercaDe(false);
    });
    document.addEventListener("keydown", evento => {
        if (evento.key === "Escape") mostrarAcercaDe(false);
    });
});

function cambiarVisibilidadPassword(input, boton) {
    const estaOculta = input.type === "password";

    input.type = estaOculta ? "text" : "password";
    boton.innerHTML = `<i class="bi bi-eye${estaOculta ? "-slash" : ""}"></i>`;
    boton.setAttribute("aria-label", estaOculta ? "Ocultar contraseña" : "Mostrar contraseña");
    input.focus();
}

function leerUsuarioRecordado() {
    try {
        return localStorage.getItem("usuarioRecordado") || "";
    } catch {
        return "";
    }
}

function guardarUsuarioRecordado(nombre) {
    try {
        if (nombre) localStorage.setItem("usuarioRecordado", nombre);
        else localStorage.removeItem("usuarioRecordado");
    } catch { }
}
