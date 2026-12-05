// catalogo de categorias de tickets (Control de acceso, solo Admin)
// usa las clases sis-* del modal de Sistemas para verse igual

document.addEventListener("DOMContentLoaded", function () {
    const modal = document.getElementById("modalCategorias");
    if (!modal) return;

    const lista = document.getElementById("listaCategorias");

    modal.addEventListener("show.bs.modal", function () {
        lista.innerHTML = "";
        (window.catalogoCategorias || []).forEach(c => lista.appendChild(crearFilaCategoria(c)));
    });

    document.getElementById("btnAgregarCategoria").addEventListener("click", function () {
        const fila = crearFilaCategoria({ id: 0, nombre: "", activo: true });
        lista.appendChild(fila);
        fila.scrollIntoView({ behavior: "smooth", block: "nearest" });
        fila.querySelector(".sis-nombre").focus();
    });

    document.getElementById("btnGuardarCategorias").addEventListener("click", guardarCategorias);
});

// igual que CategoriaTicket.Normalizar del servidor
function normalizarCategoria(texto) {
    return (texto || "").trim().replace(/\s+/g, " ");
}

function crearFilaCategoria(categoria) {
    const fila = document.createElement("div");
    fila.className = "sis-fila cat-fila";
    fila.dataset.id = categoria.id;
    fila.innerHTML = `
        <div class="sis-datos">
            <input type="text" class="form-control sis-nombre" maxlength="100" placeholder="Nombre de la categoría" />
            <small class="cat-aviso d-none"></small>
        </div>
        <div class="sis-acciones">
            <button type="button" class="sis-deshabilitar"><i class="bi"></i></button>
        </div>`;

    const nombre = fila.querySelector(".sis-nombre");
    nombre.value = categoria.nombre;
    nombre.addEventListener("input", marcarCategoriasRepetidas);

    marcarActivoCategoria(fila, categoria.activo !== false);
    fila.querySelector(".sis-deshabilitar").addEventListener("click", () =>
        marcarActivoCategoria(fila, fila.classList.contains("inactivo")));

    return fila;
}

function marcarActivoCategoria(fila, activo) {
    fila.classList.toggle("inactivo", !activo);

    const boton = fila.querySelector(".sis-deshabilitar");
    boton.title = activo ? "Deshabilitar categoría" : "Habilitar categoría";
    boton.querySelector("i").className = activo ? "bi bi-eye-slash" : "bi bi-eye";
}

// avisa en cada fila que repite otra, sin importar mayusculas ni espacios
function marcarCategoriasRepetidas() {
    const filas = [...document.querySelectorAll("#listaCategorias .cat-fila")];
    const vistos = {};
    let hayRepetidas = false;

    filas.forEach(fila => {
        const nombre = normalizarCategoria(fila.querySelector(".sis-nombre").value);
        const clave = nombre.toLowerCase();
        const aviso = fila.querySelector(".cat-aviso");
        const original = clave && vistos[clave];

        aviso.textContent = original ? `Ya existe la categoría "${original}".` : "";
        aviso.classList.toggle("d-none", !original);
        fila.classList.toggle("cat-repetida", !!original);

        if (original) hayRepetidas = true;
        else if (clave) vistos[clave] = nombre;
    });

    return hayRepetidas;
}

async function guardarCategorias() {
    const lista = [...document.querySelectorAll("#listaCategorias .cat-fila")].map(fila => ({
        idCategoria: Number(fila.dataset.id),
        nombre: normalizarCategoria(fila.querySelector(".sis-nombre").value),
        activo: !fila.classList.contains("inactivo")
    }));

    if (lista.some(c => c.nombre === "")) {
        mostrarAdvertencia("Escribe el nombre de todas las categorías.", "Falta el nombre");
        return;
    }

    if (marcarCategoriasRepetidas()) {
        mostrarAdvertencia("Hay categorías repetidas, revisa las que están marcadas.", "Categoría repetida");
        return;
    }

    const boton = document.getElementById("btnGuardarCategorias");
    boton.disabled = true;

    try {
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
        const respuesta = await fetch("?handler=GuardarCategorias", {
            method: "POST",
            headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
            body: JSON.stringify(lista)
        });
        if (!respuesta.ok) throw new Error(respuesta.status);
        const resultado = await respuesta.json();

        if (!resultado.exito) {
            mostrarAdvertencia(escaparHtml(resultado.mensaje), "No se guardó");
            return;
        }

        await mostrarExito("Las categorías se guardaron correctamente.", "Categorías guardadas");
        window.location.reload();
    } catch {
        mostrarError("No fue posible guardar las categorías.");
    } finally {
        boton.disabled = false;
    }
}
