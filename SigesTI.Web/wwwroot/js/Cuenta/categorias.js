// catalogo de categorias de tickets (Control de acceso, solo Admin)
// usa las clases sis-* del modal de Sistemas para verse igual

document.addEventListener("DOMContentLoaded", function () {
    const modal = document.getElementById("modalCategorias");
    if (!modal) return;

    const lista = document.getElementById("listaCategorias");
    const filtro = document.getElementById("filtroCategorias");

    modal.addEventListener("show.bs.modal", function () {
        lista.innerHTML = "";
        (window.catalogoCategorias || []).forEach(c => lista.appendChild(crearFilaCategoria(c)));
        filtrarCategorias("");
    });

    filtro.addEventListener("change", () => filtrarCategorias(filtro.value));

    document.getElementById("btnAgregarCategoria").addEventListener("click", function () {
        const fila = crearFilaCategoria({ id: 0, idSistema: filtro.value, nombre: "", activo: true });
        lista.appendChild(fila);
        fila.scrollIntoView({ behavior: "smooth", block: "nearest" });
        fila.querySelector(".sis-nombre").focus();
    });

    document.getElementById("btnGuardarCategorias").addEventListener("click", guardarCategorias);
});

// muestra las del sistema elegido, "" muestra todas
function filtrarCategorias(idSistema) {
    document.getElementById("filtroCategorias").value = idSistema;
    document.querySelectorAll("#listaCategorias .cat-fila").forEach(fila =>
        fila.classList.toggle("d-none", idSistema !== "" && fila.querySelector(".cat-sistema").value !== idSistema));
}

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
            <select class="form-select cat-sistema" aria-label="Sistema de la categoría">
                <option value="">Elige el sistema</option>
            </select>
            <small class="cat-aviso d-none"></small>
        </div>
        <div class="sis-acciones">
            <button type="button" class="sis-deshabilitar"><i class="bi"></i></button>
        </div>
        <div class="cat-subs">
            <button type="button" class="cat-ver-subs"><i class="bi bi-chevron-right"></i> Subcategorías (<span></span>)</button>
            <div class="cat-subs-lista d-none">
                <button type="button" class="sis-agregar"><i class="bi bi-plus-circle"></i> Agregar subcategoría</button>
            </div>
        </div>`;

    const nombre = fila.querySelector(".sis-nombre");
    nombre.value = categoria.nombre;
    nombre.addEventListener("input", marcarCategoriasRepetidas);

    const sistema = fila.querySelector(".cat-sistema");
    (window.catalogoSistemas || []).forEach(s => sistema.add(new Option(s.nombre, s.id)));
    sistema.value = categoria.idSistema || "";
    sistema.addEventListener("change", marcarCategoriasRepetidas);

    marcarActivoCategoria(fila, categoria.activo !== false);
    fila.querySelector(".sis-deshabilitar").addEventListener("click", () =>
        marcarActivoCategoria(fila, fila.classList.contains("inactivo")));

    (categoria.subcategorias || []).forEach(s => agregarSubcategoria(fila, s));
    contarSubcategorias(fila);

    fila.querySelector(".cat-ver-subs").addEventListener("click", () =>
        abrirSubcategorias(fila, fila.querySelector(".cat-subs-lista").classList.contains("d-none")));
    fila.querySelector(".cat-subs .sis-agregar").addEventListener("click", () => {
        agregarSubcategoria(fila, { id: 0, nombre: "", activo: true }).querySelector(".sub-nombre").focus();
        contarSubcategorias(fila);
    });

    return fila;
}

function agregarSubcategoria(filaCategoria, subcategoria) {
    const fila = document.createElement("div");
    fila.className = "sub-fila";
    fila.dataset.id = subcategoria.id;
    fila.innerHTML = `
        <input type="text" class="form-control sub-nombre" maxlength="100" placeholder="Nombre de la subcategoría" />
        <button type="button" class="sis-deshabilitar"><i class="bi"></i></button>`;

    fila.querySelector(".sub-nombre").value = subcategoria.nombre;
    marcarActivoCategoria(fila, subcategoria.activo, "subcategoría");
    const boton = fila.querySelector(".sis-deshabilitar");
    if (subcategoria.id === 0) {
        boton.title = "Quitar subcategoría";
        boton.querySelector("i").className = "bi bi-x-lg";
    }
    boton.addEventListener("click", () => {
        // una que no se ha guardado solo se quita
        if (subcategoria.id === 0) {
            fila.remove();
            contarSubcategorias(filaCategoria);
            return;
        }
        marcarActivoCategoria(fila, fila.classList.contains("inactivo"), "subcategoría");
    });

    filaCategoria.querySelector(".cat-subs .sis-agregar").before(fila);
    return fila;
}

function contarSubcategorias(fila) {
    fila.querySelector(".cat-ver-subs span").textContent = fila.querySelectorAll(".sub-fila").length;
}

function abrirSubcategorias(fila, abrir) {
    fila.querySelector(".cat-subs-lista").classList.toggle("d-none", !abrir);
    fila.querySelector(".cat-ver-subs i").className = abrir ? "bi bi-chevron-down" : "bi bi-chevron-right";
}

// devuelve el problema de las subcategorias de la fila, o "" si estan bien
function revisarSubcategorias(fila) {
    const nombres = [...fila.querySelectorAll(".sub-nombre")].map(i => normalizarCategoria(i.value).toLowerCase());
    const categoria = escaparHtml(normalizarCategoria(fila.querySelector(".sis-nombre").value));

    if (nombres.includes("")) return `Escribe el nombre de todas las subcategorías de "${categoria}".`;
    if (new Set(nombres).size < nombres.length) return `Hay subcategorías repetidas en "${categoria}".`;
    return "";
}

function marcarActivoCategoria(fila, activo, tipo = "categoría") {
    fila.classList.toggle("inactivo", !activo);

    const boton = fila.querySelector(".sis-deshabilitar");
    boton.title = (activo ? "Deshabilitar " : "Habilitar ") + tipo;
    boton.querySelector("i").className = activo ? "bi bi-eye-slash" : "bi bi-eye";
}

// avisa en cada fila que repite otra del mismo sistema, sin importar mayusculas ni espacios
function marcarCategoriasRepetidas() {
    const filas = [...document.querySelectorAll("#listaCategorias .cat-fila")];
    const vistos = {};
    let hayRepetidas = false;

    filas.forEach(fila => {
        const nombre = normalizarCategoria(fila.querySelector(".sis-nombre").value);
        const clave = nombre && fila.querySelector(".cat-sistema").value + "|" + nombre.toLowerCase();
        const aviso = fila.querySelector(".cat-aviso");
        const original = clave && vistos[clave];

        aviso.textContent = original ? `Ya existe la categoría "${original}" en ese sistema.` : "";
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
        idSistema: Number(fila.querySelector(".cat-sistema").value),
        nombre: normalizarCategoria(fila.querySelector(".sis-nombre").value),
        activo: !fila.classList.contains("inactivo"),
        subcategorias: [...fila.querySelectorAll(".sub-fila")].map(sub => ({
            idSubcategoria: Number(sub.dataset.id),
            nombre: normalizarCategoria(sub.querySelector(".sub-nombre").value),
            activo: !sub.classList.contains("inactivo")
        }))
    }));

    // se muestran todas por si el error esta en una fila oculta por el filtro
    if (lista.some(c => c.nombre === "")) {
        filtrarCategorias("");
        mostrarAdvertencia("Escribe el nombre de todas las categorías.", "Falta el nombre");
        return;
    }

    if (lista.some(c => !c.idSistema)) {
        filtrarCategorias("");
        mostrarAdvertencia("Elige el sistema de todas las categorías.", "Falta el sistema");
        return;
    }

    if (marcarCategoriasRepetidas()) {
        filtrarCategorias("");
        mostrarAdvertencia("Hay categorías repetidas, revisa las que están marcadas.", "Categoría repetida");
        return;
    }

    const conError = [...document.querySelectorAll("#listaCategorias .cat-fila")].find(revisarSubcategorias);
    if (conError) {
        filtrarCategorias("");
        abrirSubcategorias(conError, true);
        mostrarAdvertencia(revisarSubcategorias(conError), "Revisa las subcategorías");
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
