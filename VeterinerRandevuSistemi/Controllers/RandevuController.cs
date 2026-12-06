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
    public async Task<IActionResult> Index(string? durum = null)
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

        List<Randevu> randevular = await _randevuServisi.KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi, veterinerMi);
        if (temizDurum != null)
        {
            randevular = randevular
                .Where(r => string.Equals(r.Durum, temizDurum, StringComparison.Ordinal))
                .ToList();
        }

        RandevuListeViewModel model = new RandevuListeViewModel
        {
            YoneticiMi = yoneticiMi,
            VeterinerMi = veterinerMi,
            UyeMi = uyeMi,
            VeterinerProfiliBagliMi = veterinerProfiliBagliMi,
            SeciliDurum = temizDurum,
            DurumSecenekleri = DurumSecenekleriniOlustur(temizDurum),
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

        RandevuTarihSaatKontrolEt(model);

        if (model.EvcilHayvanId > 0)
        {
            EvcilHayvan? hayvan = await _evcilHayvanServisi.IdIleGetirAsync(model.EvcilHayvanId, kullaniciId, yoneticiMi: false);
            if (hayvan == null)
            {
                ModelState.AddModelError(
                    nameof(model.EvcilHayvanId),
                    "Seçilen evcil hayvan bulunamadı veya bu hayvan için randevu alma yetkiniz yok.");
            }
        }

        if (model.KlinikId > 0)
        {
            Klinik? klinik = await _klinikServisi.IdIleGetirAsync(model.KlinikId);
            if (klinik == null)
            {
                ModelState.AddModelError(nameof(model.KlinikId), "Seçilen klinik bulunamadı.");
            }
            else
            {
                if (model.HizmetId > 0)
                {
                    Hizmet? hizmet = await _hizmetServisi.IdIleGetirAsync(model.HizmetId);
                    if (hizmet == null || hizmet.KlinikId != model.KlinikId)
                    {
                        ModelState.AddModelError(
                            nameof(model.HizmetId),
                            "Seçilen hizmet seçili kliniğe ait değildir.");
                    }
                }

                if (model.VeterinerHekimId > 0)
                {
                    VeterinerHekim? hekim = await _veterinerHekimServisi.IdIleGetirAsync(model.VeterinerHekimId);
                    if (hekim == null || hekim.KlinikId != model.KlinikId)
                    {
                        ModelState.AddModelError(
                            nameof(model.VeterinerHekimId),
                            "Seçilen veteriner hekim seçili klinikte görev yapmamaktadır.");
                    }
                }
            }
        }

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
            metin = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} TL)"
        });

        var hekimListesi = hekimler.Select(h => new
        {
            id = h.Id,
            metin = $"{h.AdSoyad} - {h.UzmanlikAlani} ({h.CalismaBaslangic:HH:mm} - {h.CalismaBitis:HH:mm})"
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
            baslangicSaati = s.BaslangicSaati.ToString("HH:mm"),
            bitisSaati = s.BitisSaati.ToString("HH:mm")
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

    private void RandevuTarihSaatKontrolEt(RandevuOlusturViewModel model)
    {
        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        if (!AlandaHataVarMi(nameof(model.RandevuTarihi)))
        {
            if (model.RandevuTarihi < bugun)
            {
                ModelState.AddModelError(nameof(model.RandevuTarihi), "Geçmiş bir tarihe randevu oluşturulamaz.");
            }
            else if (model.RandevuTarihi > bugun.AddYears(1))
            {
                ModelState.AddModelError(nameof(model.RandevuTarihi), "En fazla 1 yıl sonrası için randevu oluşturulabilir.");
            }
        }

        if (!AlandaHataVarMi(nameof(model.RandevuTarihi)) && !AlandaHataVarMi(nameof(model.RandevuSaati)))
        {
            DateTime secilenZaman = model.RandevuTarihi.ToDateTime(model.RandevuSaati);
            if (secilenZaman <= DateTime.Now)
            {
                ModelState.AddModelError(nameof(model.RandevuSaati), "Geçmiş bir tarih veya saate randevu oluşturulamaz.");
            }
        }
    }

    private async Task OlusturSecenekleriniDoldurAsync(RandevuOlusturViewModel model, string kullaniciId)
    {
        List<EvcilHayvan> hayvanlar = await _evcilHayvanServisi.KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi: false);
        List<Klinik> klinikler = await _klinikServisi.TumunuGetirAsync();

        model.EvcilHayvanlar = hayvanlar.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(),
            Text = $"{h.Ad} ({h.Tur} / {(string.IsNullOrWhiteSpace(h.Irk) ? "-" : h.Irk)})",
            Selected = h.Id == model.EvcilHayvanId
        }).ToList();

        model.Klinikler = klinikler.Select(k => new SelectListItem
        {
            Value = k.Id.ToString(),
            Text = $"{k.Ad} ({k.AcilisSaati:HH:mm} - {k.KapanisSaati:HH:mm})",
            Selected = k.Id == model.KlinikId
        }).ToList();

        int? aktifKlinikId = model.KlinikId > 0 && klinikler.Any(k => k.Id == model.KlinikId)
            ? model.KlinikId
            : klinikler.FirstOrDefault()?.Id;

        if (aktifKlinikId.HasValue)
        {
            List<Hizmet> hizmetler = await _hizmetServisi.TumunuGetirAsync(aktifKlinikId.Value);
            List<VeterinerHekim> hekimler = await _veterinerHekimServisi.TumunuGetirAsync(aktifKlinikId.Value);

            model.Hizmetler = hizmetler.Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} TL)",
                Selected = h.Id == model.HizmetId
            }).ToList();

            model.VeterinerHekimler = hekimler.Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.AdSoyad} - {h.UzmanlikAlani} ({h.CalismaBaslangic:HH:mm} - {h.CalismaBitis:HH:mm})",
                Selected = h.Id == model.VeterinerHekimId
            }).ToList();
        }
        else
        {
            model.Hizmetler = new List<SelectListItem>();
            model.VeterinerHekimler = new List<SelectListItem>();
        }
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

        string turIrk = randevu.EvcilHayvan == null
            ? "-"
            : string.IsNullOrWhiteSpace(randevu.EvcilHayvan.Irk)
                ? randevu.EvcilHayvan.Tur
                : $"{randevu.EvcilHayvan.Tur} / {randevu.EvcilHayvan.Irk}";

        bool yetkiliOnaylayici = yoneticiMi || veterinerMi;
        int sureDakika = randevu.Hizmet?.SureDakika
            ?? Math.Max(0, (int)(randevu.BitisZamani - randevu.BaslangicZamani).TotalMinutes);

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
