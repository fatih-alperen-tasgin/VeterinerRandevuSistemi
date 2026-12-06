using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Controllers;

[Authorize(Roles = VeriBaslatici.RolUye)]
public class EvcilHayvanController : Controller
{
    private const string YuklemeUrlOnEki = "/uploads/evcil-hayvanlar/";

    private readonly IEvcilHayvanServisi _evcilHayvanServisi;
    private readonly IWebHostEnvironment _ortam;
    private readonly ILogger<EvcilHayvanController> _gunlukleyici;

    public EvcilHayvanController(
        IEvcilHayvanServisi evcilHayvanServisi,
        IWebHostEnvironment ortam,
        ILogger<EvcilHayvanController> gunlukleyici)
    {
        ArgumentNullException.ThrowIfNull(evcilHayvanServisi);
        ArgumentNullException.ThrowIfNull(ortam);
        ArgumentNullException.ThrowIfNull(gunlukleyici);

        _evcilHayvanServisi = evcilHayvanServisi;
        _ortam = ortam;
        _gunlukleyici = gunlukleyici;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return RedirectToAction(nameof(Liste));
    }

    [HttpGet]
    public async Task<IActionResult> Liste()
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        List<EvcilHayvan> kayitlar = await _evcilHayvanServisi.KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi: false);
        List<EvcilHayvanListeElemaniViewModel> model = kayitlar
            .Select(ListeElemaninaDonustur)
            .ToList();

        return View(model);
    }

    [HttpGet]
    public IActionResult Olustur()
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        return View(new EvcilHayvanFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(EvcilHayvanFormViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null)
        {
            TempData["HataMesaji"] = "Evcil hayvan bilgileri alınamadı. Lütfen formu tekrar doldurun.";
            return RedirectToAction(nameof(Olustur));
        }

        TemizleVeEkKontrolEt(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? yeniFotografYolu = null;
        if (model.FotografDosyasi != null)
        {
            (bool yuklemeBasarili, string? goreliYol, string? hataMesaji) =
                await FotografiDogrulaVeKaydetAsync(model.FotografDosyasi);

            if (!yuklemeBasarili)
            {
                ModelState.AddModelError(nameof(model.FotografDosyasi), hataMesaji ?? "Fotoğraf yüklenemedi.");
                return View(model);
            }

            yeniFotografYolu = goreliYol;
        }

        EvcilHayvan yeniKayit = new EvcilHayvan
        {
            SahipKullaniciId = kullaniciId,
            Ad = model.Ad,
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi,
            KiloKg = model.KiloKg,
            FotografYolu = yeniFotografYolu
        };

        ServisSonucu<EvcilHayvan> sonuc = await _evcilHayvanServisi.OlusturAsync(yeniKayit, kullaniciId);
        if (!sonuc.Basarili)
        {
            EskiFotografiGuvenleSil(yeniFotografYolu);
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            return View(model);
        }

        TempData["BasariMesaji"] = "Evcil hayvan kaydı başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Liste));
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
            TempData["HataMesaji"] = "Geçersiz evcil hayvan kimliği.";
            return RedirectToAction(nameof(Liste));
        }

        EvcilHayvan? mevcut = await _evcilHayvanServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Evcil hayvan kaydı bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Liste));
        }

        EvcilHayvanFormViewModel model = new EvcilHayvanFormViewModel
        {
            Id = mevcut.Id,
            Ad = mevcut.Ad,
            Tur = mevcut.Tur,
            Irk = mevcut.Irk ?? string.Empty,
            DogumTarihi = mevcut.DogumTarihi,
            KiloKg = mevcut.KiloKg,
            MevcutFotografYolu = mevcut.FotografYolu
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel? model)
    {
        string? kullaniciId = OturumKullaniciKimliginiAl();
        if (kullaniciId == null)
        {
            return Challenge();
        }

        if (model == null || id <= 0 || id != model.Id)
        {
            TempData["HataMesaji"] = "Geçersiz evcil hayvan güncelleme isteği.";
            return RedirectToAction(nameof(Liste));
        }

        EvcilHayvan? mevcut = await _evcilHayvanServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Evcil hayvan kaydı bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Liste));
        }

        // Mevcut fotograf yolu istemciden degil yalnizca sunucudaki kayittan alinir.
        model.MevcutFotografYolu = mevcut.FotografYolu;

        TemizleVeEkKontrolEt(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? yeniFotografYolu = null;
        string? hedefFotografYolu = mevcut.FotografYolu;

        if (model.FotografDosyasi != null)
        {
            (bool yuklemeBasarili, string? goreliYol, string? hataMesaji) =
                await FotografiDogrulaVeKaydetAsync(model.FotografDosyasi);

            if (!yuklemeBasarili)
            {
                ModelState.AddModelError(nameof(model.FotografDosyasi), hataMesaji ?? "Fotoğraf yüklenemedi.");
                return View(model);
            }

            yeniFotografYolu = goreliYol;
            hedefFotografYolu = yeniFotografYolu;
        }
        else if (model.MevcutFotografiKaldir)
        {
            hedefFotografYolu = null;
        }

        EvcilHayvan guncelKayit = new EvcilHayvan
        {
            Id = mevcut.Id,
            SahipKullaniciId = kullaniciId,
            Ad = model.Ad,
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi,
            KiloKg = model.KiloKg,
            FotografYolu = hedefFotografYolu
        };

        ServisSonucu<EvcilHayvan> sonuc = await _evcilHayvanServisi.GuncelleAsync(guncelKayit, kullaniciId, yoneticiMi: false);
        if (!sonuc.Basarili)
        {
            EskiFotografiGuvenleSil(yeniFotografYolu);
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            return View(model);
        }

        if (yeniFotografYolu != null || model.MevcutFotografiKaldir)
        {
            EskiFotografiGuvenleSil(mevcut.FotografYolu);
        }

        TempData["BasariMesaji"] = "Evcil hayvan bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Liste));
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
            TempData["HataMesaji"] = "Geçersiz evcil hayvan kimliği.";
            return RedirectToAction(nameof(Liste));
        }

        EvcilHayvan? mevcut = await _evcilHayvanServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Evcil hayvan kaydı bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Liste));
        }

        return View(ListeElemaninaDonustur(mevcut));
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
            TempData["HataMesaji"] = "Geçersiz evcil hayvan kimliği.";
            return RedirectToAction(nameof(Liste));
        }

        EvcilHayvan? mevcut = await _evcilHayvanServisi.IdIleGetirAsync(id, kullaniciId, yoneticiMi: false);
        if (mevcut == null)
        {
            TempData["HataMesaji"] = "Evcil hayvan kaydı bulunamadı veya bu kayda erişim yetkiniz yok.";
            return RedirectToAction(nameof(Liste));
        }

        ServisSonucu sonuc = await _evcilHayvanServisi.SilAsync(id, kullaniciId, yoneticiMi: false);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Liste));
        }

        EskiFotografiGuvenleSil(mevcut.FotografYolu);
        TempData["BasariMesaji"] = "Evcil hayvan kaydı başarıyla silindi.";
        return RedirectToAction(nameof(Liste));
    }

    private string? OturumKullaniciKimliginiAl()
    {
        string? kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrWhiteSpace(kullaniciId) ? null : kullaniciId.Trim();
    }

    private void TemizleVeEkKontrolEt(EvcilHayvanFormViewModel model)
    {
        model.Ad = model.Ad?.Trim() ?? string.Empty;
        model.Tur = model.Tur?.Trim() ?? string.Empty;
        model.Irk = model.Irk?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(model.Ad))
        {
            ModelState.AddModelError(nameof(model.Ad), "Evcil hayvan adı boş bırakılamaz.");
        }

        if (string.IsNullOrWhiteSpace(model.Tur))
        {
            ModelState.AddModelError(nameof(model.Tur), "Tür bilgisi boş bırakılamaz.");
        }

        if (string.IsNullOrWhiteSpace(model.Irk))
        {
            ModelState.AddModelError(nameof(model.Irk), "Irk bilgisi boş bırakılamaz.");
        }
    }

    private string YuklemeKlasoruYolunuAl()
    {
        string webKoku = string.IsNullOrWhiteSpace(_ortam.WebRootPath)
            ? Path.Combine(_ortam.ContentRootPath, "wwwroot")
            : _ortam.WebRootPath;

        return Path.Combine(webKoku, "uploads", "evcil-hayvanlar");
    }

    private async Task<(bool Basarili, string? GoreliYol, string? HataMesaji)> FotografiDogrulaVeKaydetAsync(IFormFile dosya)
    {
        if (dosya.Length <= 0)
        {
            return (false, null, "Seçilen fotoğraf dosyası boş olamaz.");
        }

        if (dosya.Length > EvcilHayvanFormViewModel.AzamiFotografBoyutuByte)
        {
            return (false, null, "Fotoğraf dosyası en fazla 2 MB boyutunda olabilir.");
        }

        string uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(uzanti) || !EvcilHayvanFormViewModel.IzinliFotografUzantilari.Contains(uzanti))
        {
            return (false, null, "Yalnızca .jpg, .jpeg, .png ve .webp uzantılı fotoğraflar yüklenebilir.");
        }

        if (!await GecerliGorselImzasiMiAsync(dosya, uzanti))
        {
            return (false, null, "Yüklenen dosya geçerli bir görsel içeriğine sahip değil.");
        }

        string yuklemeKlasoru = YuklemeKlasoruYolunuAl();
        Directory.CreateDirectory(yuklemeKlasoru);

        string benzersizDosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        string hedefTamYol = Path.Combine(yuklemeKlasoru, benzersizDosyaAdi);

        try
        {
            await using FileStream dosyaAkisi = new FileStream(hedefTamYol, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await dosya.CopyToAsync(dosyaAkisi);
        }
        catch (IOException hata)
        {
            _gunlukleyici.LogError(hata, "Evcil hayvan fotografi kaydedilirken disk hatasi olustu.");
            return (false, null, "Fotoğraf kaydedilirken bir hata oluştu. Lütfen tekrar deneyin.");
        }

        return (true, $"{YuklemeUrlOnEki}{benzersizDosyaAdi}", null);
    }

    private static async Task<bool> GecerliGorselImzasiMiAsync(IFormFile dosya, string uzanti)
    {
        byte[] baslik = new byte[12];
        await using Stream akis = dosya.OpenReadStream();
        int okunan = await akis.ReadAsync(baslik.AsMemory(0, baslik.Length));

        if (uzanti is ".jpg" or ".jpeg")
        {
            return okunan >= 3
                && baslik[0] == 0xFF
                && baslik[1] == 0xD8
                && baslik[2] == 0xFF;
        }

        if (uzanti == ".png")
        {
            return okunan >= 8
                && baslik[0] == 0x89
                && baslik[1] == 0x50
                && baslik[2] == 0x4E
                && baslik[3] == 0x47
                && baslik[4] == 0x0D
                && baslik[5] == 0x0A
                && baslik[6] == 0x1A
                && baslik[7] == 0x0A;
        }

        if (uzanti == ".webp")
        {
            return okunan >= 12
                && baslik[0] == 0x52 && baslik[1] == 0x49 && baslik[2] == 0x46 && baslik[3] == 0x46
                && baslik[8] == 0x57 && baslik[9] == 0x45 && baslik[10] == 0x42 && baslik[11] == 0x50;
        }

        return false;
    }

    private void EskiFotografiGuvenleSil(string? fotografYolu)
    {
        if (string.IsNullOrWhiteSpace(fotografYolu))
        {
            return;
        }

        string temizYol = fotografYolu.Trim();
        if (!temizYol.StartsWith(YuklemeUrlOnEki, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string dosyaAdi = Path.GetFileName(temizYol);
        if (string.IsNullOrWhiteSpace(dosyaAdi) || dosyaAdi != temizYol[YuklemeUrlOnEki.Length..])
        {
            return;
        }

        string yuklemeKlasoru = Path.GetFullPath(YuklemeKlasoruYolunuAl());
        string hedefTamYol = Path.GetFullPath(Path.Combine(yuklemeKlasoru, dosyaAdi));
        string klasorOnEki = yuklemeKlasoru.EndsWith(Path.DirectorySeparatorChar)
            ? yuklemeKlasoru
            : yuklemeKlasoru + Path.DirectorySeparatorChar;

        if (!hedefTamYol.StartsWith(klasorOnEki, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            if (System.IO.File.Exists(hedefTamYol))
            {
                System.IO.File.Delete(hedefTamYol);
            }
        }
        catch (IOException hata)
        {
            _gunlukleyici.LogWarning(hata, "Eski evcil hayvan fotografi silinemedi: {DosyaAdi}", dosyaAdi);
        }
        catch (UnauthorizedAccessException hata)
        {
            _gunlukleyici.LogWarning(hata, "Eski evcil hayvan fotografini silme yetkisi yok: {DosyaAdi}", dosyaAdi);
        }
    }

    private static EvcilHayvanListeElemaniViewModel ListeElemaninaDonustur(EvcilHayvan kayit)
    {
        return new EvcilHayvanListeElemaniViewModel
        {
            Id = kayit.Id,
            Ad = kayit.Ad,
            Tur = kayit.Tur,
            Irk = kayit.Irk ?? string.Empty,
            DogumTarihi = kayit.DogumTarihi,
            KiloKg = kayit.KiloKg,
            FotografYolu = kayit.FotografYolu
        };
    }
}
