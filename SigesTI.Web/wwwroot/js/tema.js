"use strict";

// el aspecto se guarda en el navegador; un script del <head> lo aplica al cargar, aqui solo se cambia
document.getElementById("btnCambiarTema")?.addEventListener("click", () => {
    const html = document.documentElement;
    const claro = html.getAttribute("data-tema") !== "claro";

    if (claro) html.setAttribute("data-tema", "claro");
    else html.removeAttribute("data-tema");

    try {
        localStorage.setItem("tema", claro ? "claro" : "oscuro");
    } catch { }

    // las graficas escuchan este aviso para cambiar el color de sus textos
    document.dispatchEvent(new CustomEvent("temaCambiado"));
});
