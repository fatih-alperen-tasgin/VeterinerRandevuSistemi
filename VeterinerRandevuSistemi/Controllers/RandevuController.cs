using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

[Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner},{VeriBaslatici.RolUye}")]
public class RandevuController : Controller
{
    private static readonly string[] GecerliDurumlar =
    [
        RandevuServisi.DurumBekliyor,
        RandevuServisi.DurumOnaylandi,
        RandevuServisi.DurumReddedildi,
        RandevuServisi.DurumTamamlandi,
        RandevuServisi.DurumIptalEdildi
    ];

    private readonly IRandevuServisi _randevuServisi;
    private readonly IEvcilHayvanServisi _evcilHayvanServisi;
    private readonly IKlinikServisi _klinikServisi;
    private readonly IHizmetServisi _hizmetServisi;
    private readonly IVeterinerHekimServisi _veterinerHekimServisi;

    public RandevuController(
        IRandevuServisi randevuServisi,
        IEvcilHayvanServisi evcilHayvanServisi,
        IKlinikServisi klinikServisi,
        IHizmetServisi hizmetServisi,
        IVeterinerHekimServisi veterinerHekimServisi)
    {
        ArgumentNullException.ThrowIfNull(randevuServisi);
        ArgumentNullException.ThrowIfNull(evcilHayvanServisi);
        ArgumentNullException.ThrowIfNull(klinikServisi);
        ArgumentNullException.ThrowIfNull(hizmetServisi);
        ArgumentNullException.ThrowIfNull(veterinerHekimServisi);

        _randevuServisi = randevuServisi;
        _evcilHayvanServisi = evcilHayvanServisi;
        _klinikServisi = klinikServisi;
        _hizmetServisi = hizmetServisi;
        _veterinerHekimServisi = veterinerHekimServisi;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? durum = null, int? klinikId = null, int? hekimId = null)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        bool yoneticiMi = YoneticiMi();
        bool veterinerMi = VeterinerMi();
        bool uyeMi = UyeMi();

        bool veterinerProfiliBagliMi = true;
        if (veterinerMi)
        {
            VeterinerHekim? bagliHekim = await _veterinerHekimServisi.KullaniciIdIleGetirAsync(kullaniciId);
            veterinerProfiliBagliMi = bagliHekim != null;
        }

        string? temizDurum = string.IsNullOrWhiteSpace(durum) ? null : durum.Trim();
        if (temizDurum != null && !GecerliDurumlar.Contains(temizDurum))
        {
            TempData["UyariMesaji"] = "Geçersiz durum filtresi sıfırlandı.";
            return RedirectToAction(nameof(Index));
        }

        bool klinikVeHekimFiltresiAcikMi = !veterinerMi;
        List<Klinik> klinikler = new List<Klinik>();
        List<VeterinerHekim> hekimler = new List<VeterinerHekim>();
        int? gecerliKlinikId = null;
        int? gecerliHekimId = null;

        // RolVeteriner yalnizca kendi randevularini gordugu icin klinikId ve hekimId sorgu parametreleri sunucu tarafinda yoksayilir.
        if (klinikVeHekimFiltresiAcikMi)
        {
            klinikler = await _klinikServisi.TumunuGetirAsync() ?? new List<Klinik>();
            gecerliKlinikId = klinikId.HasValue &&
                              klinikId.Value > 0 &&
                              klinikler.Any(k => k.Id == klinikId.Value)
                ? klinikId.Value
                : null;

            // Klinik secildiginde hekim listesi yalnizca o klinige ait hekimlerle sinirlanir; baska klinige ait hekimId otomatik bosaltilir.
            hekimler = await _veterinerHekimServisi.TumunuGetirAsync(gecerliKlinikId) ?? new List<VeterinerHekim>();
            gecerliHekimId = hekimId.HasValue &&
                             hekimId.Value > 0 &&
                             hekimler.Any(h => h.Id == hekimId.Value)
                ? hekimId.Value
                : null;
        }

        List<Randevu> randevular = await _randevuServisi.KullaniciyaGoreGetirAsync(
            kullaniciId,
            yoneticiMi,
            veterinerMi,
            temizDurum,
            gecerliKlinikId,
            gecerliHekimId);

        RandevuListeViewModel model = new RandevuListeViewModel
        {
            YoneticiMi = yoneticiMi,
            VeterinerMi = veterinerMi,
            UyeMi = uyeMi,
            VeterinerProfiliBagliMi = veterinerProfiliBagliMi,
            SeciliDurum = temizDurum,
            SeciliKlinikId = gecerliKlinikId,
            SeciliHekimId = gecerliHekimId,
            DurumSecenekleri = DurumSecenekleriniOlustur(temizDurum),
            KlinikSecenekleri = KlinikSecenekleriniOlustur(klinikler, gecerliKlinikId),
            HekimSecenekleri = HekimSecenekleriniOlustur(hekimler, gecerliHekimId),
            Randevular = randevular
                .Select(r => ListeSatirinaDonustur(r, yoneticiMi, veterinerMi, uyeMi))
                .ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz randevu kimliği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        bool veterinerMi = VeterinerMi();
        bool uyeMi = UyeMi();

        Randevu? randevu = await _randevuServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi, veterinerMi);
        if (randevu == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        RandevuDetayViewModel model = DetayModeliOlustur(randevu, yoneticiMi, veterinerMi, uyeMi, null);
        return View(model);
    }

    [HttpGet]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    public async Task<IActionResult> Olustur(int? klinikId = null)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        List<EvcilHayvan> hayvanlar = await _evcilHayvanServisi.KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi: false);
        if (hayvanlar.Count == 0)
        {
            TempData["UyariMesaji"] = "Randevu oluşturabilmek için önce bir evcil hayvan kaydı eklemelisiniz.";
            return RedirectToAction("Olustur", "EvcilHayvan");
        }

        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        if (klinikler.Count == 0)
        {
            TempData["UyariMesaji"] = "Sistemde kayıtlı klinik bulunmadığı için şu anda randevu oluşturulamıyor.";
            return RedirectToAction(nameof(Index));
        }

        int seciliKlinikId = klinikId.HasValue && klinikler.Any(k => k.Id == klinikId.Value)
            ? klinikId.Value
            : klinikler[0].Id;

        RandevuOlusturViewModel model = new RandevuOlusturViewModel
        {
            KlinikId = seciliKlinikId,
            RandevuTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            RandevuSaati = new TimeOnly(9, 0)
        };

        await OlusturSecenekleriniDoldurAsync(model, kullaniciId);
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuOlusturViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null)
        {
            TempData["HataMesaji"] = "Randevu bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Olustur));
        }

        RandevuTarihSaatKontrolEt(model.RandevuTarihi, model.RandevuSaati, nameof(model.RandevuTarihi), nameof(model.RandevuSaati));
        await EvcilHayvanSahipliginiKontrolEtAsync(model.EvcilHayvanId, kullaniciId, nameof(model.EvcilHayvanId));
        await KlinikHizmetHekimUyumunuKontrolEtAsync(
            model.KlinikId,
            model.HizmetId,
            model.VeterinerHekimId,
            nameof(model.KlinikId),
            nameof(model.HizmetId),
            nameof(model.VeterinerHekimId));

        if (!ModelState.IsValid)
        {
            await OlusturSecenekleriniDoldurAsync(model, kullaniciId);
            return View(model);
        }

        DateTime randevuZamani = model.RandevuTarihi.ToDateTime(model.RandevuSaati);
        ServisSonucu<Randevu> sonuc = await _randevuServisi.OlusturAsync(
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerHekimId,
            randevuZamani,
            kullaniciId,
            yoneticiMi: false);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await OlusturSecenekleriniDoldurAsync(model, kullaniciId);
            return View(model);
        }

        TempData["BasariMesaji"] = "Randevunuz 'Bekliyor' durumunda başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    public async Task<IActionResult> Duzenle(int id)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz randevu kimliği.";
            return RedirectToAction(nameof(Index));
        }

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi: false, veterinerMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kaydı düzenleme yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        if (mevcut.Durum != RandevuServisi.DurumBekliyor)
        {
            TempData["HataMesaji"] = "Yalnızca 'Bekliyor' durumundaki randevular doğrudan düzenlenebilir.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        RandevuDuzenleViewModel model = new RandevuDuzenleViewModel
        {
            Id = mevcut.Id,
            EvcilHayvanId = mevcut.EvcilHayvanId,
            KlinikId = mevcut.KlinikId,
            HizmetId = mevcut.HizmetId,
            VeterinerHekimId = mevcut.VeterinerHekimId,
            RandevuTarihi = DateOnly.FromDateTime(mevcut.BaslangicZamani),
            RandevuSaati = TimeOnly.FromDateTime(mevcut.BaslangicZamani)
        };

        await OlusturSecenekleriniDoldurAsync(model, kullaniciId);
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuDuzenleViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null || id <= 0 || id != model.Id)
        {
            TempData["HataMesaji"] = "Geçersiz randevu güncelleme isteği.";
            return RedirectToAction(nameof(Index));
        }

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi: false, veterinerMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kaydı düzenleme yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        if (mevcut.Durum != RandevuServisi.DurumBekliyor)
        {
            TempData["HataMesaji"] = "Yalnızca 'Bekliyor' durumundaki randevular doğrudan düzenlenebilir.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        RandevuTarihSaatKontrolEt(model.RandevuTarihi, model.RandevuSaati, nameof(model.RandevuTarihi), nameof(model.RandevuSaati));
        await EvcilHayvanSahipliginiKontrolEtAsync(model.EvcilHayvanId, kullaniciId, nameof(model.EvcilHayvanId));
        await KlinikHizmetHekimUyumunuKontrolEtAsync(
            model.KlinikId,
            model.HizmetId,
            model.VeterinerHekimId,
            nameof(model.KlinikId),
            nameof(model.HizmetId),
            nameof(model.VeterinerHekimId));

        if (!ModelState.IsValid)
        {
            await OlusturSecenekleriniDoldurAsync(model, kullaniciId);
            return View(model);
        }

        DateTime randevuZamani = model.RandevuTarihi.ToDateTime(model.RandevuSaati);
        ServisSonucu<Randevu> sonuc = await _randevuServisi.BekleyenRandevuDuzenleAsync(
            mevcut.Id,
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerHekimId,
            randevuZamani,
            kullaniciId);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await OlusturSecenekleriniDoldurAsync(model, kullaniciId);
            return View(model);
        }

        TempData["BasariMesaji"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
    }

    [HttpGet]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    public async Task<IActionResult> DegisiklikTalebi(int id)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz randevu kimliği.";
            return RedirectToAction(nameof(Index));
        }

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi: false, veterinerMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kayıt için değişiklik talebi oluşturma yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        if (mevcut.Durum != RandevuServisi.DurumOnaylandi)
        {
            TempData["HataMesaji"] = "Yalnızca onaylanmış randevular için değişiklik talebi oluşturulabilir.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        if (mevcut.DegisiklikTalepDurumu == RandevuServisi.TalepDurumBekliyor)
        {
            TempData["UyariMesaji"] = "Bu randevu için zaten onay bekleyen bir değişiklik talebi bulunmaktadır.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        DateTime varsayilanZaman = mevcut.BaslangicZamani > DateTime.Now
            ? mevcut.BaslangicZamani
            : DateTime.Today.AddDays(1).AddHours(9);

        RandevuDegisiklikTalebiViewModel model = new RandevuDegisiklikTalebiViewModel
        {
            RandevuId = mevcut.Id,
            KlinikId = mevcut.KlinikId,
            TalepEdilenHizmetId = mevcut.HizmetId,
            TalepEdilenVeterinerHekimId = mevcut.VeterinerHekimId,
            TalepEdilenTarih = DateOnly.FromDateTime(varsayilanZaman),
            TalepEdilenSaat = TimeOnly.FromDateTime(varsayilanZaman)
        };

        MevcutRandevuOzetiniDoldur(model, mevcut);
        await DegisiklikTalebiSecenekleriniDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DegisiklikTalebi(int id, RandevuDegisiklikTalebiViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null || id <= 0 || id != model.RandevuId)
        {
            TempData["HataMesaji"] = "Geçersiz değişiklik talebi isteği.";
            return RedirectToAction(nameof(Index));
        }

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi: false, veterinerMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kayıt için değişiklik talebi oluşturma yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        if (mevcut.Durum != RandevuServisi.DurumOnaylandi)
        {
            TempData["HataMesaji"] = "Yalnızca onaylanmış randevular için değişiklik talebi oluşturulabilir.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        if (mevcut.DegisiklikTalepDurumu == RandevuServisi.TalepDurumBekliyor)
        {
            TempData["UyariMesaji"] = "Bu randevu için zaten onay bekleyen bir değişiklik talebi bulunmaktadır.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        MevcutRandevuOzetiniDoldur(model, mevcut);

        model.DegisiklikTalepAciklamasi = model.DegisiklikTalepAciklamasi?.Trim() ?? string.Empty;
        if (!AlandaHataVarMi(nameof(model.DegisiklikTalepAciklamasi)))
        {
            if (string.IsNullOrWhiteSpace(model.DegisiklikTalepAciklamasi))
            {
                ModelState.AddModelError(
                    nameof(model.DegisiklikTalepAciklamasi),
                    "Değişiklik talebi açıklaması boş bırakılamaz.");
            }
            else if (model.DegisiklikTalepAciklamasi.Length < RandevuServisi.TalepAciklamaEnAzUzunluk
                     || model.DegisiklikTalepAciklamasi.Length > RandevuServisi.TalepAciklamaEnCokUzunluk)
            {
                ModelState.AddModelError(
                    nameof(model.DegisiklikTalepAciklamasi),
                    $"Değişiklik talebi açıklaması boşluklar hariç en az {RandevuServisi.TalepAciklamaEnAzUzunluk}, en fazla {RandevuServisi.TalepAciklamaEnCokUzunluk} karakter olmalıdır.");
            }
        }

        RandevuTarihSaatKontrolEt(
            model.TalepEdilenTarih,
            model.TalepEdilenSaat,
            nameof(model.TalepEdilenTarih),
            nameof(model.TalepEdilenSaat));

        await KlinikHizmetHekimUyumunuKontrolEtAsync(
            model.KlinikId,
            model.TalepEdilenHizmetId,
            model.TalepEdilenVeterinerHekimId,
            nameof(model.KlinikId),
            nameof(model.TalepEdilenHizmetId),
            nameof(model.TalepEdilenVeterinerHekimId));

        if (!ModelState.IsValid)
        {
            await DegisiklikTalebiSecenekleriniDoldurAsync(model);
            return View(model);
        }

        DateTime talepZamani = model.TalepEdilenTarih.ToDateTime(model.TalepEdilenSaat);
        ServisSonucu<Randevu> sonuc = await _randevuServisi.DegisiklikTalebiOlusturAsync(
            mevcut.Id,
            model.TalepEdilenHizmetId,
            model.TalepEdilenVeterinerHekimId,
            talepZamani,
            model.DegisiklikTalepAciklamasi,
            kullaniciId);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await DegisiklikTalebiSecenekleriniDoldurAsync(model);
            return View(model);
        }

        TempData["BasariMesaji"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
    }

    [HttpPost]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DegisiklikTalebiOnayla(int randevuId)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (randevuId <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz randevu kimliği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        bool veterinerMi = VeterinerMi();

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(randevuId, kullaniciId, yoneticiMi, veterinerMi);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu talebi onaylama yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        ServisSonucu<Randevu> sonuc = await _randevuServisi.DegisiklikTalebiniOnaylaAsync(
            mevcut.Id,
            kullaniciId,
            yoneticiMi);

        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        TempData["BasariMesaji"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
    }

    [HttpPost]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DegisiklikTalebiReddet(int randevuId)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (randevuId <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz randevu kimliği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        bool veterinerMi = VeterinerMi();

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(randevuId, kullaniciId, yoneticiMi, veterinerMi);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu talebi reddetme yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        ServisSonucu<Randevu> sonuc = await _randevuServisi.DegisiklikTalebiniReddetAsync(
            mevcut.Id,
            kullaniciId,
            yoneticiMi);

        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        TempData["BasariMesaji"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
    }

    [HttpGet]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    public async Task<IActionResult> KlinikSecenekleriGetir(int klinikId)
    {
        if (klinikId <= 0)
        {
            return Json(new { hizmetler = Array.Empty<object>(), hekimler = Array.Empty<object>() });
        }

        List<Hizmet> hizmetler = await _hizmetServisi.TumunuGetirAsync(klinikId);
        List<VeterinerHekim> hekimler = await _veterinerHekimServisi.TumunuGetirAsync(klinikId);

        var hizmetListesi = hizmetler.Select(h => new
        {
            id = h.Id,
            metin = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret.ToString("0.00", CultureInfo.InvariantCulture)} TL)"
        });

        var hekimListesi = hekimler.Select(h => new
        {
            id = h.Id,
            metin = $"{h.AdSoyad} ({h.CalismaBaslangic.ToString("HH:mm", CultureInfo.InvariantCulture)} - {h.CalismaBitis.ToString("HH:mm", CultureInfo.InvariantCulture)})",
            uzmanlik = h.UzmanlikAlani
        });

        return Json(new { hizmetler = hizmetListesi, hekimler = hekimListesi });
    }

    [HttpGet]
    [Authorize(Roles = VeriBaslatici.RolUye)]
    public async Task<IActionResult> UygunSaatleriGetir(int hizmetId, DateOnly tarih, int? veterinerHekimId = null)
    {
        if (hizmetId <= 0 || tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return Json(Array.Empty<object>());
        }

        List<UygunSaatBilgisi> saatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
        if (veterinerHekimId.HasValue && veterinerHekimId.Value > 0)
        {
            saatler = saatler
                .Where(s => s.VeterinerHekimId == veterinerHekimId.Value)
                .ToList();
        }

        var sonuc = saatler.Select(s => new
        {
            veterinerHekimId = s.VeterinerHekimId,
            hekimAdSoyad = s.HekimAdSoyad,
            baslangicSaati = s.BaslangicSaati.ToString("HH:mm", CultureInfo.InvariantCulture),
            bitisSaati = s.BitisSaati.ToString("HH:mm", CultureInfo.InvariantCulture)
        });

        return Json(sonuc);
    }

    [HttpPost]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumGuncelle(RandevuDurumGuncelleViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null || model.RandevuId <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz randevu durum güncelleme isteği.";
            return RedirectToAction(nameof(Index));
        }

        string temizDurum = model.YeniDurum?.Trim() ?? string.Empty;
        if (!GecerliDurumlar.Contains(temizDurum))
        {
            TempData["HataMesaji"] = "Geçersiz randevu durumu seçildi.";
            return RedirectToAction(nameof(Detay), new { id = model.RandevuId });
        }

        bool yoneticiMi = YoneticiMi();
        bool veterinerMi = VeterinerMi();

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(model.RandevuId, kullaniciId, yoneticiMi, veterinerMi);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kaydın durumunu değiştirme yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        ServisSonucu<Randevu> sonuc = await _randevuServisi.DurumGuncelleAsync(
            mevcut.Id,
            temizDurum,
            kullaniciId,
            yoneticiMi);

        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        TempData["BasariMesaji"] = $"Randevu durumu '{DurumEtiketiniAl(temizDurum)}' olarak güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
    }

    [HttpPost]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotuGuncelle(RandevuMuayeneNotuViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null || model.RandevuId <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz muayene notu isteği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        bool veterinerMi = VeterinerMi();
        bool uyeMi = UyeMi();

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(model.RandevuId, kullaniciId, yoneticiMi, veterinerMi);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kayda muayene notu ekleme yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        if (mevcut.Durum == RandevuServisi.DurumReddedildi || mevcut.Durum == RandevuServisi.DurumIptalEdildi)
        {
            TempData["HataMesaji"] = "Reddedilmiş veya iptal edilmiş randevulara muayene notu girilemez.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        model.MuayeneNotu = model.MuayeneNotu?.Trim() ?? string.Empty;
        if (!AlandaHataVarMi(nameof(model.MuayeneNotu)))
        {
            if (string.IsNullOrWhiteSpace(model.MuayeneNotu))
            {
                ModelState.AddModelError(nameof(model.MuayeneNotu), "Muayene notu boş bırakılamaz.");
            }
            else if (model.MuayeneNotu.Length < 3 || model.MuayeneNotu.Length > 1000)
            {
                ModelState.AddModelError(
                    nameof(model.MuayeneNotu),
                    "Muayene notu boşluklar hariç en az 3, en fazla 1000 karakter olmalıdır.");
            }
        }

        if (!ModelState.IsValid)
        {
            RandevuDetayViewModel detayModel = DetayModeliOlustur(mevcut, yoneticiMi, veterinerMi, uyeMi, model);
            return View(nameof(Detay), detayModel);
        }

        ServisSonucu<Randevu> sonuc = await _randevuServisi.MuayeneNotuGuncelleAsync(
            mevcut.Id,
            model.MuayeneNotu,
            kullaniciId,
            yoneticiMi);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            RandevuDetayViewModel detayModel = DetayModeliOlustur(mevcut, yoneticiMi, veterinerMi, uyeMi, model);
            return View(nameof(Detay), detayModel);
        }

        TempData["BasariMesaji"] = "Muayene notu başarıyla kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
    }

    [HttpGet]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolUye}")]
    public async Task<IActionResult> Sil(int id)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (id <= 0)
        {
            TempData["HataMesaji"] = "Geçersiz randevu kimliği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        bool uyeMi = UyeMi();

        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi, veterinerMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kaydı iptal etme/silme yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        return View(ListeSatirinaDonustur(mevcut, yoneticiMi, veterinerMi: false, uyeMi));
    }

    [HttpPost, ActionName("Sil")]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolUye}")]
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
            TempData["HataMesaji"] = "Geçersiz randevu kimliği.";
            return RedirectToAction(nameof(Index));
        }

        bool yoneticiMi = YoneticiMi();
        Randevu? mevcut = await _randevuServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi, veterinerMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Randevu bulunamadı veya bu kaydı iptal etme/silme yetkiniz yok.";
            return RedirectToAction(nameof(Index));
        }

        ServisSonucu sonuc = await _randevuServisi.SilAsync(id, kullaniciId, yoneticiMi);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Randevu başarıyla iptal edildi ve silindi.";
        return RedirectToAction(nameof(Index));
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

    private bool VeterinerMi()
    {
        return !YoneticiMi() && User.IsInRole(VeriBaslatici.RolVeteriner);
    }

    private bool UyeMi()
    {
        return !YoneticiMi() && !VeterinerMi() && User.IsInRole(VeriBaslatici.RolUye);
    }

    private bool AlandaHataVarMi(string alanAdi)
    {
        return ModelState.TryGetValue(alanAdi, out ModelStateEntry? giris) && giris.Errors.Count > 0;
    }

    private void RandevuTarihSaatKontrolEt(
        DateOnly tarih,
        TimeOnly saat,
        string tarihAlanAdi,
        string saatAlanAdi)
    {
        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        if (!AlandaHataVarMi(tarihAlanAdi))
        {
            if (tarih < bugun)
            {
                ModelState.AddModelError(tarihAlanAdi, "Geçmiş bir tarihe randevu işlemi yapılamaz.");
            }
            else if (tarih > bugun.AddYears(1))
            {
                ModelState.AddModelError(tarihAlanAdi, "En fazla 1 yıl sonrası için randevu işlemi yapılabilir.");
            }
        }

        if (!AlandaHataVarMi(tarihAlanAdi) && !AlandaHataVarMi(saatAlanAdi))
        {
            DateTime secilenZaman = tarih.ToDateTime(saat);
            if (secilenZaman <= DateTime.Now)
            {
                ModelState.AddModelError(saatAlanAdi, "Geçmiş bir tarih veya saat seçilemez.");
            }
        }
    }

    private async Task EvcilHayvanSahipliginiKontrolEtAsync(int evcilHayvanId, string kullaniciId, string alanAdi)
    {
        if (evcilHayvanId <= 0)
        {
            return;
        }

        EvcilHayvan? hayvan = await _evcilHayvanServisi.IdIleGetirAsync(evcilHayvanId, kullaniciId, yoneticiMi: false);
        if (hayvan == null)
        {
            ModelState.AddModelError(
                alanAdi,
                "Seçilen evcil hayvan bulunamadı veya bu hayvan için randevu işlemi yapma yetkiniz yok.");
        }
    }

    private async Task KlinikHizmetHekimUyumunuKontrolEtAsync(
        int klinikId,
        int hizmetId,
        int veterinerHekimId,
        string klinikAlanAdi,
        string hizmetAlanAdi,
        string hekimAlanAdi)
    {
        if (klinikId <= 0)
        {
            return;
        }

        Klinik? klinik = await _klinikServisi.IdIleGetirAsync(klinikId);
        if (klinik == null)
        {
            ModelState.AddModelError(klinikAlanAdi, "Seçilen klinik bulunamadı.");
            return;
        }

        if (hizmetId > 0)
        {
            Hizmet? hizmet = await _hizmetServisi.IdIleGetirAsync(hizmetId);
            if (hizmet == null || hizmet.KlinikId != klinikId)
            {
                ModelState.AddModelError(hizmetAlanAdi, "Seçilen hizmet seçili kliniğe ait değildir.");
            }
        }

        if (veterinerHekimId > 0)
        {
            VeterinerHekim? hekim = await _veterinerHekimServisi.IdIleGetirAsync(veterinerHekimId);
            if (hekim == null || hekim.KlinikId != klinikId)
            {
                ModelState.AddModelError(hekimAlanAdi, "Seçilen veteriner hekim seçili klinikte görev yapmamaktadır.");
            }
        }
    }

    private async Task OlusturSecenekleriniDoldurAsync(RandevuOlusturViewModel model, string kullaniciId)
    {
        List<EvcilHayvan> hayvanlar = await _evcilHayvanServisi.KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi: false);
        model.EvcilHayvanlar = hayvanlar.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(CultureInfo.InvariantCulture),
            Text = $"{h.Ad} ({h.Tur} / {(string.IsNullOrWhiteSpace(h.Irk) ? "-" : h.Irk)})",
            Selected = h.Id == model.EvcilHayvanId
        }).ToList();

        (List<SelectListItem> klinikler, List<SelectListItem> hizmetler, List<SelectListItem> hekimler, Dictionary<int, string> hekimUzmanliklari) =
            await KlinikVeBagliSecenekleriGetirAsync(model.KlinikId, model.HizmetId, model.VeterinerHekimId);

        model.Klinikler = klinikler;
        model.Hizmetler = hizmetler;
        model.VeterinerHekimler = hekimler;
        model.HekimUzmanliklari = hekimUzmanliklari;
    }

    private async Task DegisiklikTalebiSecenekleriniDoldurAsync(RandevuDegisiklikTalebiViewModel model)
    {
        (List<SelectListItem> klinikler, List<SelectListItem> hizmetler, List<SelectListItem> hekimler, Dictionary<int, string> hekimUzmanliklari) =
            await KlinikVeBagliSecenekleriGetirAsync(model.KlinikId, model.TalepEdilenHizmetId, model.TalepEdilenVeterinerHekimId);

        model.Klinikler = klinikler;
        model.Hizmetler = hizmetler;
        model.VeterinerHekimler = hekimler;
        model.HekimUzmanliklari = hekimUzmanliklari;
    }

    private async Task<(List<SelectListItem> Klinikler, List<SelectListItem> Hizmetler, List<SelectListItem> Hekimler, Dictionary<int, string> HekimUzmanliklari)>
        KlinikVeBagliSecenekleriGetirAsync(int seciliKlinikId, int seciliHizmetId, int seciliHekimId)
    {
        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();
        List<SelectListItem> klinikSecenekleri = klinikler.Select(k => new SelectListItem
        {
            Value = k.Id.ToString(CultureInfo.InvariantCulture),
            Text = $"{k.Ad} ({k.AcilisSaati.ToString("HH:mm", CultureInfo.InvariantCulture)} - {k.KapanisSaati.ToString("HH:mm", CultureInfo.InvariantCulture)})",
            Selected = k.Id == seciliKlinikId
        }).ToList();

        int? aktifKlinikId = seciliKlinikId > 0 && klinikler.Any(k => k.Id == seciliKlinikId)
            ? seciliKlinikId
            : klinikler.FirstOrDefault()?.Id;

        if (!aktifKlinikId.HasValue)
        {
            return (klinikSecenekleri, new List<SelectListItem>(), new List<SelectListItem>(), new Dictionary<int, string>());
        }

        List<Hizmet> hizmetler = await _hizmetServisi.TumunuGetirAsync(aktifKlinikId.Value);
        List<VeterinerHekim> hekimler = await _veterinerHekimServisi.TumunuGetirAsync(aktifKlinikId.Value);

        List<SelectListItem> hizmetSecenekleri = hizmetler.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(CultureInfo.InvariantCulture),
            Text = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret.ToString("0.00", CultureInfo.InvariantCulture)} TL)",
            Selected = h.Id == seciliHizmetId
        }).ToList();

        List<SelectListItem> hekimSecenekleri = hekimler.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(CultureInfo.InvariantCulture),
            Text = $"{h.AdSoyad} ({h.CalismaBaslangic.ToString("HH:mm", CultureInfo.InvariantCulture)} - {h.CalismaBitis.ToString("HH:mm", CultureInfo.InvariantCulture)})",
            Selected = h.Id == seciliHekimId
        }).ToList();

        Dictionary<int, string> hekimUzmanliklari = hekimler
            .Where(h => !string.IsNullOrWhiteSpace(h.UzmanlikAlani))
            .ToDictionary(h => h.Id, h => h.UzmanlikAlani.Trim());

        return (klinikSecenekleri, hizmetSecenekleri, hekimSecenekleri, hekimUzmanliklari);
    }

    private static void MevcutRandevuOzetiniDoldur(RandevuDegisiklikTalebiViewModel model, Randevu mevcut)
    {
        model.MevcutEvcilHayvanAd = mevcut.EvcilHayvan?.Ad ?? "-";
        model.MevcutKlinikAd = mevcut.Klinik?.Ad ?? "-";
        model.MevcutHizmetAd = mevcut.Hizmet?.Ad ?? "-";
        model.MevcutVeterinerHekimAd = mevcut.VeterinerHekim?.AdSoyad ?? "-";
        model.MevcutBaslangicZamani = mevcut.BaslangicZamani;
        model.MevcutBitisZamani = mevcut.BitisZamani;
    }

    private static RandevuDetayViewModel DetayModeliOlustur(
        Randevu randevu,
        bool yoneticiMi,
        bool veterinerMi,
        bool uyeMi,
        RandevuMuayeneNotuViewModel? mevcutForm)
    {
        bool durumGuncellenebilir = yoneticiMi || veterinerMi;
        bool muayeneNotuGirilebilir = (yoneticiMi || veterinerMi)
            && randevu.Durum != RandevuServisi.DurumReddedildi
            && randevu.Durum != RandevuServisi.DurumIptalEdildi;

        RandevuMuayeneNotuViewModel notFormu = mevcutForm ?? new RandevuMuayeneNotuViewModel
        {
            RandevuId = randevu.Id,
            MuayeneNotu = randevu.MuayeneNotu ?? string.Empty
        };
        notFormu.RandevuId = randevu.Id;

        return new RandevuDetayViewModel
        {
            Randevu = ListeSatirinaDonustur(randevu, yoneticiMi, veterinerMi, uyeMi),
            YoneticiMi = yoneticiMi,
            VeterinerMi = veterinerMi,
            UyeMi = uyeMi,
            DurumGuncellenebilirMi = durumGuncellenebilir,
            MuayeneNotuGirilebilirMi = muayeneNotuGirilebilir,
            SilinebilirMi = yoneticiMi || uyeMi,
            MuayeneNotuFormu = notFormu
        };
    }

    private static RandevuListeSatiriViewModel ListeSatirinaDonustur(
        Randevu randevu,
        bool yoneticiMi,
        bool veterinerMi,
        bool uyeMi)
    {
        (string durumEtiketi, string durumRozetSinifi) = DurumGorunumuAl(randevu.Durum);
        (string? talepEtiketi, string? talepRozetSinifi) = TalepDurumGorunumuAl(randevu.DegisiklikTalepDurumu);

        string turIrk = randevu.EvcilHayvan == null
            ? "-"
            : string.IsNullOrWhiteSpace(randevu.EvcilHayvan.Irk)
                ? randevu.EvcilHayvan.Tur
                : $"{randevu.EvcilHayvan.Tur} / {randevu.EvcilHayvan.Irk}";

        bool yetkiliOnaylayici = yoneticiMi || veterinerMi;
        int sureDakika = randevu.Hizmet?.SureDakika
            ?? Math.Max(0, (int)(randevu.BitisZamani - randevu.BaslangicZamani).TotalMinutes);

        bool bekleyenTalepVar = randevu.DegisiklikTalepDurumu == RandevuServisi.TalepDurumBekliyor;

        DateTime? talepBitis = randevu.TalepEdilenBaslangicZamani.HasValue && randevu.TalepEdilenHizmet != null
            ? randevu.TalepEdilenBaslangicZamani.Value.AddMinutes(randevu.TalepEdilenHizmet.SureDakika)
            : null;

        return new RandevuListeSatiriViewModel
        {
            Id = randevu.Id,
            KlinikAd = randevu.Klinik?.Ad ?? "-",
            HizmetAd = randevu.Hizmet?.Ad ?? "-",
            SureDakika = sureDakika,
            Ucret = randevu.Ucret,
            VeterinerHekimAd = randevu.VeterinerHekim?.AdSoyad ?? "-",
            VeterinerUzmanlik = randevu.VeterinerHekim?.UzmanlikAlani ?? "-",
            EvcilHayvanAd = randevu.EvcilHayvan?.Ad ?? "-",
            EvcilHayvanTurIrk = turIrk,
            SahipKisaKodu = yoneticiMi ? SahipKisaKoduOlustur(randevu.EvcilHayvan?.SahipKullaniciId) : null,
            BaslangicZamani = randevu.BaslangicZamani,
            BitisZamani = randevu.BitisZamani,
            Durum = randevu.Durum,
            DurumEtiketi = durumEtiketi,
            DurumRozetSinifi = durumRozetSinifi,
            MuayeneNotu = randevu.MuayeneNotu,
            DegisiklikTalepDurumu = randevu.DegisiklikTalepDurumu,
            DegisiklikTalepDurumEtiketi = talepEtiketi,
            DegisiklikTalepRozetSinifi = talepRozetSinifi,
            BekleyenDegisiklikTalebiVarMi = bekleyenTalepVar,
            TalepEdilenKlinikAd = randevu.TalepEdilenHizmet?.Klinik?.Ad,
            TalepEdilenHizmetAd = randevu.TalepEdilenHizmet?.Ad,
            TalepEdilenSureDakika = randevu.TalepEdilenHizmet?.SureDakika,
            TalepEdilenUcret = randevu.TalepEdilenHizmet?.Ucret,
            TalepEdilenVeterinerHekimAd = randevu.TalepEdilenVeterinerHekim?.AdSoyad,
            TalepEdilenBaslangicZamani = randevu.TalepEdilenBaslangicZamani,
            TalepEdilenBitisZamani = talepBitis,
            DegisiklikTalepAciklamasi = randevu.DegisiklikTalepAciklamasi,
            DuzenlenebilirMi = uyeMi && randevu.Durum == RandevuServisi.DurumBekliyor,
            DegisiklikTalebiAcilabilirMi = uyeMi && randevu.Durum == RandevuServisi.DurumOnaylandi && !bekleyenTalepVar,
            DegisiklikTalebiOnaylanabilirMi = yetkiliOnaylayici && randevu.Durum == RandevuServisi.DurumOnaylandi && bekleyenTalepVar,
            DegisiklikTalebiReddedilebilirMi = yetkiliOnaylayici && bekleyenTalepVar,
            OnaylanabilirMi = yetkiliOnaylayici && randevu.Durum == RandevuServisi.DurumBekliyor,
            ReddedilebilirMi = yetkiliOnaylayici && (randevu.Durum == RandevuServisi.DurumBekliyor || randevu.Durum == RandevuServisi.DurumOnaylandi),
            TamamlanabilirMi = yetkiliOnaylayici && randevu.Durum == RandevuServisi.DurumOnaylandi,
            SilinebilirMi = yoneticiMi || uyeMi
        };
    }

    private static List<SelectListItem> DurumSecenekleriniOlustur(string? seciliDurum)
    {
        return GecerliDurumlar.Select(d => new SelectListItem
        {
            Value = d,
            Text = DurumEtiketiniAl(d),
            Selected = string.Equals(d, seciliDurum, StringComparison.Ordinal)
        }).ToList();
    }

    private static List<SelectListItem> KlinikSecenekleriniOlustur(
        List<Klinik> klinikler,
        int? seciliKlinikId)
    {
        if (klinikler.Count == 0)
        {
            return new List<SelectListItem>();
        }

        return klinikler.Select(k => new SelectListItem
        {
            Value = k.Id.ToString(CultureInfo.InvariantCulture),
            Text = k.Ad,
            Selected = seciliKlinikId.HasValue && seciliKlinikId.Value == k.Id
        }).ToList();
    }

    private static List<SelectListItem> HekimSecenekleriniOlustur(
        List<VeterinerHekim> hekimler,
        int? seciliHekimId)
    {
        if (hekimler.Count == 0)
        {
            return new List<SelectListItem>();
        }

        // Uzun klinik adlarinin dropdown kutusunu sikistirmamasi icin hekim secenekleri yalnizca AdSoyad ile gosterilir.
        return hekimler.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(CultureInfo.InvariantCulture),
            Text = h.AdSoyad,
            Selected = seciliHekimId.HasValue && seciliHekimId.Value == h.Id
        }).ToList();
    }

    private static string DurumEtiketiniAl(string durum)
    {
        return durum switch
        {
            RandevuServisi.DurumBekliyor => "Bekliyor",
            RandevuServisi.DurumOnaylandi => "Onaylandı",
            RandevuServisi.DurumReddedildi => "Reddedildi",
            RandevuServisi.DurumTamamlandi => "Tamamlandı",
            RandevuServisi.DurumIptalEdildi => "İptal Edildi",
            _ => durum
        };
    }

    private static (string Etiket, string RozetSinifi) DurumGorunumuAl(string durum)
    {
        return durum switch
        {
            RandevuServisi.DurumBekliyor => ("Bekliyor", "bg-warning-subtle text-dark border border-warning-subtle"),
            RandevuServisi.DurumOnaylandi => ("Onaylandı", "bg-success-subtle text-success border border-success-subtle"),
            RandevuServisi.DurumReddedildi => ("Reddedildi", "bg-danger-subtle text-danger border border-danger-subtle"),
            RandevuServisi.DurumTamamlandi => ("Tamamlandı", "bg-primary-subtle text-primary border border-primary-subtle"),
            RandevuServisi.DurumIptalEdildi => ("İptal Edildi", "bg-secondary-subtle text-secondary border"),
            _ => (durum, "bg-light text-dark border")
        };
    }

    private static (string? Etiket, string? RozetSinifi) TalepDurumGorunumuAl(string? talepDurumu)
    {
        return talepDurumu switch
        {
            RandevuServisi.TalepDurumBekliyor => ("Değişiklik Talebi Bekliyor", "bg-info-subtle text-dark border border-info-subtle"),
            RandevuServisi.TalepDurumOnaylandi => ("Değişiklik Talebi Onaylandı", "bg-success-subtle text-success border border-success-subtle"),
            RandevuServisi.TalepDurumReddedildi => ("Değişiklik Talebi Reddedildi", "bg-danger-subtle text-danger border border-danger-subtle"),
            _ => (null, null)
        };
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
}
