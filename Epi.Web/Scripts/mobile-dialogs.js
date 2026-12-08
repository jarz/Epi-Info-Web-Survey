(function ($, window) {
    window.ShowMobileDialog = function (title, content, options) {
        options = options || {};

        var $dialog = $('<div></div>').html(content);
        if (options.id) {
            $dialog.attr('id', options.id);
        }

        $dialog.on('click', '[rel="close"]', function (event) {
            event.preventDefault();
            $dialog.dialog('close');
        });

        $dialog.dialog({
            autoOpen: false,
            close: function () {
                window.setTimeout(function () {
                    $dialog.dialog('destroy').remove();
                }, 0);
            },
            dialogClass: 'epi-mobile-dialog',
            draggable: false,
            height: 'auto',
            modal: true,
            resizable: false,
            title: title,
            width: options.width || Math.max(240, Math.min(560, window.innerWidth - 32))
        });
        $dialog.dialog('open');
        return $dialog;
    };
})(jQuery, window);
