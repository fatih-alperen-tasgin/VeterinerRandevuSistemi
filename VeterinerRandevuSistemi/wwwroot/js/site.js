(function () {
    'use strict';

    function butonDurumunuSifirla(form) {
        form.dataset.vrsGonderiliyor = 'false';
        form.querySelectorAll('button[data-vrs-orijinal-metin]').forEach(function (buton) {
            buton.disabled = false;
            buton.removeAttribute('aria-busy');
            buton.textContent = buton.dataset.vrsOrijinalMetin;
            delete buton.dataset.vrsOrijinalMetin;
        });
    }

    document.addEventListener('submit', function (olay) {
        var form = olay.target;
        if (!form || form.tagName !== 'FORM') {
            return;
        }

        var gonderimMetni = form.getAttribute('data-vrs-gonderim-metni');
        if (!gonderimMetni) {
            return;
        }

        if (olay.defaultPrevented) {
            return;
        }

        if (window.jQuery) {
            var $form = window.jQuery(form);
            if ($form.data('validator') && typeof $form.valid === 'function' && !$form.valid()) {
                return;
            }
        }

        if (form.dataset.vrsGonderiliyor === 'true') {
            olay.preventDefault();
            return;
        }

        var buton = olay.submitter || form.querySelector('button[type="submit"]:not([disabled])');
        if (!buton || buton.tagName !== 'BUTTON') {
            return;
        }

        form.dataset.vrsGonderiliyor = 'true';
        buton.dataset.vrsOrijinalMetin = buton.textContent;
        buton.textContent = gonderimMetni;
        buton.setAttribute('aria-busy', 'true');
        buton.disabled = true;
    });

    window.addEventListener('pageshow', function () {
        document.querySelectorAll('form[data-vrs-gonderim-metni]').forEach(butonDurumunuSifirla);
    });
})();
