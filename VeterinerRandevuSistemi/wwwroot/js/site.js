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

    function klinikCalismaSaatleriniGuncelle(modSecici) {
        var form = modSecici.closest('form');
        if (!form) {
            return;
        }

        var saatAlani = form.querySelector('[data-vrs-saat-alani]');
        var bilgiNotu = form.querySelector('[data-vrs-yedi-yirmi-dort-not]');
        if (!saatAlani) {
            return;
        }

        var yediYirmiDortMu = modSecici.value === 'YediYirmiDort';
        var acilisGirdisi = saatAlani.querySelector('input[name="AcilisSaati"]');
        var kapanisGirdisi = saatAlani.querySelector('input[name="KapanisSaati"]');

        saatAlani.classList.toggle('d-none', yediYirmiDortMu);
        if (bilgiNotu) {
            bilgiNotu.classList.toggle('d-none', !yediYirmiDortMu);
        }

        if (acilisGirdisi) {
            acilisGirdisi.disabled = yediYirmiDortMu;
            if (!yediYirmiDortMu && (!acilisGirdisi.value || acilisGirdisi.value === '00:00')) {
                acilisGirdisi.value = '09:00';
            }
        }

        if (kapanisGirdisi) {
            kapanisGirdisi.disabled = yediYirmiDortMu;
            if (!yediYirmiDortMu && (!kapanisGirdisi.value || kapanisGirdisi.value === '23:59')) {
                kapanisGirdisi.value = '18:00';
            }
        }
    }

    document.querySelectorAll('[data-vrs-calisma-modu]').forEach(function (modSecici) {
        klinikCalismaSaatleriniGuncelle(modSecici);
        modSecici.addEventListener('change', function () {
            klinikCalismaSaatleriniGuncelle(modSecici);
        });
    });

    document.querySelectorAll('[data-vrs-randevu-klinik-filtre]').forEach(function (klinikSecici) {
        klinikSecici.addEventListener('change', function () {
            var form = klinikSecici.closest('form');
            if (!form) {
                return;
            }

            var hekimSecici = form.querySelector('select[name="hekimId"]');
            if (hekimSecici) {
                hekimSecici.value = '';
            }

            form.submit();
        });
    });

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
