/*
 * Usuario/Index: modal de contraseña (administrador). El botón con la llave de cada fila la abre para ese usuario:
 * asignar una contraseña a mano (Usuario/AsignarContrasena) o enviarle un mail para restablecerla (Usuario/EnviarReseteo).
 */
(function ($) {
    "use strict";

    $(function () {
        var $modal = $("#modal-contrasena");
        if (!$modal.length || !window.bootstrap) { return; }
        var modal = window.bootstrap.Modal.getOrCreateInstance($modal[0]);
        var $nueva = $("#contrasena-nueva");
        var $confirmar = $("#contrasena-confirmar");
        var $error = $modal.find("[data-contrasena-error]");

        $(document).on("click", "[data-contrasena]", function () {
            var $b = $(this);
            $modal.find("[data-contrasena-id]").val($b.attr("data-id"));
            $modal.find("[data-contrasena-usuario]").text($b.attr("data-usuario"));
            $nueva.val("").attr("type", "password");
            $confirmar.val("").removeClass("is-invalid");
            $error.text("");
            window.bootstrap.Tab.getOrCreateInstance(document.getElementById("pestana-asignar")).show();
            modal.show();
        });

        $modal.on("shown.bs.modal", function () { $nueva.trigger("focus"); });

        $modal.on("click", "[data-ver-contrasena]", function () {
            var ver = $nueva.attr("type") === "password";
            $nueva.attr("type", ver ? "text" : "password");
            $confirmar.attr("type", ver ? "text" : "password");
            $(this).find("i").toggleClass("bi-eye", !ver).toggleClass("bi-eye-slash", ver);
        });

        $("#formulario-asignar").on("submit", function (e) {
            if ($nueva.val() !== $confirmar.val()) {
                e.preventDefault();
                e.stopImmediatePropagation();
                $confirmar.addClass("is-invalid").trigger("focus");
                $error.text(SGEI.mensaje("Js_ContrasenasNoCoinciden"));
                SGEI.ocultarSpinner();
            }
        });
        $confirmar.on("input", function () { $confirmar.removeClass("is-invalid"); });
    });
})(jQuery);
