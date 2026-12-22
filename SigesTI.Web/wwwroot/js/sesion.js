"use strict";

// un 401 en una peticion de javascript quiere decir que la sesion ya se cerro:
// se avisa y al aceptar se manda al Login

let avisoSesionMostrado = false;

function avisarSesionCaducada() {
    if (avisoSesionMostrado) return;
    avisoSesionMostrado = true;

    mostrarAlerta(
        "warning",
        "Sesión caducada",
        "Tu sesión ha caducado por inactividad.<br>Vuelve a iniciar sesión."
    ).then(() => window.location.href = "/InicioSesion/Login");
}

$(document).ajaxError((evento, xhr) => {
    if (xhr.status === 401) avisarSesionCaducada();
});

// fetch se marca como AJAX para que el servidor responda 401 en lugar de redirigir (jQuery ya lo hace solo)
const fetchOriginal = window.fetch;

window.fetch = async function (url, opciones = {}) {
    const headers = new Headers(opciones.headers);
    headers.set("X-Requested-With", "XMLHttpRequest");

    const respuesta = await fetchOriginal(url, { ...opciones, headers });
    if (respuesta.status === 401) avisarSesionCaducada();
    return respuesta;
};
