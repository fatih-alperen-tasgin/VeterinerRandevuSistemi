using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

[Authorize(Roles = VeriBaslatici.RolAdmin)]
public class VeterinerHekimController : Controller
{
    private readonly IVeterinerHekimServisi _hekimServisi;
    private readonly IKlinikServisi _klinikServisi;
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;
    private readonly RoleManager<IdentityRole> _rolYoneticisi;
    private readonly ILogger<VeterinerHekimController> _gunlukleyici;

    public VeterinerHekimController(
        IVeterinerHekimServisi hekimServisi,
        IKlinikServisi klinikServisi,
        UserManager<IdentityUser> kullaniciYoneticisi,
        RoleManager<IdentityRole> rolYoneticisi,
        ILogger<VeterinerHekimController> gunlukleyici)
    {
        ArgumentNullException.ThrowIfNull(hekimServisi);
        ArgumentNullException.ThrowIfNull(klinikServisi);
        ArgumentNullException.ThrowIfNull(kullaniciYoneticisi);
        ArgumentNullException.ThrowIfNull(rolYoneticisi);
        ArgumentNullException.ThrowIfNull(gunlukleyici);

        _hekimServisi = hekimServisi;
        _klinikServisi = klinikServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _rolYoneticisi = rolYoneticisi;
        _gunlukleyici = gunlukleyici;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? klinikId = null, string? uzmanlikFiltresi = null)
    {
        int? gecerliKlinikId = klinikId.HasValue && klinikId.Value > 0 ? klinikId : null;
        string? temizUzmanlik = string.IsNullOrWhiteSpace(uzmanlikFiltresi) ? null : uzmanlikFiltresi.Trim();

        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        List<VeterinerHekim> hekimler = await _hekimServisi.TumunuGetirAsync(gecerliKlinikId, temizUzmanlik);
        IList<IdentityUser> veterinerKullanicilar = await _kullaniciYoneticisi.GetUsersInRoleAsync(VeriBaslatici.RolVeteriner);

        Dictionary<string, string> kullaniciEpostaHaritasi = veterinerKullanicilar
            .ToDictionary(k => k.Id, k => k.Email ?? k.UserName ?? k.Id);

        List<VeterinerHekimListeSatiriViewModel> satirlar = hekimler.Select(h =>
        {
            string? bagliEposta = null;
            if (!string.IsNullOrWhiteSpace(h.KullaniciId) &&
                kullaniciEpostaHaritasi.TryGetValue(h.KullaniciId, out string? bulunanEposta))
            {
                bagliEposta = bulunanEposta;
            }

            return new VeterinerHekimListeSatiriViewModel
            {
                Hekim = h,
                BagliKullaniciEposta = bagliEposta
            };
        }).ToList();

        VeterinerHekimListeViewModel model = new VeterinerHekimListeViewModel
        {
            SeciliKlinikId = gecerliKlinikId,
            UzmanlikFiltresi = temizUzmanlik,
            Klinikler = KlinikSecenekleriniOlustur(klinikler, gecerliKlinikId),
            Hekimler = satirlar
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        if (klinikler.Count == 0)
        {
            TempData["UyariMesaji"] = "Veteriner hekim ekleyebilmek için önce en az bir klinik oluşturmalısınız.";
            return RedirectToAction("Index", "Klinik");
        }

        VeterinerHekimFormViewModel model = new VeterinerHekimFormViewModel
        {
            CalismaBaslangic = new TimeOnly(9, 0),
            CalismaBitis = new TimeOnly(17, 0),
            HesapSecimModu = VeterinerHekimFormViewModel.ModYok
        };

        await SecenekleriDoldurAsync(model, haricHekimId: null);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(VeterinerHekimFormViewModel? model)
    {
        if (model == null)
        {
            TempData["HataMesaji"] = "Veteriner hekim bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Olustur));
        }

        Temizle(model);

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model, haricHekimId: null);
            return View(model);
        }

        if (!await KlinikSaatleriniOnKontrolEtAsync(model))
        {
            await SecenekleriDoldurAsync(model, haricHekimId: null);
            return View(model);
        }

        (bool hesapHazir, string? secilenKullaniciId, IdentityUser? yeniOlusturulanKullanici) =
            await VeterinerKullaniciHazirlaAsync(model, haricHekimId: null);

        if (!hesapHazir)
        {
            await SecenekleriDoldurAsync(model, haricHekimId: null);
            return View(model);
        }

        VeterinerHekim yeniHekim = new VeterinerHekim
        {
            KlinikId = model.KlinikId,
            AdSoyad = model.AdSoyad,
            UzmanlikAlani = model.UzmanlikAlani,
            CalismaBaslangic = model.CalismaBaslangic,
            CalismaBitis = model.CalismaBitis,
            KullaniciId = secilenKullaniciId
        };

        ServisSonucu<VeterinerHekim> sonuc = await _hekimServisi.OlusturAsync(yeniHekim);
        if (!sonuc.Basarili)
        {
            await YeniKullaniciyiGeriAlAsync(yeniOlusturulanKullanici);
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await SecenekleriDoldurAsync(model, haricHekimId: null);
            return View(model);
        }

        TempData["BasariMesaji"] = yeniOlusturulanKullanici != null
            ? $"Veteriner hekim başarıyla eklendi ve '{yeniOlusturulanKullanici.Email}' hesabı ile eşleştirildi."
            : "Veteriner hekim başarıyla eklendi.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz veteriner hekim kimliği.";
            return RedirectToAction(nameof(Index));
        }

        VeterinerHekim? hekim = await _hekimServisi.IdIleGetirAsync(id);
        if (hekim == null)
        {
            TempData["HataMesaji"] = "Düzenlenecek veteriner hekim bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        string? bagliEposta = null;
        if (!string.IsNullOrWhiteSpace(hekim.KullaniciId))
        {
            IdentityUser? bagliKullanici = await _kullaniciYoneticisi.FindByIdAsync(hekim.KullaniciId);
            bagliEposta = bagliKullanici?.Email ?? bagliKullanici?.UserName;
        }

        VeterinerHekimFormViewModel model = new VeterinerHekimFormViewModel
        {
            Id = hekim.Id,
            KlinikId = hekim.KlinikId,
            AdSoyad = hekim.AdSoyad,
            UzmanlikAlani = hekim.UzmanlikAlani,
            CalismaBaslangic = hekim.CalismaBaslangic,
            CalismaBitis = hekim.CalismaBitis,
            KullaniciId = hekim.KullaniciId,
            BagliKullaniciEposta = bagliEposta,
            HesapSecimModu = string.IsNullOrWhiteSpace(hekim.KullaniciId)
                ? VeterinerHekimFormViewModel.ModYok
                : VeterinerHekimFormViewModel.ModMevcut
        };

        await SecenekleriDoldurAsync(model, haricHekimId: hekim.Id);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerHekimFormViewModel? model)
    {
        if (model == null || id <= 0 || id != model.Id)
        {
            TempData["HataMesaji"] = "Geçersiz veteriner hekim güncelleme isteği.";
            return RedirectToAction(nameof(Index));
        }

        VeterinerHekim? mevcutHekim = await _hekimServisi.IdIleGetirAsync(id);
        if (mevcutHekim == null)
        {
            TempData["HataMesaji"] = "Güncellenecek veteriner hekim bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        Temizle(model);

        if (!ModelState.IsValid)
        {
            await BagliEpostaBilgisiniYukleAsync(model, mevcutHekim.KullaniciId);
            await SecenekleriDoldurAsync(model, haricHekimId: id);
            return View(model);
        }

        if (!await KlinikSaatleriniOnKontrolEtAsync(model))
        {
            await BagliEpostaBilgisiniYukleAsync(model, mevcutHekim.KullaniciId);
            await SecenekleriDoldurAsync(model, haricHekimId: id);
            return View(model);
        }

        (bool hesapHazir, string? secilenKullaniciId, IdentityUser? yeniOlusturulanKullanici) =
            await VeterinerKullaniciHazirlaAsync(model, haricHekimId: id);

        if (!hesapHazir)
        {
            await BagliEpostaBilgisiniYukleAsync(model, mevcutHekim.KullaniciId);
            await SecenekleriDoldurAsync(model, haricHekimId: id);
            return View(model);
        }

        VeterinerHekim guncelHekim = new VeterinerHekim
        {
            Id = model.Id,
            KlinikId = model.KlinikId,
            AdSoyad = model.AdSoyad,
            UzmanlikAlani = model.UzmanlikAlani,
            CalismaBaslangic = model.CalismaBaslangic,
            CalismaBitis = model.CalismaBitis,
            KullaniciId = secilenKullaniciId
        };

        ServisSonucu<VeterinerHekim> sonuc = await _hekimServisi.GuncelleAsync(guncelHekim);
        if (!sonuc.Basarili)
        {
            await YeniKullaniciyiGeriAlAsync(yeniOlusturulanKullanici);
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await BagliEpostaBilgisiniYukleAsync(model, mevcutHekim.KullaniciId);
            await SecenekleriDoldurAsync(model, haricHekimId: id);
            return View(model);
        }

        TempData["BasariMesaji"] = yeniOlusturulanKullanici != null
            ? $"Veteriner hekim güncellendi ve yeni oluşturulan '{yeniOlusturulanKullanici.Email}' hesabı ile eşleştirildi."
            : "Veteriner hekim bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz veteriner hekim kimliği.";
            return RedirectToAction(nameof(Index));
        }

        VeterinerHekim? hekim = await _hekimServisi.IdIleGetirAsync(id);
        if (hekim == null)
        {
            TempData["HataMesaji"] = "Silinecek veteriner hekim bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        string? bagliEposta = null;
        if (!string.IsNullOrWhiteSpace(hekim.KullaniciId))
        {
            IdentityUser? bagliKullanici = await _kullaniciYoneticisi.FindByIdAsync(hekim.KullaniciId);
            bagliEposta = bagliKullanici?.Email ?? bagliKullanici?.UserName;
        }

        ViewData["BagliKullaniciEposta"] = bagliEposta;
        return View(hekim);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz veteriner hekim kimliği.";
            return RedirectToAction(nameof(Index));
        }

        ServisSonucu sonuc = await _hekimServisi.SilAsync(id);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Veteriner hekim başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> KlinikSaatleriniOnKontrolEtAsync(VeterinerHekimFormViewModel model)
    {
        Klinik? klinik = await _klinikServisi.IdIleGetirAsync(model.KlinikId);
        if (klinik == null)
        {
            ModelState.AddModelError(nameof(model.KlinikId), "Seçilen klinik bulunamadı.");
            return false;
        }

        if (model.CalismaBaslangic < klinik.AcilisSaati || model.CalismaBitis > klinik.KapanisSaati)
        {
            ModelState.AddModelError(
                nameof(model.CalismaBaslangic),
                $"Hekim çalışma saatleri seçilen kliniğin saatleri ({klinik.AcilisSaati:HH:mm} - {klinik.KapanisSaati:HH:mm}) içinde olmalıdır.");
            return false;
        }

        return true;
    }

    private async Task<(bool Basarili, string? KullaniciId, IdentityUser? YeniKullanici)> VeterinerKullaniciHazirlaAsync(
        VeterinerHekimFormViewModel model,
        int? haricHekimId)
    {
        if (model.HesapSecimModu == VeterinerHekimFormViewModel.ModYok)
        {
            return (true, null, null);
        }

        if (model.HesapSecimModu == VeterinerHekimFormViewModel.ModMevcut)
        {
            string? temizKullaniciId = model.KullaniciId?.Trim();
            if (string.IsNullOrWhiteSpace(temizKullaniciId))
            {
                ModelState.AddModelError(nameof(model.KullaniciId), "Lütfen mevcut bir veteriner kullanıcısı seçiniz.");
                return (false, null, null);
            }

            IdentityUser? secilenKullanici = await _kullaniciYoneticisi.FindByIdAsync(temizKullaniciId);
            if (secilenKullanici == null)
            {
                ModelState.AddModelError(nameof(model.KullaniciId), "Seçilen kullanıcı hesabı bulunamadı.");
                return (false, null, null);
            }

            bool veterinerRolundeMi = await _kullaniciYoneticisi.IsInRoleAsync(secilenKullanici, VeriBaslatici.RolVeteriner);
            if (!veterinerRolundeMi)
            {
                ModelState.AddModelError(nameof(model.KullaniciId), "Seçilen kullanıcı hesabı 'Veteriner' rolüne sahip değildir.");
                return (false, null, null);
            }

            VeterinerHekim? mevcutEslesme = await _hekimServisi.KullaniciIdIleGetirAsync(temizKullaniciId);
            if (mevcutEslesme != null && (!haricHekimId.HasValue || mevcutEslesme.Id != haricHekimId.Value))
            {
                ModelState.AddModelError(
                    nameof(model.KullaniciId),
                    $"Seçilen hesap zaten '{mevcutEslesme.AdSoyad}' adlı hekime bağlıdır.");
                return (false, null, null);
            }

            return (true, secilenKullanici.Id, null);
        }

        if (model.HesapSecimModu == VeterinerHekimFormViewModel.ModYeni)
        {
            string yeniEposta = model.YeniVeterinerEposta?.Trim() ?? string.Empty;
            string yeniParola = model.YeniVeterinerParola ?? string.Empty;

            IdentityUser? ayniEpostaKullanici = await _kullaniciYoneticisi.FindByEmailAsync(yeniEposta);
            if (ayniEpostaKullanici != null)
            {
                ModelState.AddModelError(
                    nameof(model.YeniVeterinerEposta),
                    "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten bulunmaktadır.");
                return (false, null, null);
            }

            IdentityUser yeniKullanici = new IdentityUser
            {
                UserName = yeniEposta,
                Email = yeniEposta,
                EmailConfirmed = true
            };

            IdentityResult olusturmaSonucu = await _kullaniciYoneticisi.CreateAsync(yeniKullanici, yeniParola);
            if (!olusturmaSonucu.Succeeded)
            {
                foreach (IdentityError hata in olusturmaSonucu.Errors)
                {
                    ModelState.AddModelError(string.Empty, IdentityHatasiniTurkceyeCevir(hata));
                }

                return (false, null, null);
            }

            if (!await _rolYoneticisi.RoleExistsAsync(VeriBaslatici.RolVeteriner))
            {
                IdentityResult rolOlusturmaSonucu = await _rolYoneticisi.CreateAsync(new IdentityRole(VeriBaslatici.RolVeteriner));
                if (!rolOlusturmaSonucu.Succeeded)
                {
                    await YeniKullaniciyiGeriAlAsync(yeniKullanici);
                    ModelState.AddModelError(string.Empty, "Veteriner rolü oluşturulamadığı için hesap kaydı iptal edildi.");
                    return (false, null, null);
                }
            }

            IdentityResult rolAtamaSonucu = await _kullaniciYoneticisi.AddToRoleAsync(yeniKullanici, VeriBaslatici.RolVeteriner);
            if (!rolAtamaSonucu.Succeeded)
            {
                await YeniKullaniciyiGeriAlAsync(yeniKullanici);
                ModelState.AddModelError(string.Empty, "Yeni hesaba Veteriner rolü atanamadığı için işlem geri alındı.");
                return (false, null, null);
            }

            _gunlukleyici.LogInformation("Yeni veteriner kullanici hesabi olusturuldu: {KullaniciId}", yeniKullanici.Id);
            return (true, yeniKullanici.Id, yeniKullanici);
        }

        ModelState.AddModelError(nameof(model.HesapSecimModu), "Geçersiz hesap eşleştirme seçeneği.");
        return (false, null, null);
    }

    private async Task YeniKullaniciyiGeriAlAsync(IdentityUser? yeniKullanici)
    {
        if (yeniKullanici == null)
        {
            return;
        }

        IdentityResult silmeSonucu = await _kullaniciYoneticisi.DeleteAsync(yeniKullanici);
        if (!silmeSonucu.Succeeded)
        {
            string hatalar = string.Join("; ", silmeSonucu.Errors.Select(h => h.Description));
            _gunlukleyici.LogError("Yeni olusturulan veteriner kullanicisi geri alinamadi ({KullaniciId}): {Hatalar}", yeniKullanici.Id, hatalar);
        }
    }

    private async Task BagliEpostaBilgisiniYukleAsync(VeterinerHekimFormViewModel model, string? mevcutKullaniciId)
    {
        if (string.IsNullOrWhiteSpace(mevcutKullaniciId))
        {
            model.BagliKullaniciEposta = null;
            return;
        }

        IdentityUser? bagliKullanici = await _kullaniciYoneticisi.FindByIdAsync(mevcutKullaniciId);
        model.BagliKullaniciEposta = bagliKullanici?.Email ?? bagliKullanici?.UserName;
    }

    private async Task SecenekleriDoldurAsync(VeterinerHekimFormViewModel model, int? haricHekimId)
    {
        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        model.Klinikler = KlinikSecenekleriniOlustur(klinikler, model.KlinikId);

        IList<IdentityUser> veterinerKullanicilar = await _kullaniciYoneticisi.GetUsersInRoleAsync(VeriBaslatici.RolVeteriner);
        List<VeterinerHekim> tumHekimler = await _hekimServisi.TumunuGetirAsync();

        HashSet<string> baskaHekimeBagliKullaniciIdler = tumHekimler
            .Where(h => !string.IsNullOrWhiteSpace(h.KullaniciId) && (!haricHekimId.HasValue || h.Id != haricHekimId.Value))
            .Select(h => h.KullaniciId!)
            .ToHashSet(StringComparer.Ordinal);

        model.MevcutVeterinerKullanicilar = veterinerKullanicilar
            .Where(k => !baskaHekimeBagliKullaniciIdler.Contains(k.Id))
            .OrderBy(k => k.Email ?? k.UserName)
            .Select(k => new SelectListItem
            {
                Value = k.Id,
                Text = k.Email ?? k.UserName ?? k.Id,
                Selected = string.Equals(k.Id, model.KullaniciId, StringComparison.Ordinal)
            })
            .ToList();
    }

    private static List<SelectListItem> KlinikSecenekleriniOlustur(List<Klinik> klinikler, int? seciliKlinikId)
    {
        return klinikler.Select(k => new SelectListItem
        {
            Value = k.Id.ToString(),
            Text = $"{k.Ad} ({k.AcilisSaati:HH:mm} - {k.KapanisSaati:HH:mm})",
            Selected = seciliKlinikId.HasValue && k.Id == seciliKlinikId.Value
        }).ToList();
    }

    private static void Temizle(VeterinerHekimFormViewModel model)
    {
        model.AdSoyad = model.AdSoyad?.Trim() ?? string.Empty;
        model.UzmanlikAlani = model.UzmanlikAlani?.Trim() ?? string.Empty;
        model.HesapSecimModu = string.IsNullOrWhiteSpace(model.HesapSecimModu)
            ? VeterinerHekimFormViewModel.ModYok
            : model.HesapSecimModu.Trim();
        model.KullaniciId = string.IsNullOrWhiteSpace(model.KullaniciId) ? null : model.KullaniciId.Trim();
        model.YeniVeterinerEposta = string.IsNullOrWhiteSpace(model.YeniVeterinerEposta)
            ? null
            : model.YeniVeterinerEposta.Trim();
    }

    private static string IdentityHatasiniTurkceyeCevir(IdentityError hata)
    {
        return hata.Code switch
        {
            "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten bulunmaktadır.",
            "InvalidEmail" or "InvalidUserName" => "Geçersiz bir e-posta adresi girdiniz.",
            "PasswordTooShort" => "Parola belirlenen minimum uzunluktan kısa olamaz.",
            _ => "Veteriner kullanıcı hesabı oluşturulurken beklenmeyen bir hata oluştu."
        };
    }
}
