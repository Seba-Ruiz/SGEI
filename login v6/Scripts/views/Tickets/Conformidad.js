/*
 * Tickets/Conformidad: recuadro para firmar con el dedo (tablet, celular) o el mouse. Al enviar, la firma viaja como
 * imagen PNG (data URL) en el campo oculto "firma". No deja enviar sin firma.
 */
(function ($) {
    "use strict";

    $(function () {
        var $recuadro = $("[data-firma]");
        if (!$recuadro.length) { return; }
        var $hoja = $recuadro.find(".sgei-conf-pad-hoja");
        var canvas = $recuadro.find("canvas")[0];
        var ctx = canvas.getContext("2d");
        var $form = $("#formulario-firma");
        var $error = $form.find("[data-firma-error]");
        var dibujando = false;
        var hayFirma = false;
        var ultimo = null;

        // El canvas toma el ancho del recuadro y la densidad de la pantalla (para que la firma no se vea pixelada).
        var ajustar = function () {
            var r = $hoja[0].getBoundingClientRect();
            var escala = window.devicePixelRatio || 1;
            canvas.width = Math.round(r.width * escala);
            canvas.height = Math.round(r.height * escala);
            canvas.style.width = r.width + "px";
            canvas.style.height = r.height + "px";
            ctx.setTransform(escala, 0, 0, escala, 0, 0);
            ctx.lineWidth = 2.4;
            ctx.lineCap = "round";
            ctx.lineJoin = "round";
            ctx.strokeStyle = "#0b2545";
            hayFirma = false;
            $recuadro.removeClass("firmado");
        };

        var punto = function (e) {
            var r = canvas.getBoundingClientRect();
            return { x: e.clientX - r.left, y: e.clientY - r.top };
        };

        canvas.addEventListener("pointerdown", function (e) {
            e.preventDefault();
            canvas.setPointerCapture(e.pointerId);
            dibujando = true;
            ultimo = punto(e);
            ctx.beginPath();
            ctx.arc(ultimo.x, ultimo.y, 1.1, 0, Math.PI * 2);
            ctx.fillStyle = ctx.strokeStyle;
            ctx.fill();
        });
        canvas.addEventListener("pointermove", function (e) {
            if (!dibujando) { return; }
            e.preventDefault();
            var p = punto(e);
            ctx.beginPath();
            ctx.moveTo(ultimo.x, ultimo.y);
            ctx.lineTo(p.x, p.y);
            ctx.stroke();
            ultimo = p;
            if (!hayFirma) {
                hayFirma = true;
                $recuadro.addClass("firmado");
                $error.prop("hidden", true);
            }
        });
        var terminar = function () { dibujando = false; };
        canvas.addEventListener("pointerup", terminar);
        canvas.addEventListener("pointercancel", terminar);

        $recuadro.on("click", "[data-firma-borrar]", function () {
            ctx.clearRect(0, 0, canvas.width, canvas.height);
            hayFirma = false;
            $recuadro.removeClass("firmado");
            $error.prop("hidden", true);
        });

        /** PNG con solo la firma: se recorta el espacio vacío alrededor de los trazos (con un margen). */
        var recortada = function () {
            var ancho = canvas.width, alto = canvas.height;
            var pixeles = ctx.getImageData(0, 0, ancho, alto).data;
            var x1 = ancho, y1 = alto, x2 = -1, y2 = -1;
            for (var y = 0; y < alto; y++) {
                for (var x = 0; x < ancho; x++) {
                    if (pixeles[(y * ancho + x) * 4 + 3] > 0) {
                        if (x < x1) { x1 = x; }
                        if (x > x2) { x2 = x; }
                        if (y < y1) { y1 = y; }
                        if (y > y2) { y2 = y; }
                    }
                }
            }
            if (x2 < 0) { return canvas.toDataURL("image/png"); }
            var margen = Math.round(12 * (window.devicePixelRatio || 1));
            x1 = Math.max(0, x1 - margen); y1 = Math.max(0, y1 - margen);
            x2 = Math.min(ancho - 1, x2 + margen); y2 = Math.min(alto - 1, y2 + margen);
            var recorte = document.createElement("canvas");
            recorte.width = x2 - x1 + 1;
            recorte.height = y2 - y1 + 1;
            recorte.getContext("2d").drawImage(canvas, x1, y1, recorte.width, recorte.height, 0, 0, recorte.width, recorte.height);
            return recorte.toDataURL("image/png");
        };

        $form.on("submit", function (e) {
            if (!hayFirma) {
                e.preventDefault();
                e.stopImmediatePropagation();
                $error.text(SGEI.mensaje("Js_FirmaVacia")).prop("hidden", false);
                SGEI.ocultarSpinner();
                return;
            }
            $("#firma-imagen").val(recortada());
        });

        ajustar();
        // Si cambia el ancho (girar la tablet) se vuelve a armar el recuadro y la firma se borra para no deformarla.
        // Solo el ancho: en el celular el alto cambia al mostrar u ocultar la barra del navegador.
        var ancho = $hoja.width();
        var espera;
        $(window).on("resize", function () {
            window.clearTimeout(espera);
            espera = window.setTimeout(function () {
                if (dibujando || $hoja.width() === ancho) { return; }
                ancho = $hoja.width();
                ajustar();
            }, 200);
        });
    });
})(jQuery);
