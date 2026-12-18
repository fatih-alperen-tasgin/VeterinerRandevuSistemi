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

    function seciliMetinBasliginiGuncelle(secici) {
        if (!secici || secici.dataset.vrsSabitTitle === 'true' || secici.selectedIndex < 0) {
            return;
        }

        var secili = secici.options[secici.selectedIndex];
        var metin = secili ? (secili.textContent || '').trim() : '';

        if (metin && secici.scrollWidth > secici.clientWidth + 2) {
            secici.title = metin;
        } else {
            secici.removeAttribute('title');
        }
    }

    var formSeciciler = document.querySelectorAll('select.form-select');
    formSeciciler.forEach(function (secici) {
        if (secici.hasAttribute('title') && (secici.getAttribute('title') || '').trim() !== '') {
            secici.dataset.vrsSabitTitle = 'true';
            return;
        }

        seciliMetinBasliginiGuncelle(secici);
        secici.addEventListener('change', function () {
            seciliMetinBasliginiGuncelle(secici);
        });
    });

    if (formSeciciler.length > 0) {
        window.addEventListener('resize', function () {
            formSeciciler.forEach(seciliMetinBasliginiGuncelle);
        });
    }

    function hekimUzmanlikBilgisiniGuncelle(secici) {
        if (!secici) {
            return;
        }

        var hedefId = secici.getAttribute('data-vrs-hekim-uzmanlik-hedef');
        if (!hedefId) {
            return;
        }

        var hedefAlani = document.getElementById(hedefId);
        if (!hedefAlani) {
            return;
        }

        var secili = secici.selectedIndex >= 0 ? secici.options[secici.selectedIndex] : null;
        var uzmanlik = secili && secili.value ? (secili.getAttribute('data-uzmanlik') || '').trim() : '';

        hedefAlani.textContent = uzmanlik
            ? 'Uzmanlık Alanı: ' + uzmanlik
            : 'Seçili hekimin uzmanlık alanı burada görünür.';
    }

    document.querySelectorAll('select[data-vrs-hekim-uzmanlik-hedef]').forEach(function (hekimSecici) {
        hekimUzmanlikBilgisiniGuncelle(hekimSecici);
        hekimSecici.addEventListener('change', function () {
            hekimUzmanlikBilgisiniGuncelle(hekimSecici);
        });
        hekimSecici.addEventListener('vrs-hekim-guncellendi', function () {
            hekimUzmanlikBilgisiniGuncelle(hekimSecici);
            seciliMetinBasliginiGuncelle(hekimSecici);
        });
    });

    function sifreAlaniniGizle(kapsayici) {
        if (!kapsayici) {
            return;
        }

        var girdi = kapsayici.querySelector('input');
        var buton = kapsayici.querySelector('[data-vrs-sifre-degistir]');

        if (girdi && girdi.type !== 'password') {
            girdi.type = 'password';
        }

        if (buton) {
            buton.setAttribute('aria-pressed', 'false');
            buton.setAttribute('aria-label', 'Şifreyi göster');
            buton.textContent = 'Göster';
        }
    }

    function kapsamdakiSifreleriGizle(kok) {
        if (!kok || typeof kok.querySelectorAll !== 'function') {
            return;
        }

        kok.querySelectorAll('.vrs-sifre-kapsayici').forEach(sifreAlaniniGizle);
    }

    function sifreGorunurlugunuDegistir(buton) {
        if (!buton || buton.disabled) {
            return;
        }

        var kapsayici = buton.closest('.vrs-sifre-kapsayici');
        if (!kapsayici) {
            return;
        }

        var girdi = kapsayici.querySelector('input');
        if (!girdi || girdi.disabled || girdi.readOnly) {
            return;
        }

        if (girdi.type === 'password') {
            girdi.type = 'text';
            buton.setAttribute('aria-pressed', 'true');
            buton.setAttribute('aria-label', 'Şifreyi gizle');
            buton.textContent = 'Gizle';
            return;
        }

        sifreAlaniniGizle(kapsayici);
    }

    document.querySelectorAll('[data-vrs-sifre-degistir]').forEach(function (buton) {
        buton.addEventListener('click', function () {
            sifreGorunurlugunuDegistir(buton);
        });
    });

    document.addEventListener('reset', function (olay) {
        var form = olay.target;
        if (!form || form.tagName !== 'FORM') {
            return;
        }

        kapsamdakiSifreleriGizle(form);
    });

    document.addEventListener('vrs-sifre-gizle', function (olay) {
        kapsamdakiSifreleriGizle(olay.target);
    });

    document.addEventListener('submit', function (olay) {
        var form = olay.target;
        if (!form || form.tagName !== 'FORM') {
            return;
        }

        // Form gönderimi sırasında görünür bırakılmış parola alanlarını tekrar gizle
        kapsamdakiSifreleriGizle(form);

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
        kapsamdakiSifreleriGizle(document);
        document.querySelectorAll('form[data-vrs-gonderim-metni]').forEach(butonDurumunuSifirla);
    });
})();
