using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

public class HesapController : Controller
{
    private const string TekTipSifirlamaMesaji =
        "Eğer bu e-posta adresi sistemimizde kayıtlıysa, şifre sıfırlama talimatları gönderilmiştir.";

    private readonly UserManager<UygulamaKullanicisi> _kullaniciYoneticisi;
    private readonly SignInManager<UygulamaKullanicisi> _girisYoneticisi;
    private readonly RoleManager<IdentityRole> _rolYoneticisi;
    private readonly IEpostaGonderici _epostaGonderici;
    private readonly IHostEnvironment _ortam;
    private readonly ILogger<HesapController> _gunlukleyici;

    public HesapController(
        UserManager<UygulamaKullanicisi> kullaniciYoneticisi,
        SignInManager<UygulamaKullanicisi> girisYoneticisi,
        RoleManager<IdentityRole> rolYoneticisi,
        IEpostaGonderici epostaGonderici,
        IHostEnvironment ortam,
        ILogger<HesapController> gunlukleyici)
    {
        ArgumentNullException.ThrowIfNull(kullaniciYoneticisi);
        ArgumentNullException.ThrowIfNull(girisYoneticisi);
        ArgumentNullException.ThrowIfNull(rolYoneticisi);
        ArgumentNullException.ThrowIfNull(epostaGonderici);
        ArgumentNullException.ThrowIfNull(ortam);
        ArgumentNullException.ThrowIfNull(gunlukleyici);

        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
        _rolYoneticisi = rolYoneticisi;
        _epostaGonderici = epostaGonderici;
        _ortam = ortam;
        _gunlukleyici = gunlukleyici;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Giris(string? donusAdresi = null)
    {
        string? guvenliAdres = GecerliDonusAdresiniAl(donusAdresi);

        if (User.Identity?.IsAuthenticated == true)
        {
            if (!string.IsNullOrEmpty(guvenliAdres))
            {
                return LocalRedirect(guvenliAdres);
            }

            return RedirectToAction("Index", "Home");
        }

        GirisViewModel model = new GirisViewModel
        {
            DonusAdresi = guvenliAdres
        };

        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel? model)
    {
        if (model == null)
        {
            TempData["HataMesaji"] = "Giriş bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Giris));
        }

        model.Eposta = model.Eposta?.Trim() ?? string.Empty;
        model.DonusAdresi = GecerliDonusAdresiniAl(model.DonusAdresi);

        if (string.IsNullOrWhiteSpace(model.Eposta))
        {
            ModelState.AddModelError(nameof(model.Eposta), "E-posta adresi zorunludur.");
        }

        if (string.IsNullOrEmpty(model.Parola))
        {
            ModelState.AddModelError(nameof(model.Parola), "Parola zorunludur.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        UygulamaKullanicisi? kullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
        if (kullanici == null)
        {
            ModelState.AddModelError(string.Empty, "E-posta adresi veya parola hatalı.");
            return View(model);
        }

        Microsoft.AspNetCore.Identity.SignInResult girisSonucu = await _girisYoneticisi.PasswordSignInAsync(
            kullanici,
            model.Parola,
            model.BeniHatirla,
            lockoutOnFailure: true);

        if (girisSonucu.Succeeded)
        {
            _gunlukleyici.LogInformation("Kullanici basariyla giris yapti: {KullaniciId}", kullanici.Id);
            TempData["BasariMesaji"] = "Giriş işlemi başarıyla tamamlandı.";

            if (!string.IsNullOrEmpty(model.DonusAdresi))
            {
                return LocalRedirect(model.DonusAdresi);
            }

            return RedirectToAction("Index", "Home");
        }

        if (girisSonucu.IsLockedOut)
        {
            _gunlukleyici.LogWarning("Kullanici hesabi gecici olarak kilitlendi: {KullaniciId}", kullanici.Id);
            ModelState.AddModelError(
                string.Empty,
                "Çok fazla hatalı giriş denemesi nedeniyle hesabınız geçici olarak kilitlendi. Lütfen daha sonra tekrar deneyin.");
            return View(model);
        }

        if (girisSonucu.IsNotAllowed)
        {
            ModelState.AddModelError(string.Empty, "Hesabınızla şu anda giriş yapılmasına izin verilmiyor.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "E-posta adresi veya parola hatalı.");
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Kayit(string? donusAdresi = null)
    {
        string? guvenliAdres = GecerliDonusAdresiniAl(donusAdresi);

        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        KayitViewModel model = new KayitViewModel
        {
            DonusAdresi = guvenliAdres
        };

        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel? model)
    {
        if (model == null)
        {
            TempData["HataMesaji"] = "Kayıt bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Kayit));
        }

        model.AdSoyad = model.AdSoyad?.Trim() ?? string.Empty;
        model.Eposta = model.Eposta?.Trim() ?? string.Empty;
        model.DonusAdresi = GecerliDonusAdresiniAl(model.DonusAdresi);

        if (string.IsNullOrWhiteSpace(model.AdSoyad))
        {
            ModelState.AddModelError(nameof(model.AdSoyad), "Ad soyad zorunludur.");
        }

        if (string.IsNullOrWhiteSpace(model.Eposta))
        {
            ModelState.AddModelError(nameof(model.Eposta), "E-posta adresi zorunludur.");
        }

        if (string.IsNullOrEmpty(model.Parola) || model.Parola.Length < 6)
        {
            ModelState.AddModelError(nameof(model.Parola), "Parola en az 6 karakter olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        UygulamaKullanicisi? mevcutKullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
        if (mevcutKullanici != null)
        {
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresi ile kayıtlı bir hesap zaten bulunmaktadır.");
            return View(model);
        }

        UygulamaKullanicisi yeniKullanici = new UygulamaKullanicisi
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad
        };

        IdentityResult olusturmaSonucu = await _kullaniciYoneticisi.CreateAsync(yeniKullanici, model.Parola);
        if (!olusturmaSonucu.Succeeded)
        {
            foreach (IdentityError hata in olusturmaSonucu.Errors)
            {
                ModelState.AddModelError(string.Empty, IdentityHatasiniTurkceyeCevir(hata));
            }

            return View(model);
        }

        if (!await _rolYoneticisi.RoleExistsAsync(VeriBaslatici.RolUye))
        {
            IdentityResult rolOlusturmaSonucu = await _rolYoneticisi.CreateAsync(new IdentityRole(VeriBaslatici.RolUye));
            if (!rolOlusturmaSonucu.Succeeded)
            {
                _gunlukleyici.LogError("Uye rolu olusturulamadigi icin yeni kullanici geri aliniyor: {KullaniciId}", yeniKullanici.Id);
                await _kullaniciYoneticisi.DeleteAsync(yeniKullanici);
                ModelState.AddModelError(string.Empty, "Üyelik rolü tanımlanırken bir hata oluştu. Lütfen daha sonra tekrar deneyin.");
                return View(model);
            }
        }

        IdentityResult rolAtamaSonucu = await _kullaniciYoneticisi.AddToRoleAsync(yeniKullanici, VeriBaslatici.RolUye);
        if (!rolAtamaSonucu.Succeeded)
        {
            _gunlukleyici.LogError("Yeni kullaniciya Uye rolu atanamadi, kayit geri aliniyor: {KullaniciId}", yeniKullanici.Id);
            await _kullaniciYoneticisi.DeleteAsync(yeniKullanici);
            ModelState.AddModelError(string.Empty, "Üyelik rolü atanırken bir hata oluştu. Lütfen tekrar deneyin.");
            return View(model);
        }

        await _girisYoneticisi.SignInAsync(yeniKullanici, isPersistent: false);
        _gunlukleyici.LogInformation("Yeni uye kaydi olusturuldu ve oturum acildi: {KullaniciId}", yeniKullanici.Id);

        TempData["BasariMesaji"] = $"Üyelik kaydınız başarıyla oluşturuldu. Hoş geldiniz, {yeniKullanici.AdSoyad}!";

        if (!string.IsNullOrEmpty(model.DonusAdresi))
        {
            return LocalRedirect(model.DonusAdresi);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult SifremiUnuttum()
    {
        return View(new SifremiUnuttumViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifremiUnuttum(SifremiUnuttumViewModel? model, CancellationToken iptalBelirteci = default)
    {
        if (model == null)
        {
            return View(new SifremiUnuttumViewModel());
        }

        model.Eposta = model.Eposta?.Trim() ?? string.Empty;
        model.TalepGonderildiMi = false;
        model.BilgiMesaji = null;
        model.GelistiriciTestBaglantisi = null;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        UygulamaKullanicisi? kullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
        if (kullanici != null)
        {
            string hamJeton = await _kullaniciYoneticisi.GeneratePasswordResetTokenAsync(kullanici);
            string kodlanmisJeton = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(hamJeton));
            string? sifirlamaBaglantisi = Url.Action(
                nameof(SifreSifirla),
                "Hesap",
                new { eposta = kullanici.Email ?? model.Eposta, jeton = kodlanmisJeton },
                Request.Scheme);

            if (!string.IsNullOrWhiteSpace(sifirlamaBaglantisi))
            {
                EpostaGonderimSonucu gonderimSonucu = await _epostaGonderici.SifreSifirlamaBaglantisiGonderAsync(
                    kullanici.Email ?? model.Eposta,
                    sifirlamaBaglantisi,
                    iptalBelirteci);

                // Test baglantisi yalnizca IsDevelopment() ortaminda ve SMTP yokken gosterilir; Production'da asla donmez.
                if (gonderimSonucu.GelistiriciModuMu &&
                    _ortam.IsDevelopment() &&
                    !string.IsNullOrWhiteSpace(gonderimSonucu.GelistiriciBaglantisi))
                {
                    Response.Headers.CacheControl = "no-store";
                    model.GelistiriciTestBaglantisi = gonderimSonucu.GelistiriciBaglantisi;
                }
            }

            // Jeton veya tam sifirlama baglantisi kesinlikle loglara yazilmaz.
            _gunlukleyici.LogInformation("Sifre sifirlama talebi islendi. KullaniciId: {KullaniciId}", kullanici.Id);
        }

        // Kullanici e-postasinin sistemde olup olmadigini belli etmemek icin her durumda ayni tek tip mesaj donulur.
        model.TalepGonderildiMi = true;
        model.BilgiMesaji = TekTipSifirlamaMesaji;
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult SifreSifirla(string? eposta = null, string? jeton = null)
    {
        string temizEposta = eposta?.Trim() ?? string.Empty;
        string temizJeton = jeton?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(temizEposta) || string.IsNullOrWhiteSpace(temizJeton))
        {
            TempData["HataMesaji"] = "Şifre sıfırlama bağlantısı eksik veya geçersiz.";
            return RedirectToAction(nameof(SifremiUnuttum));
        }

        SifreSifirlaViewModel model = new SifreSifirlaViewModel
        {
            Eposta = temizEposta,
            Jeton = temizJeton
        };

        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreSifirla(SifreSifirlaViewModel? model)
    {
        if (model == null)
        {
            TempData["HataMesaji"] = "Şifre sıfırlama bilgileri alınamadı.";
            return RedirectToAction(nameof(SifremiUnuttum));
        }

        model.Eposta = model.Eposta?.Trim() ?? string.Empty;
        model.Jeton = model.Jeton?.Trim() ?? string.Empty;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string cozulenJeton;
        try
        {
            byte[] jetonBaytlari = WebEncoders.Base64UrlDecode(model.Jeton);
            cozulenJeton = Encoding.UTF8.GetString(jetonBaytlari);
        }
        catch (FormatException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Şifre sıfırlama bağlantısı geçersiz veya bozulmuş. Lütfen yeni bir talep oluşturun.");
            return View(model);
        }

        UygulamaKullanicisi? kullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
        if (kullanici == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Şifre sıfırlama bağlantısı geçersiz veya süresi dolmuş. Lütfen yeni bir talep oluşturun.");
            return View(model);
        }

        IdentityResult sonuc = await _kullaniciYoneticisi.ResetPasswordAsync(
            kullanici,
            cozulenJeton,
            model.YeniParola);

        if (!sonuc.Succeeded)
        {
            bool gecersizJetonMu = sonuc.Errors.Any(h =>
                string.Equals(h.Code, "InvalidToken", StringComparison.OrdinalIgnoreCase));

            if (gecersizJetonMu)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Şifre sıfırlama bağlantısı geçersiz veya süresi dolmuş. Lütfen yeni bir talep oluşturun.");
            }
            else
            {
                foreach (IdentityError hata in sonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, IdentityHatasiniTurkceyeCevir(hata));
                }
            }

            return View(model);
        }

        _gunlukleyici.LogInformation("Kullanici sifresi sifirlama baglantisiyla guncellendi. KullaniciId: {KullaniciId}", kullanici.Id);
        TempData["BasariMesaji"] = "Şifreniz başarıyla güncellendi. Yeni şifrenizle giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Giris));
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profil()
    {
        UygulamaKullanicisi? kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici == null)
        {
            await _girisYoneticisi.SignOutAsync();
            return RedirectToAction(nameof(Giris));
        }

        ProfilViewModel model = new ProfilViewModel
        {
            Eposta = kullanici.Email ?? kullanici.UserName ?? string.Empty,
            AdSoyad = kullanici.AdSoyad ?? string.Empty,
            Telefon = kullanici.PhoneNumber
        };

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profil(ProfilViewModel? model)
    {
        if (model == null)
        {
            TempData["HataMesaji"] = "Profil bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Profil));
        }

        // Disaridan kullanici kimligi alinmaz; yalnizca oturum acmis hesap guncellenir.
        UygulamaKullanicisi? kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici == null)
        {
            await _girisYoneticisi.SignOutAsync();
            return RedirectToAction(nameof(Giris));
        }

        // E-posta alani formdan gelen degerle degil, her zaman veritabanindaki kayitla doldurulur.
        ModelState.Remove(nameof(model.Eposta));
        model.Eposta = kullanici.Email ?? kullanici.UserName ?? string.Empty;
        model.AdSoyad = model.AdSoyad?.Trim() ?? string.Empty;
        string? temizTelefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();
        model.Telefon = temizTelefon;

        if (string.IsNullOrWhiteSpace(model.AdSoyad))
        {
            ModelState.AddModelError(nameof(model.AdSoyad), "Ad soyad zorunludur.");
        }
        else if (model.AdSoyad.Length < 2 || model.AdSoyad.Length > 120)
        {
            ModelState.AddModelError(nameof(model.AdSoyad), "Ad soyad en az 2, en fazla 120 karakter olabilir.");
        }

        string? telefonHatasi = TelefonuDogrula(temizTelefon);
        if (!string.IsNullOrEmpty(telefonHatasi))
        {
            ModelState.AddModelError(nameof(model.Telefon), telefonHatasi);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        kullanici.AdSoyad = model.AdSoyad;
        kullanici.PhoneNumber = temizTelefon;

        IdentityResult guncellemeSonucu = await _kullaniciYoneticisi.UpdateAsync(kullanici);
        if (!guncellemeSonucu.Succeeded)
        {
            foreach (IdentityError hata in guncellemeSonucu.Errors)
            {
                ModelState.AddModelError(string.Empty, IdentityHatasiniTurkceyeCevir(hata));
            }

            return View(model);
        }

        TempData["BasariMesaji"] = "Profil bilgileriniz başarıyla güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        TempData["BasariMesaji"] = "Oturumunuz güvenli bir şekilde kapatıldı.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult YetkisizErisim(string? donusAdresi = null)
    {
        ViewData["IstenenAdres"] = GecerliDonusAdresiniAl(donusAdresi);
        return View();
    }

    private string? GecerliDonusAdresiniAl(string? donusAdresi)
    {
        string? adayAdres = string.IsNullOrWhiteSpace(donusAdresi)
            ? Request.Query["ReturnUrl"].FirstOrDefault()
            : donusAdresi;

        if (!string.IsNullOrWhiteSpace(adayAdres) && Url.IsLocalUrl(adayAdres))
        {
            return adayAdres;
        }

        return null;
    }

    private static string? TelefonuDogrula(string? telefon)
    {
        if (string.IsNullOrWhiteSpace(telefon))
        {
            return null;
        }

        if (telefon.Length > 20)
        {
            return "Telefon numarası en fazla 20 karakter olabilir.";
        }

        int rakamSayisi = 0;
        foreach (char karakter in telefon)
        {
            if (char.IsDigit(karakter))
            {
                rakamSayisi++;
                continue;
            }

            if (char.IsLetter(karakter))
            {
                return "Telefon numarasında harf bulunamaz. Yalnızca rakam, boşluk, +, -, ( ve ) kullanabilirsiniz.";
            }

            if (karakter is not (' ' or '+' or '-' or '(' or ')'))
            {
                return "Telefon numarası geçersiz karakter içeriyor. Yalnızca rakam, boşluk, +, -, ( ve ) kullanabilirsiniz.";
            }
        }

        if (rakamSayisi < 10)
        {
            return "Telefon numarası en az 10 rakam içermelidir.";
        }

        return null;
    }

    private static string IdentityHatasiniTurkceyeCevir(IdentityError hata)
    {
        return hata.Code switch
        {
            "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi ile kayıtlı bir hesap zaten bulunmaktadır.",
            "InvalidEmail" or "InvalidUserName" => "Geçersiz bir e-posta adresi girdiniz.",
            "InvalidToken" => "Şifre sıfırlama bağlantısı geçersiz veya süresi dolmuş.",
            "PasswordTooShort" => "Şifre belirlenen minimum uzunluktan kısa olamaz.",
            "PasswordRequiresDigit" => "Şifre en az bir rakam içermelidir.",
            "PasswordRequiresLower" => "Şifre en az bir küçük harf içermelidir.",
            "PasswordRequiresUpper" => "Şifre en az bir büyük harf içermelidir.",
            "PasswordRequiresNonAlphanumeric" => "Şifre en az bir özel karakter içermelidir.",
            _ => "İşlem sırasında beklenmeyen bir hata oluştu. Lütfen bilgilerinizi kontrol edin."
        };
    }
}
