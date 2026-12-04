using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

[Authorize(Roles = VeriBaslatici.RolAdmin)]
public class HizmetController : Controller
{
    private readonly IHizmetServisi _hizmetServisi;
    private readonly IKlinikServisi _klinikServisi;

    public HizmetController(IHizmetServisi hizmetServisi, IKlinikServisi klinikServisi)
    {
        ArgumentNullException.ThrowIfNull(hizmetServisi);
        ArgumentNullException.ThrowIfNull(klinikServisi);

        _hizmetServisi = hizmetServisi;
        _klinikServisi = klinikServisi;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? klinikId = null)
    {
        int? gecerliKlinikId = klinikId.HasValue && klinikId.Value > 0 ? klinikId : null;

        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        List<Hizmet> hizmetler = await _hizmetServisi.TumunuGetirAsync(gecerliKlinikId);

        HizmetListeViewModel model = new HizmetListeViewModel
        {
            SeciliKlinikId = gecerliKlinikId,
            Klinikler = KlinikSecenekleriniOlustur(klinikler, gecerliKlinikId),
            Hizmetler = hizmetler
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        if (klinikler.Count == 0)
        {
            TempData["UyariMesaji"] = "Hizmet ekleyebilmek için önce en az bir klinik oluşturmalısınız.";
            return RedirectToAction("Index", "Klinik");
        }

        HizmetFormViewModel model = new HizmetFormViewModel
        {
            SureDakika = 30,
            Klinikler = KlinikSecenekleriniOlustur(klinikler, null)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(HizmetFormViewModel? model)
    {
        if (model == null)
        {
            TempData["HataMesaji"] = "Hizmet bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Olustur));
        }

        Temizle(model);

        if (model.SureDakika <= 0 || model.SureDakika > 480)
        {
            ModelState.AddModelError(nameof(model.SureDakika), "Hizmet süresi 1 ile 480 dakika arasında olmalıdır.");
        }

        if (model.Ucret <= 0)
        {
            ModelState.AddModelError(nameof(model.Ucret), "Hizmet ücreti 0'dan büyük olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            await KlinikleriDoldurAsync(model);
            return View(model);
        }

        Hizmet yeniHizmet = new Hizmet
        {
            KlinikId = model.KlinikId,
            Ad = model.Ad,
            Aciklama = model.Aciklama,
            SureDakika = model.SureDakika,
            Ucret = model.Ucret
        };

        ServisSonucu<Hizmet> sonuc = await _hizmetServisi.OlusturAsync(yeniHizmet);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await KlinikleriDoldurAsync(model);
            return View(model);
        }

        TempData["BasariMesaji"] = "Hizmet başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz hizmet kimliği.";
            return RedirectToAction(nameof(Index));
        }

        Hizmet? hizmet = await _hizmetServisi.IdIleGetirAsync(id);
        if (hizmet == null)
        {
            TempData["HataMesaji"] = "Düzenlenecek hizmet bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        HizmetFormViewModel model = new HizmetFormViewModel
        {
            Id = hizmet.Id,
            KlinikId = hizmet.KlinikId,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret
        };

        await KlinikleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetFormViewModel? model)
    {
        if (model == null || id <= 0 || id != model.Id)
        {
            TempData["HataMesaji"] = "Geçersiz hizmet güncelleme isteği.";
            return RedirectToAction(nameof(Index));
        }

        Temizle(model);

        if (model.SureDakika <= 0 || model.SureDakika > 480)
        {
            ModelState.AddModelError(nameof(model.SureDakika), "Hizmet süresi 1 ile 480 dakika arasında olmalıdır.");
        }

        if (model.Ucret <= 0)
        {
            ModelState.AddModelError(nameof(model.Ucret), "Hizmet ücreti 0'dan büyük olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            await KlinikleriDoldurAsync(model);
            return View(model);
        }

        Hizmet guncelHizmet = new Hizmet
        {
            Id = model.Id,
            KlinikId = model.KlinikId,
            Ad = model.Ad,
            Aciklama = model.Aciklama,
            SureDakika = model.SureDakika,
            Ucret = model.Ucret
        };

        ServisSonucu<Hizmet> sonuc = await _hizmetServisi.GuncelleAsync(guncelHizmet);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await KlinikleriDoldurAsync(model);
            return View(model);
        }

        TempData["BasariMesaji"] = "Hizmet bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz hizmet kimliği.";
            return RedirectToAction(nameof(Index));
        }

        Hizmet? hizmet = await _hizmetServisi.IdIleGetirAsync(id);
        if (hizmet == null)
        {
            TempData["HataMesaji"] = "Silinecek hizmet bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        return View(hizmet);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz hizmet kimliği.";
            return RedirectToAction(nameof(Index));
        }

        ServisSonucu sonuc = await _hizmetServisi.SilAsync(id);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Hizmet başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikleriDoldurAsync(HizmetFormViewModel model)
    {
        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        model.Klinikler = KlinikSecenekleriniOlustur(klinikler, model.KlinikId);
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

    private static void Temizle(HizmetFormViewModel model)
    {
        model.Ad = model.Ad?.Trim() ?? string.Empty;
        model.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
    }
}
