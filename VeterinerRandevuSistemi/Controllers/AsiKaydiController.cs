using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

[Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolUye}")]
public class AsiKaydiController : Controller
{
    private readonly IAsiKaydiServisi _asiKaydiServisi;
    private readonly IEvcilHayvanServisi _evcilHayvanServisi;

    public AsiKaydiController(
        IAsiKaydiServisi asiKaydiServisi,
        IEvcilHayvanServisi evcilHayvanServisi)
    {
        ArgumentNullException.ThrowIfNull(asiKaydiServisi);
        ArgumentNullException.ThrowIfNull(evcilHayvanServisi);

        _asiKaydiServisi = asiKaydiServisi;
        _evcilHayvanServisi = evcilHayvanServisi;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? evcilHayvanId = null)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        bool yoneticiMi = YoneticiMi();
        List<EvcilHayvan> erisilebilirHayvanlar = await _evcilHayvanServisi.KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi);
        Dictionary<int, EvcilHayvan> hayvanHaritasi = erisilebilirHayvanlar.ToDictionary(h => h.Id);

        int? seciliHayvanId = null;
        string? seciliHayvanBaslik = null;
        List<AsiKaydi> asiKayitlari = new List<AsiKaydi>();

        if (evcilHayvanId.HasValue)
        {
            if (evcilHayvanId.Value <= 0)
            {
                TempData["HataMesaji"] = "Geçersiz evcil hayvan filtresi.";
                return RedirectToAction(nameof(Index));
            }

            if (!hayvanHaritasi.TryGetValue(evcilHayvanId.Value, out EvcilHayvan? seciliHayvan))
            {
                TempData["HataMesaji"] = "Seçilen evcil hayvan bulunamadı veya bu kayda erişim yetkiniz yok.";
                return RedirectToAction(nameof(Index));
            }

            seciliHayvanId = seciliHayvan.Id;
            seciliHayvanBaslik = HayvanEtiketiOlustur(seciliHayvan, yoneticiMi);
            asiKayitlari = await _asiKaydiServisi.HayvanaGoreGetirAsync(seciliHayvan.Id, kullaniciId, yoneticiMi);
        }
        else
        {
            foreach (EvcilHayvan hayvan in erisilebilirHayvanlar)
            {
                List<AsiKaydi> hayvanAsilari = await _asiKaydiServisi.HayvanaGoreGetirAsync(hayvan.Id, kullaniciId, yoneticiMi);
                asiKayitlari.AddRange(hayvanAsilari);
            }

            asiKayitlari = asiKayitlari
                .OrderByDescending(a => a.YapilmaTarihi)
                .ThenByDescending(a => a.Id)
                .ToList();
        }

        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        List<AsiKaydiListeSatiriViewModel> satirlar = asiKayitlari
            .Select(a => ListeSatirinaDonustur(a, bugun, yoneticiMi))
            .ToList();

        AsiKaydiListeViewModel model = new AsiKaydiListeViewModel
        {
            YoneticiMi = yoneticiMi,
            SeciliEvcilHayvanId = seciliHayvanId,
            SeciliEvcilHayvanBaslik = seciliHayvanBaslik,
            EvcilHayvanVarMi = erisilebilirHayvanlar.Count > 0,
            EvcilHayvanlar = HayvanSecenekleriniOlustur(erisilebilirHayvanlar, seciliHayvanId, yoneticiMi),
            AsiKayitlari = satirlar
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur(int? evcilHayvanId = null)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        bool yoneticiMi = YoneticiMi();
        List<EvcilHayvan> erisilebilirHayvanlar = await _evcilHayvanServisi.KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi);

        if (erisilebilirHayvanlar.Count == 0)
        {
            if (!yoneticiMi)
            {
                TempData["UyariMesaji"] = "Aşı kaydı ekleyebilmek için önce bir evcil hayvan kaydı oluşturmalısınız.";
                return RedirectToAction("Olustur", "EvcilHayvan");
            }

            TempData["UyariMesaji"] = "Sistemde kayıtlı evcil hayvan bulunmadığı için aşı kaydı oluşturulamıyor.";
            return RedirectToAction(nameof(Index));
        }

        int seciliHayvanId = 0;
        if (evcilHayvanId.HasValue)
        {
            if (evcilHayvanId.Value <= 0 || !erisilebilirHayvanlar.Any(h => h.Id == evcilHayvanId.Value))
            {
                TempData["HataMesaji"] = "Seçilen evcil hayvan bulunamadı veya bu hayvan için aşı kaydı ekleme yetkiniz yok.";
                return RedirectToAction(nameof(Index));
            }

            seciliHayvanId = evcilHayvanId.Value;
        }

        AsiKaydiFormViewModel model = new AsiKaydiFormViewModel
        {
            EvcilHayvanId = seciliHayvanId,
            YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today),
            EvcilHayvanlar = HayvanSecenekleriniOlustur(erisilebilirHayvanlar, seciliHayvanId > 0 ? seciliHayvanId : null, yoneticiMi)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(AsiKaydiFormViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null)
        {
            TempData["HataMesaji"] = "Aşı kaydı bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Olustur));
        }

        bool yoneticiMi = YoneticiMi();
        TemizleVeEkKontrolEt(model);

        if (model.EvcilHayvanId > 0)
        {
            EvcilHayvan? hedefHayvan = await _evcilHayvanServisi.IdIleGetirAsync(model.EvcilHayvanId, kullaniciId, yoneticiMi);
            if (hedefHayvan == null)
            {
                ModelState.AddModelError(
                    nameof(model.EvcilHayvanId),
                    "Seçilen evcil hayvan bulunamadı veya bu hayvan için aşı kaydı ekleme yetkiniz yok.");
            }
        }

        if (!ModelState.IsValid)
        {
            await HayvanSecenekleriniDoldurAsync(model, kullaniciId, yoneticiMi);
            return View(model);
        }

        AsiKaydi yeniKayit = new AsiKaydi
        {
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi,
            YapilmaTarihi = model.YapilmaTarihi,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Notlar = model.Notlar
        };

        ServisSonucu<AsiKaydi> sonuc = await _asiKaydiServisi.OlusturAsync(yeniKayit, kullaniciId, yoneticiMi);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await HayvanSecenekleriniDoldurAsync(model, kullaniciId, yoneticiMi);
            return View(model);
        }

        TempData["BasariMesaji"] = "Aşı kaydı başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = model.EvcilHayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz aşı kaydı kimliği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        AsiKaydi? mevcut = await _asiKaydiServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Aşı kaydı bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        AsiKaydiFormViewModel model = new AsiKaydiFormViewModel
        {
            Id = mevcut.Id,
            EvcilHayvanId = mevcut.EvcilHayvanId,
            AsiAdi = mevcut.AsiAdi,
            YapilmaTarihi = mevcut.YapilmaTarihi,
            SonrakiDozTarihi = mevcut.SonrakiDozTarihi,
            Notlar = mevcut.Notlar
        };

        await HayvanSecenekleriniDoldurAsync(model, kullaniciId, yoneticiMi);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null || id <= 0 || id != model.Id)
        {
            TempData["HataMesaji"] = "Geçersiz aşı kaydı güncelleme isteği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        AsiKaydi? mevcut = await _asiKaydiServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Aşı kaydı bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        TemizleVeEkKontrolEt(model);

        if (model.EvcilHayvanId > 0)
        {
            EvcilHayvan? hedefHayvan = await _evcilHayvanServisi.IdIleGetirAsync(model.EvcilHayvanId, kullaniciId, yoneticiMi);
            if (hedefHayvan == null)
            {
                ModelState.AddModelError(
                    nameof(model.EvcilHayvanId),
                    "Seçilen evcil hayvan bulunamadı veya bu hayvan için işlem yapma yetkiniz yok.");
            }
        }

        if (!ModelState.IsValid)
        {
            await HayvanSecenekleriniDoldurAsync(model, kullaniciId, yoneticiMi);
            return View(model);
        }

        AsiKaydi guncelKayit = new AsiKaydi
        {
            Id = mevcut.Id,
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi,
            YapilmaTarihi = model.YapilmaTarihi,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Notlar = model.Notlar
        };

        ServisSonucu<AsiKaydi> sonuc = await _asiKaydiServisi.GuncelleAsync(guncelKayit, kullaniciId, yoneticiMi);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await HayvanSecenekleriniDoldurAsync(model, kullaniciId, yoneticiMi);
            return View(model);
        }

        TempData["BasariMesaji"] = "Aşı kaydı başarıyla güncellendi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = model.EvcilHayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz aşı kaydı kimliği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        AsiKaydi? mevcut = await _asiKaydiServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Aşı kaydı bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        return View(ListeSatirinaDonustur(mevcut, bugun, yoneticiMi));
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz aşı kaydı kimliği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        AsiKaydi? mevcut = await _asiKaydiServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Aşı kaydı bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        ServisSonucu sonuc = await _asiKaydiServisi.SilAsync(id, kullaniciId, yoneticiMi);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Aşı kaydı başarıyla silindi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = mevcut.EvcilHayvanId });
    }

    private string? OturumKullaniciKimliginiAl()
    {
        string? kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrWhiteSpace(kullaniciId) ? null : kullaniciId.Trim();
    }

    private bool YoneticiMi()
    {
        return User.IsInRole(VeriBaslatici.RolAdmin);
    }

    private void TemizleVeEkKontrolEt(AsiKaydiFormViewModel model)
    {
        model.AsiAdi = model.AsiAdi?.Trim() ?? string.Empty;
        model.Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim();

        if (!AlandaHataVarMi(nameof(model.AsiAdi)))
        {
            if (string.IsNullOrWhiteSpace(model.AsiAdi))
            {
                ModelState.AddModelError(nameof(model.AsiAdi), "Aşı adı boş bırakılamaz.");
            }
            else if (model.AsiAdi.Length < 2 || model.AsiAdi.Length > 120)
            {
                ModelState.AddModelError(nameof(model.AsiAdi), "Aşı adı boşluklar hariç en az 2, en fazla 120 karakter olmalıdır.");
            }
        }

        if (!AlandaHataVarMi(nameof(model.Notlar)) && model.Notlar != null && model.Notlar.Length > 500)
        {
            ModelState.AddModelError(nameof(model.Notlar), "Notlar en fazla 500 karakter olabilir.");
        }

        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        if (!AlandaHataVarMi(nameof(model.YapilmaTarihi)))
        {
            if (model.YapilmaTarihi < AsiKaydiFormViewModel.EnEskiGecerliTarih)
            {
                ModelState.AddModelError(nameof(model.YapilmaTarihi), "Yapılma tarihi 01.01.1900 tarihinden önce olamaz.");
            }
            else if (model.YapilmaTarihi > bugun)
            {
                ModelState.AddModelError(nameof(model.YapilmaTarihi), "Yapılma tarihi bugünden ileri bir tarih olamaz.");
            }
        }

        if (!AlandaHataVarMi(nameof(model.SonrakiDozTarihi)) && model.SonrakiDozTarihi.HasValue)
        {
            if (model.SonrakiDozTarihi.Value < model.YapilmaTarihi)
            {
                ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz tarihi, yapılma tarihinden önce olamaz.");
            }
            else if (model.SonrakiDozTarihi.Value > bugun.AddYears(20))
            {
                ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz tarihi en fazla 20 yıl sonrası olabilir.");
            }
        }
    }

    private bool AlandaHataVarMi(string alanAdi)
    {
        return ModelState.TryGetValue(alanAdi, out Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateEntry? giris)
            && giris.Errors.Count > 0;
    }

    private async Task HayvanSecenekleriniDoldurAsync(AsiKaydiFormViewModel model, string kullaniciId, bool yoneticiMi)
    {
        List<EvcilHayvan> hayvanlar = await _evcilHayvanServisi.KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi);
        model.EvcilHayvanlar = HayvanSecenekleriniOlustur(hayvanlar, model.EvcilHayvanId > 0 ? model.EvcilHayvanId : null, yoneticiMi);
    }

    private static List<SelectListItem> HayvanSecenekleriniOlustur(
        List<EvcilHayvan> hayvanlar,
        int? seciliHayvanId,
        bool yoneticiMi)
    {
        return hayvanlar.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(),
            Text = HayvanEtiketiOlustur(h, yoneticiMi),
            Selected = seciliHayvanId.HasValue && h.Id == seciliHayvanId.Value
        }).ToList();
    }

    private static string HayvanEtiketiOlustur(EvcilHayvan hayvan, bool yoneticiMi)
    {
        string irkMetni = string.IsNullOrWhiteSpace(hayvan.Irk) ? "-" : hayvan.Irk;
        if (!yoneticiMi)
        {
            return $"{hayvan.Ad} ({hayvan.Tur} / {irkMetni})";
        }

        string sahipKodu = SahipKisaKoduOlustur(hayvan.SahipKullaniciId);
        return $"{hayvan.Ad} ({hayvan.Tur} / {irkMetni}) - Kayıt #{hayvan.Id} | Sahip: {sahipKodu}";
    }

    private static string SahipKisaKoduOlustur(string? sahipKullaniciId)
    {
        if (string.IsNullOrWhiteSpace(sahipKullaniciId))
        {
            return "-";
        }

        string temiz = sahipKullaniciId.Trim();
        return temiz.Length <= 8 ? temiz : temiz[..8];
    }

    private static AsiKaydiListeSatiriViewModel ListeSatirinaDonustur(AsiKaydi kayit, DateOnly bugun, bool yoneticiMi)
    {
        string dozEtiketi;
        string dozRozetSinifi;

        if (!kayit.SonrakiDozTarihi.HasValue)
        {
            dozEtiketi = "Planlanmadı";
            dozRozetSinifi = "bg-secondary-subtle text-secondary border";
        }
        else if (kayit.SonrakiDozTarihi.Value < bugun)
        {
            dozEtiketi = "Geçmiş";
            dozRozetSinifi = "bg-danger-subtle text-danger border border-danger-subtle";
        }
        else
        {
            dozEtiketi = "Yaklaşan";
            dozRozetSinifi = "bg-warning-subtle text-dark border border-warning-subtle";
        }

        string turIrk = kayit.EvcilHayvan == null
            ? "-"
            : string.IsNullOrWhiteSpace(kayit.EvcilHayvan.Irk)
                ? kayit.EvcilHayvan.Tur
                : $"{kayit.EvcilHayvan.Tur} / {kayit.EvcilHayvan.Irk}";

        return new AsiKaydiListeSatiriViewModel
        {
            Id = kayit.Id,
            EvcilHayvanId = kayit.EvcilHayvanId,
            EvcilHayvanAd = kayit.EvcilHayvan?.Ad ?? "-",
            EvcilHayvanTurIrk = turIrk,
            SahipKisaKodu = yoneticiMi ? SahipKisaKoduOlustur(kayit.EvcilHayvan?.SahipKullaniciId) : null,
            AsiAdi = kayit.AsiAdi,
            YapilmaTarihi = kayit.YapilmaTarihi,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            Notlar = kayit.Notlar,
            DozDurumEtiketi = dozEtiketi,
            DozDurumRozetSinifi = dozRozetSinifi
        };
    }
}
