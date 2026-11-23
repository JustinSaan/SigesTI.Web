// catalogo de graficas personalizadas de Indicadores (GraficasPersonalizadas.cs)

const datosGraficas = JSON.parse(document.getElementById("datosGraficas").textContent);
const CAMPO_MES = "Mes";
const NOMBRES_TIPO = { Barras: "Barras", Dona: "Dona", Ranking: "Ranking", Columnas: "Columnas" };

document.addEventListener("DOMContentLoaded", () => {
    llenarFuentes();
    pintarLista();

    document.getElementById("gpFuente").addEventListener("change", () => llenarCampos());
    document.getElementById("btnNuevaGrafica").addEventListener("click", () => abrirFormulario(null));
    document.getElementById("btnCancelarGrafica").addEventListener("click", cerrarFormulario);
    document.getElementById("formGrafica").addEventListener("submit", guardarGrafica);
});

function fuentePorClave(clave) {
    return datosGraficas.fuentes.find(f => f.clave === clave);
}

function nombreCampo(fuente, campo) {
    if (campo === CAMPO_MES) return "Mes";
    return fuentePorClave(fuente)?.campos.find(c => c.clave === campo)?.nombre ?? campo;
}

function llenarFuentes() {
    document.getElementById("gpFuente").innerHTML = datosGraficas.fuentes
        .map(f => `<option value="${f.clave}">${escaparHtml(f.nombre)}</option>`).join("");
    llenarCampos();
}

// los campos cambian segun el modulo elegido
function llenarCampos(agrupar, filtro) {
    const fuente = fuentePorClave(document.getElementById("gpFuente").value);
    const opciones = fuente.campos.map(c => `<option value="${c.clave}">${escaparHtml(c.nombre)}</option>`).join("");

    document.getElementById("gpAgrupar").innerHTML = opciones + `<option value="${CAMPO_MES}">Mes</option>`;
    document.getElementById("gpFiltroCampo").innerHTML = `<option value="">Sin filtro</option>` + opciones;

    if (agrupar) document.getElementById("gpAgrupar").value = agrupar;
    document.getElementById("gpFiltroCampo").value = filtro || "";
}

function pintarLista() {
    const lista = document.getElementById("listaGraficas");

    if (!datosGraficas.graficas.length) {
        lista.innerHTML = `<div class="gp-vacio"><i class="bi bi-graph-up"></i> Aún no hay gráficas personalizadas.</div>`;
        return;
    }

    lista.innerHTML = "";
    datosGraficas.graficas.forEach((g, i) => {
        const fuente = fuentePorClave(g.fuente);
        const filtro = g.filtroCampo
            ? ` · <i class="bi bi-funnel"></i> ${escaparHtml(nombreCampo(g.fuente, g.filtroCampo))} ${escaparHtml(textoOperador(g.filtroOperador))} "${escaparHtml(g.filtroValor)}"`
            : "";

        const fila = document.createElement("div");
        fila.className = "gp-fila" + (g.activa ? "" : " gp-inactiva");
        fila.innerHTML = `
            <div class="gp-orden">
                <button type="button" title="Subir" ${i === 0 ? "disabled" : ""} data-mover="-1"><i class="bi bi-chevron-up"></i></button>
                <button type="button" title="Bajar" ${i === datosGraficas.graficas.length - 1 ? "disabled" : ""} data-mover="1"><i class="bi bi-chevron-down"></i></button>
            </div>
            <div class="gp-datos">
                <strong>${escaparHtml(g.titulo)}</strong>
                <small>${escaparHtml(fuente?.nombre ?? g.fuente)} · por ${escaparHtml(nombreCampo(g.fuente, g.agruparPor))} · ${NOMBRES_TIPO[g.tipoGrafica] ?? g.tipoGrafica}${filtro}</small>
            </div>
            <div class="form-check form-switch m-0" title="${g.activa ? "Activa: aparece en el reporte" : "Inactiva: no aparece"}">
                <input class="form-check-input" type="checkbox" role="switch" ${g.activa ? "checked" : ""} aria-label="Activa" />
            </div>
            <button type="button" class="gp-accion" title="Editar" data-accion="editar"><i class="bi bi-pencil-square"></i></button>
            <button type="button" class="gp-accion gp-eliminar" title="Eliminar" data-accion="eliminar"><i class="bi bi-trash3"></i></button>`;

        fila.querySelector("input").addEventListener("change", e => enviar("ActivarGrafica", { idGrafica: g.idGrafica, activa: e.target.checked }));
        fila.querySelectorAll("[data-mover]").forEach(b => b.addEventListener("click", () => enviar("MoverGrafica", { idGrafica: g.idGrafica, direccion: b.dataset.mover })));
        fila.querySelector('[data-accion="editar"]').addEventListener("click", () => abrirFormulario(g));
        fila.querySelector('[data-accion="eliminar"]').addEventListener("click", () => confirmarEliminar(g));
        lista.appendChild(fila);
    });
}

function textoOperador(operador) {
    return { igual: "es igual a", contiene: "contiene", distinto: "es distinto de" }[operador] ?? "es igual a";
}

function abrirFormulario(g) {
    document.getElementById("gpFormTitulo").textContent = g ? "Editar gráfica" : "Nueva gráfica";
    document.getElementById("gpId").value = g?.idGrafica ?? 0;
    document.getElementById("gpTitulo").value = g?.titulo ?? "";
    document.getElementById("gpFuente").value = g?.fuente ?? datosGraficas.fuentes[0].clave;
    llenarCampos(g?.agruparPor, g?.filtroCampo);
    document.getElementById("gpTipo").value = g?.tipoGrafica ?? "Barras";
    document.getElementById("gpMaximo").value = g?.maximo ?? 10;
    document.getElementById("gpFiltroOperador").value = g?.filtroOperador ?? "igual";
    document.getElementById("gpFiltroValor").value = g?.filtroValor ?? "";
    document.getElementById("gpActiva").checked = g?.activa ?? true;

    document.getElementById("formGrafica").classList.remove("d-none");
    document.getElementById("btnNuevaGrafica").classList.add("d-none");
    document.getElementById("gpTitulo").focus();
}

function cerrarFormulario() {
    document.getElementById("formGrafica").classList.add("d-none");
    document.getElementById("btnNuevaGrafica").classList.remove("d-none");
}

async function guardarGrafica(e) {
    e.preventDefault();

    const datos = {
        idGrafica: Number(document.getElementById("gpId").value),
        titulo: document.getElementById("gpTitulo").value.trim(),
        fuente: document.getElementById("gpFuente").value,
        agruparPor: document.getElementById("gpAgrupar").value,
        tipoGrafica: document.getElementById("gpTipo").value,
        maximo: Number(document.getElementById("gpMaximo").value) || 10,
        filtroCampo: document.getElementById("gpFiltroCampo").value || null,
        filtroOperador: document.getElementById("gpFiltroOperador").value,
        filtroValor: document.getElementById("gpFiltroValor").value.trim() || null,
        activa: document.getElementById("gpActiva").checked
    };

    if (!datos.titulo) {
        mostrarAdvertencia("Escribe el título de la gráfica.", "Falta el título");
        return;
    }

    const boton = document.getElementById("btnGuardarGrafica");
    boton.disabled = true;
    await enviar("GuardarGrafica", datos, true);
    boton.disabled = false;
}

function confirmarEliminar(g) {
    mostrarConfirmacion({
        icono: "warning",
        titulo: "¿Eliminar gráfica?",
        mensaje: `Se eliminará <b>${escaparHtml(g.titulo)}</b>. Si solo quieres que no salga en el reporte, mejor apágala.`,
        textoConfirmar: "Eliminar",
        alConfirmar: () => enviar("EliminarGrafica", { idGrafica: g.idGrafica })
    });
}

// json va en el cuerpo (guardar); lo demas como formulario. Al terminar se recarga para ver las graficas
async function enviar(handler, datos, json = false) {
    try {
        const token = document.querySelector('#modalGraficas input[name="__RequestVerificationToken"]').value;
        const respuesta = await fetch("?handler=" + handler, {
            method: "POST",
            headers: { "Content-Type": json ? "application/json" : "application/x-www-form-urlencoded", "RequestVerificationToken": token },
            body: json ? JSON.stringify(datos) : new URLSearchParams(datos)
        });

        if (!respuesta.ok) throw new Error(respuesta.status);
        const resultado = await respuesta.json();

        if (!resultado.exito) {
            mostrarAdvertencia(escaparHtml(resultado.mensaje || "No tienes permiso para realizar esta acción."), "No se guardó");
            return;
        }

        sessionStorage.setItem("abrirGraficas", "1");
        window.location.reload();
    } catch {
        mostrarError("No fue posible guardar la gráfica.");
    }
}

// despues de guardar se vuelve a abrir el catalogo
window.addEventListener("load", () => {
    try {
        if (sessionStorage.getItem("abrirGraficas") !== "1") return;
        sessionStorage.removeItem("abrirGraficas");
        bootstrap.Modal.getOrCreateInstance(document.getElementById("modalGraficas")).show();
    } catch { }
});
