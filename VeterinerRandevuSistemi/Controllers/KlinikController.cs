using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

[Authorize(Roles = VeriBaslatici.RolAdmin)]
public class KlinikController : Controller
{
    private readonly IKlinikServisi _klinikServisi;

    public KlinikController(IKlinikServisi klinikServisi)
    {
        ArgumentNullException.ThrowIfNull(klinikServisi);
        _klinikServisi = klinikServisi;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        return View(klinikler);
    }

    [HttpGet]
    public IActionResult Olustur()
    {
        KlinikFormViewModel model = new KlinikFormViewModel
        {
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(KlinikFormViewModel? model)
    {
        if (model == null)
        {
            TempData["HataMesaji"] = "Klinik bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Olustur));
        }

        Temizle(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Klinik yeniKlinik = new Klinik
        {
            Ad = model.Ad,
            Adres = model.Adres,
            Telefon = model.Telefon,
            AcilisSaati = model.AcilisSaati,
            KapanisSaati = model.KapanisSaati
        };

        ServisSonucu<Klinik> sonuc = await _klinikServisi.OlusturAsync(yeniKlinik);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            return View(model);
        }

        TempData["BasariMesaji"] = "Klinik başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz klinik kimliği.";
            return RedirectToAction(nameof(Index));
        }

        Klinik? klinik = await _klinikServisi.IdIleGetirAsync(id);
        if (klinik == null)
        {
            TempData["HataMesaji"] = "Düzenlenecek klinik bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        KlinikFormViewModel model = new KlinikFormViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres ?? string.Empty,
            Telefon = klinik.Telefon ?? string.Empty,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, KlinikFormViewModel? model)
    {
        if (model == null || id <= 0 || id != model.Id)
        {
            TempData["HataMesaji"] = "Geçersiz klinik güncelleme isteği.";
            return RedirectToAction(nameof(Index));
        }

        Temizle(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Klinik guncelKlinik = new Klinik
        {
            Id = model.Id,
            Ad = model.Ad,
            Adres = model.Adres,
            Telefon = model.Telefon,
            AcilisSaati = model.AcilisSaati,
            KapanisSaati = model.KapanisSaati
        };

        ServisSonucu<Klinik> sonuc = await _klinikServisi.GuncelleAsync(guncelKlinik);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            return View(model);
        }

        TempData["BasariMesaji"] = "Klinik bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz klinik kimliği.";
            return RedirectToAction(nameof(Index));
        }

        Klinik? klinik = await _klinikServisi.IdIleGetirAsync(id);
        if (klinik == null)
        {
            TempData["HataMesaji"] = "Silinecek klinik bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        return View(klinik);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz klinik kimliği.";
            return RedirectToAction(nameof(Index));
        }

        ServisSonucu sonuc = await _klinikServisi.SilAsync(id);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Klinik başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    private static void Temizle(KlinikFormViewModel model)
    {
        model.Ad = model.Ad?.Trim() ?? string.Empty;
        model.Adres = model.Adres?.Trim() ?? string.Empty;
        model.Telefon = model.Telefon?.Trim() ?? string.Empty;
    }
}
