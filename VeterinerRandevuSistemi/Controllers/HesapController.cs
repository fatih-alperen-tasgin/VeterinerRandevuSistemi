using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;
    private readonly SignInManager<IdentityUser> _girisYoneticisi;
    private readonly RoleManager<IdentityRole> _rolYoneticisi;
    private readonly ILogger<HesapController> _gunlukleyici;

    public HesapController(
        UserManager<IdentityUser> kullaniciYoneticisi,
        SignInManager<IdentityUser> girisYoneticisi,
        RoleManager<IdentityRole> rolYoneticisi,
        ILogger<HesapController> gunlukleyici)
    {
        ArgumentNullException.ThrowIfNull(kullaniciYoneticisi);
        ArgumentNullException.ThrowIfNull(girisYoneticisi);
        ArgumentNullException.ThrowIfNull(rolYoneticisi);
        ArgumentNullException.ThrowIfNull(gunlukleyici);

        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
        _rolYoneticisi = rolYoneticisi;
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

        IdentityUser? kullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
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

        model.Eposta = model.Eposta?.Trim() ?? string.Empty;
        model.DonusAdresi = GecerliDonusAdresiniAl(model.DonusAdresi);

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

        IdentityUser? mevcutKullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
        if (mevcutKullanici != null)
        {
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresi ile kayıtlı bir hesap zaten bulunmaktadır.");
            return View(model);
        }

        IdentityUser yeniKullanici = new IdentityUser
        {
            UserName = model.Eposta,
            Email = model.Eposta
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

        TempData["BasariMesaji"] = "Üyelik kaydınız başarıyla oluşturuldu. Hoş geldiniz!";

        if (!string.IsNullOrEmpty(model.DonusAdresi))
        {
            return LocalRedirect(model.DonusAdresi);
        }

        return RedirectToAction("Index", "Home");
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

    private static string IdentityHatasiniTurkceyeCevir(IdentityError hata)
    {
        return hata.Code switch
        {
            "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi ile kayıtlı bir hesap zaten bulunmaktadır.",
            "InvalidEmail" or "InvalidUserName" => "Geçersiz bir e-posta adresi girdiniz.",
            "PasswordTooShort" => "Parola belirlenen minimum uzunluktan kısa olamaz.",
            "PasswordRequiresDigit" => "Parola en az bir rakam içermelidir.",
            "PasswordRequiresLower" => "Parola en az bir küçük harf içermelidir.",
            "PasswordRequiresUpper" => "Parola en az bir büyük harf içermelidir.",
            "PasswordRequiresNonAlphanumeric" => "Parola en az bir özel karakter içermelidir.",
            _ => "Kayıt işlemi sırasında beklenmeyen bir hata oluştu. Lütfen bilgilerinizi kontrol edin."
        };
    }
}
