using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Servisler;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

[Authorize(Roles = VeriBaslatici.RolUye + "," + VeriBaslatici.RolAdmin)]
public class AsistanController : Controller
{
    private readonly IAsistanServisi _asistanServisi;

    public AsistanController(IAsistanServisi asistanServisi)
    {
        _asistanServisi = asistanServisi
            ?? throw new ArgumentNullException(nameof(asistanServisi));
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? komut = null, CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await _asistanServisi.SayfaHazirlaAsync(komut, iptalBelirteci);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sorgula(
        string? soru,
        string? hizliKomut,
        CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await _asistanServisi.SorgulaAsync(soru, hizliKomut, iptalBelirteci);
        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    public async Task<IActionResult> RandevuOnizle(
        [Bind(Prefix = "RandevuOnayFormu")] AsistanRandevuOnayViewModel form,
        CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await _asistanServisi.RandevuOnizleAsync(form, iptalBelirteci);
        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    public async Task<IActionResult> RandevuOnayla(
        [Bind(Prefix = "RandevuOnayFormu")] AsistanRandevuOnayViewModel form,
        CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await _asistanServisi.RandevuOnaylaVeOlusturAsync(form, iptalBelirteci);
        if (model.Yanit?.Basarili == true && model.Yanit.OlusturulanRandevu != null)
        {
            TempData["BasariMesaji"] = model.Yanit.OzetMesaj;
        }

        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<IActionResult> RandevuDurumOnizle(
        [Bind(Prefix = "RandevuDurumFormu")] AsistanRandevuDurumOnayViewModel form,
        CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await _asistanServisi.RandevuDurumOnizleAsync(form, iptalBelirteci);
        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<IActionResult> RandevuDurumOnayla(
        [Bind(Prefix = "RandevuDurumFormu")] AsistanRandevuDurumOnayViewModel form,
        CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await _asistanServisi.RandevuDurumOnaylaAsync(form, iptalBelirteci);
        if (model.Yanit?.Basarili == true && model.Yanit.GuncellenenRandevu != null)
        {
            TempData["BasariMesaji"] = model.Yanit.OzetMesaj;
        }

        return View("Index", model);
    }
}
