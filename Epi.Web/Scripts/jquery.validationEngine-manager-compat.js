(function ($) {
    "use strict";

    var validationEngine = $.fn.validationEngine;
    if (typeof validationEngine !== "function") {
        throw new Error("ValidationEngine must load before its Manager compatibility adapter.");
    }

    $.fn.validationEngine = function (method) {
        if (method !== "hidePrompt") {
            return validationEngine.apply(this, arguments);
        }

        return this.each(function () {
            if (!this.id) {
                return;
            }

            var promptClass = this.id.replace(/:/g, "_").replace(/\./g, "_") + "formError";
            $(".formError").filter(function () {
                return this.classList.contains(promptClass);
            }).fadeTo("fast", 0.3, function () {
                $(this).closest(".formError").remove();
            });
        });
    };
})(jQuery);
