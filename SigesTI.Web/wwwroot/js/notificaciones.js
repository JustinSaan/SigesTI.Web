/* ==========================================================================
   NOTIFICACIONES (campana del layout)
   Los datos salen de Pages/Notificaciones.cshtml.cs.
   ========================================================================== */

/* Icono de cada tipo de notificación (TiposNotificacion en Models/Notificacion.cs) */
var ICONOS_NOTIFICACION = {
    AutorizacionRequerida: { clase: "autorizacion", icono: "bi-shield-exclamation" },
    AutorizacionAtendida: { clase: "atendida", icono: "bi-shield-check" },
    PendientesSoporte: { clase: "pendientes", icono: "bi-tools" },
    RequerimientoAutorizado: { clase: "autorizado", icono: "bi-patch-check-fill" },
    RecordatorioAutorizacion: { clase: "recordatorio", icono: "bi-alarm-fill" },
    RequerimientoResuelto: { clase: "atendida", icono: "bi-check2-circle" },
    FirmaResponsable: { clase: "autorizacion", icono: "bi-pen" }
};

var solicitudEnVistaPrevia = null;

function tokenNotificaciones() {
    return $('input[name="__RequestVerificationToken"]').first().val();
}

/* "hace 5 min", "hace 2 h", "ayer"... */
function tiempoTranscurrido(fechaTexto) {
    var minutos = Math.floor((Date.now() - new Date(fechaTexto).getTime()) / 60000);

    if (minutos < 1) return "Justo ahora";
    if (minutos < 60) return "Hace " + minutos + " min";

    var horas = Math.floor(minutos / 60);
    if (horas < 24) return "Hace " + horas + " h";

    var dias = Math.floor(horas / 24);
    if (dias === 1) return "Ayer";
    if (dias < 7) return "Hace " + dias + " días";

    return new Date(fechaTexto).toLocaleDateString("es-MX");
}

/* segundoPlano: la consulta automática no cuenta como actividad (así la sesión puede caducar) */
function cargarNotificaciones(segundoPlano) {
    $.ajax({
        url: "/Notificaciones?handler=Listar",
        dataType: "json",
        headers: segundoPlano === true ? { "X-Segundo-Plano": "1" } : {}
    }).done(function (data) {
        var $contador = $("#contadorNotificaciones");
        var $lista = $("#listaNotificaciones").empty();

        $contador.text(data.noLeidas > 99 ? "99+" : data.noLeidas).toggleClass("d-none", data.noLeidas === 0);
        $("#btnNotificaciones").toggleClass("con-avisos", data.noLeidas > 0);

        if (data.lista.length === 0) {
            $lista.html('<div class="notif-vacio"><i class="bi bi-bell-slash"></i>No tienes notificaciones.</div>');
            return;
        }

        $.each(data.lista, function (i, aviso) {
            var estilo = ICONOS_NOTIFICACION[aviso.tipo] || { clase: "", icono: "bi-bell" };

            var $item = $("<button type='button' class='notif-item'>")
                .toggleClass("no-leida", !aviso.leida)
                .data("aviso", aviso);

            $("<span class='notif-item-icono'>").addClass(estilo.clase)
                .append($("<i class='bi'>").addClass(estilo.icono))
                .appendTo($item);

            $("<span class='notif-item-texto'>")
                .append($("<span class='notif-item-mensaje'>").text(aviso.mensaje))
                .append($("<span class='notif-item-fecha'>").text(tiempoTranscurrido(aviso.fecha)))
                .appendTo($item);

            $lista.append($item);
        });
    });
}

/*
 * Abre el formato del requerimiento.
 * "Firmar" siempre se ve; se habilita solo si al usuario le toca firmar ya (si no, el title dice por que).
 * "Autorizar" solo lo ve quien autoriza y se habilita cuando ya firmo.
 */
function abrirVistaRequerimiento(idSolicitud) {
    $.getJSON("/Notificaciones?handler=Requerimiento", { id: idSolicitud }, function (data) {
        if (!data.success) {
            mostrarError(escaparHtml(data.message));
            return;
        }

        solicitudEnVistaPrevia = idSolicitud;

        $("#tituloVistaRequerimiento").text("Requerimiento #" + data.folio);
        $("#subtituloVistaRequerimiento").text(data.solicitante + " · " + data.estatus);
        $("#btnFirmarRequerimiento")
            .prop("disabled", data.motivoSinFirma !== null)
            .attr("title", data.motivoSinFirma || "Firmar el requerimiento");

        $("#btnAutorizarRequerimiento")
            .toggleClass("d-none", !data.puedeAutorizar)
            .prop("disabled", !data.firmoAutoriza)
            .attr("title", data.firmoAutoriza ? "Autorizar el requerimiento" : "Firma primero para poder autorizar");
        $("#iframeVistaRequerimiento").attr("src", "/Solicitudes/Formato?id=" + idSolicitud);
        $("#btnPdfRequerimiento").attr("href", "/Solicitudes/Formato?handler=Pdf&id=" + idSolicitud);

        bootstrap.Modal.getOrCreateInstance(document.getElementById("modalVistaRequerimiento")).show();
    });
}

/* --------------------------------------------------------------------------
   FIRMA: recuadro de 600x240; los pointer events sirven igual para mouse, dedo y lapiz.
   Se guardan los puntos de cada trazo y el servidor arma con ellos un svg (Models/FirmaSvg.cs)
   -------------------------------------------------------------------------- */
var lienzoFirma, trazoFirma, firmando = false, trazos = [];

function prepararFirma() {
    lienzoFirma = document.getElementById("lienzoFirma");
    trazoFirma = lienzoFirma.getContext("2d");

    // el canvas se ve a lo ancho del modal, asi que el punto se pasa a su tamaño real
    function punto(e) {
        var area = lienzoFirma.getBoundingClientRect();
        return {
            x: (e.clientX - area.left) * lienzoFirma.width / area.width,
            y: (e.clientY - area.top) * lienzoFirma.height / area.height
        };
    }

    lienzoFirma.addEventListener("pointerdown", function (e) {
        var p = punto(e);
        firmando = true;
        lienzoFirma.setPointerCapture(e.pointerId);
        trazoFirma.beginPath();
        trazoFirma.moveTo(p.x, p.y);
        trazos.push([p]);
    });

    lienzoFirma.addEventListener("pointermove", function (e) {
        if (!firmando) return;

        var p = punto(e);
        trazos[trazos.length - 1].push(p);
        trazoFirma.lineTo(p.x, p.y);
        trazoFirma.stroke();
        $("#btnConfirmarFirma").prop("disabled", false);
    });

    lienzoFirma.addEventListener("pointerup", function () { firmando = false; });
    lienzoFirma.addEventListener("pointercancel", function () { firmando = false; });
}

function limpiarFirma() {
    trazos = [];
    trazoFirma.clearRect(0, 0, lienzoFirma.width, lienzoFirma.height);
    trazoFirma.lineWidth = 3;
    trazoFirma.lineCap = "round";
    trazoFirma.lineJoin = "round";
    trazoFirma.strokeStyle = "#0f172a";
    $("#btnConfirmarFirma").prop("disabled", true);
}

/* "x,y x,y;x,y x,y": cada ";" separa un trazo (tambien lo usa Solicitudes/PruebaFirmas) */
function textoTrazos() {
    return trazos.map(function (trazo) {
        return trazo.map(function (p) { return p.x.toFixed(1) + "," + p.y.toFixed(1); }).join(" ");
    }).join(";");
}

function abrirFirma() {
    limpiarFirma();
    bootstrap.Modal.getOrCreateInstance(document.getElementById("modalFirma")).show();
}

/* el servidor decide qué firma le toca (Autoriza, Responsable del área o Soporte) */
function guardarFirma() {
    var $boton = $("#btnConfirmarFirma").prop("disabled", true);

    $.ajax({
        type: "POST",
        url: "/Notificaciones?handler=Firmar",
        headers: { "RequestVerificationToken": tokenNotificaciones() },
        data: { id: solicitudEnVistaPrevia, trazos: textoTrazos() }
    })
        .done(function (response) {
            if (!response.success) {
                $boton.prop("disabled", false);
                mostrarError(escaparHtml(response.message));
                return;
            }

            bootstrap.Modal.getInstance(document.getElementById("modalFirma")).hide();
            // recarga la vista: se ve la firma y se actualizan los botones (Autorizar se habilita)
            abrirVistaRequerimiento(solicitudEnVistaPrevia);

            mostrarExito("Tu firma quedó en el requerimiento <b>#" + response.folio + "</b>.", "Firma guardada");
        })
        .fail(function () {
            $boton.prop("disabled", false);
            mostrarError("No se pudo guardar la firma.");
        });
}

function autorizarRequerimiento() {
    var folio = $("#tituloVistaRequerimiento").text().replace("Requerimiento ", "");

    mostrarConfirmacion({
        icono: "question",
        titulo: "¿Autorizar requerimiento?",
        mensaje: "Se autorizará el requerimiento <b>" + escaparHtml(folio) + "</b> con tu firma y se avisará al ejecutivo de soporte y al solicitante.",
        textoConfirmar: "Sí, autorizar",
        alConfirmar: function () {
            $.ajax({
                type: "POST",
                url: "/Notificaciones?handler=Autorizar",
                headers: { "RequestVerificationToken": tokenNotificaciones() },
                data: { id: solicitudEnVistaPrevia }
            })
                .done(function (response) {
                    if (!response.success) {
                        mostrarError(escaparHtml(response.message));
                        return;
                    }

                    abrirVistaRequerimiento(solicitudEnVistaPrevia);
                    cargarNotificaciones();

                    mostrarExito(
                        "El requerimiento <b>#" + response.folio + "</b> quedó autorizado. Se notificó al ejecutivo de soporte y al solicitante.",
                        "Requerimiento autorizado"
                    ).then(function () {
                        // En Consultar se recarga para que la tabla muestre el nuevo estatus
                        if (window.location.pathname.toLowerCase().startsWith("/solicitudes/consultar")) {
                            window.location.reload();
                        }
                    });
                })
                .fail(function () {
                    mostrarError("No se pudo autorizar el requerimiento.");
                });
        }
    });
}

$(document).ready(function () {

    if (!$("#btnNotificaciones").length) return;

    cargarNotificaciones();
    setInterval(function () {
        cargarNotificaciones(true);
    }, 60000);

    document.getElementById("btnNotificaciones").addEventListener("show.bs.dropdown", cargarNotificaciones);

    $("#listaNotificaciones").on("click", ".notif-item", function () {
        var aviso = $(this).data("aviso");

        if (!aviso.leida && aviso.tipo !== "AutorizacionRequerida") {
            $.ajax({
                type: "POST",
                url: "/Notificaciones?handler=Leer",
                headers: { "RequestVerificationToken": tokenNotificaciones() },
                data: { id: aviso.id }
            }).always(cargarNotificaciones);
        }

        bootstrap.Dropdown.getOrCreateInstance(document.getElementById("btnNotificaciones")).hide();

        if (aviso.idSolicitud) {
            abrirVistaRequerimiento(aviso.idSolicitud);
        } else if (aviso.tipo === "PendientesSoporte") {
            window.location.href = "/Solicitudes/Consultar";
        }
    });

    $("#btnLeerTodas").on("click", function () {
        $.ajax({
            type: "POST",
            url: "/Notificaciones?handler=LeerTodas",
            headers: { "RequestVerificationToken": tokenNotificaciones() }
        }).always(cargarNotificaciones);
    });

    prepararFirma();
    $("#btnFirmarRequerimiento").on("click", abrirFirma);
    $("#btnAutorizarRequerimiento").on("click", autorizarRequerimiento);
    $("#btnLimpiarFirma").on("click", limpiarFirma);
    $("#btnConfirmarFirma").on("click", guardarFirma);

    $("#btnImprimirRequerimiento").on("click", function () {
        // en celular el navegador imprime la pagina y no el iframe, asi que se abre el pdf para imprimirlo desde ahi
        if (window.innerWidth < 992) {
            window.open("/Solicitudes/Formato?handler=Pdf&ver=true&id=" + solicitudEnVistaPrevia, "_blank");
            return;
        }

        var iframe = document.getElementById("iframeVistaRequerimiento");
        iframe.contentWindow.focus();
        iframe.contentWindow.print();
    });

    $("#modalVistaRequerimiento").on("hidden.bs.modal", function () {
        $("#iframeVistaRequerimiento").removeAttr("src");
        solicitudEnVistaPrevia = null;
    });
});
