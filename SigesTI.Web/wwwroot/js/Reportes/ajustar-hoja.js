// la hoja mide 216 mm (817 px); en pantallas chicas se reduce al ancho disponible
// para que se vea igual que en la computadora (el css la escala con --escala)
function ajustarHoja() {
    const escala = Math.min(1, (document.documentElement.clientWidth - 16) / 817);
    document.documentElement.style.setProperty("--escala", escala);
}

ajustarHoja();
window.addEventListener("resize", ajustarHoja);
