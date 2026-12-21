// editor de los puntos relevantes: negritas, cursiva, subrayado y listas.
// el contenido se guarda como el Delta de Quill (JSON); el PDF lo lee Pages/Shared/TextoConFormatoPdf.cs

const puntosRelevantes = (() => {
    const FORMATOS = ["bold", "italic", "underline", "list", "indent"];
    let editor = null;

    // al pegar tambien cuentan las negritas, cursivas y subrayados que vienen como estilos
    function formatoDesdeEstilos(nodo, delta) {
        const estilo = nodo.style || {};
        const formatos = {};

        const grosor = estilo.fontWeight;
        if (grosor) formatos.bold = grosor.startsWith("bold") || parseInt(grosor, 10) >= 600;
        else if (/^(H[1-6]|TH)$/.test(nodo.tagName)) formatos.bold = true;

        if (estilo.fontStyle) formatos.italic = estilo.fontStyle !== "normal";
        if (/underline/.test(estilo.textDecorationLine || estilo.textDecoration || "")) formatos.underline = true;

        return aplicar(delta, formatos);
    }

    // lo que ya trae un elemento de adentro gana sobre el de afuera
    function aplicar(delta, formatos) {
        const Delta = Quill.import("delta");
        return delta.reduce((nuevo, op) => nuevo.push({ insert: op.insert, attributes: { ...formatos, ...op.attributes } }), new Delta());
    }

    // las celdas de una tabla pegada quedan separadas y cada fila en su renglon
    function separarCelda(nodo, delta) {
        const Delta = Quill.import("delta");
        const texto = delta.reduce((nuevo, op, i) => {
            const contenido = typeof op.insert === "string" ? op.insert.replace(/\s+/g, " ") : "";
            return nuevo.insert(i === delta.ops.length - 1 ? contenido.trimEnd() : contenido, op.attributes);
        }, new Delta());
        return texto.insert(nodo.nextElementSibling ? "  " : "\n");
    }

    function iniciar(clave) {
        const contenedor = document.getElementById("editorPuntosRelevantes");
        if (!contenedor || typeof Quill === "undefined") return;

        editor = new Quill(contenedor, {
            theme: "snow",
            formats: FORMATOS,
            placeholder: contenedor.dataset.placeholder,
            modules: {
                toolbar: "#barraPuntosRelevantes",
                clipboard: {
                    matchers: [
                        [Node.ELEMENT_NODE, formatoDesdeEstilos],
                        ["td, th", separarCelda]
                    ]
                },
                // fuera de una lista, Tab pasa al siguiente campo como en cualquier cuadro de texto
                keyboard: { bindings: { tab: { key: "Tab", handler: () => true } } }
            }
        });
        editor.root.setAttribute("aria-label", "Puntos relevantes del día");

        cargar(clave);
        editor.on("text-change", () => localStorage.setItem(claveFormato(clave), json()));
    }

    const claveFormato = clave => `${clave}_formato`;

    function cargar(clave) {
        const guardado = localStorage.getItem(claveFormato(clave));
        if (guardado !== null) {
            try {
                editor.setContents(guardado ? JSON.parse(guardado) : [], "silent");
                return;
            } catch {
                // si no se puede leer se usa el texto simple
            }
        }

        // lo que se escribio antes de tener formato
        editor.setText(localStorage.getItem(clave) || "", "silent");
    }

    const vacio = () => !editor || editor.getText().trim() === "";

    const json = () => vacio() ? "" : JSON.stringify(editor.getContents());

    // la vista previa usa el mismo HTML y estilos que el editor
    function pintarEn(elemento) {
        if (vacio()) {
            elemento.classList.remove("ql-editor");
            elemento.textContent = "Sin observaciones registradas.";
            return;
        }

        elemento.classList.add("ql-editor");
        elemento.innerHTML = editor.root.innerHTML;
    }

    // pedazos de texto con su formato, con viñetas y numeros ya escritos, para el Excel
    function tramos() {
        if (vacio()) return [];

        const contadores = Array(10).fill(0);
        const resultado = [];

        editor.getLines().forEach((linea, i) => {
            const { list: lista, indent: nivel = 0 } = linea.formats();
            if (i > 0) resultado.push({ texto: "\n" });

            contadores.fill(0, lista ? nivel + 1 : 0);
            if (lista) {
                const marca = lista === "ordered" ? numero(++contadores[nivel], nivel) + "." : "•";
                resultado.push({ texto: "    ".repeat(nivel) + marca + " " });
            }

            // sin el salto de linea que cierra el renglon
            editor.getContents(editor.getIndex(linea), linea.length() - 1).ops.forEach(op => {
                const { bold, italic, underline } = op.attributes || {};
                resultado.push({ texto: op.insert, negritas: bold, cursiva: italic, subrayado: underline });
            });
        });

        while (resultado.length && resultado.at(-1).texto.trim() === "") resultado.pop();
        return resultado;
    }

    // 1, 2, 3 en el primer nivel; a, b, c en el segundo; i, ii, iii en el tercero
    function numero(n, nivel) {
        if (nivel % 3 === 0) return String(n);

        let resultado = "";
        if (nivel % 3 === 1) {
            for (; n > 0; n = Math.floor((n - 1) / 26)) resultado = String.fromCharCode(97 + (n - 1) % 26) + resultado;
            return resultado;
        }

        const romanos = [[100, "c"], [90, "xc"], [50, "l"], [40, "xl"], [10, "x"], [9, "ix"], [5, "v"], [4, "iv"], [1, "i"]];
        for (const [valor, letra] of romanos) {
            while (n >= valor) { resultado += letra; n -= valor; }
        }
        return resultado;
    }

    return { iniciar, json, tramos, pintarEn };
})();
