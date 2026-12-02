using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class AsiKaydiServisi : IAsiKaydiServisi
{
    private readonly VeritabaniBaglami _baglam;

    public AsiKaydiServisi(VeritabaniBaglami baglam)
    {
        _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
    }

    public async Task<List<AsiKaydi>> HayvanaGoreGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        bool yoneticiVeyaVeterinerMi = false)
    {
        if (evcilHayvanId <= 0 || (!yoneticiVeyaVeterinerMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return new List<AsiKaydi>();
        }

        IQueryable<AsiKaydi> sorgu = _baglam.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .Where(a => a.EvcilHayvanId == evcilHayvanId);

        if (!yoneticiVeyaVeterinerMi)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipKullaniciId == kullaniciId);
        }

        return await sorgu.OrderByDescending(a => a.YapilmaTarihi).ToListAsync();
    }

    public async Task<List<AsiKaydi>> HayvanAdiIleTakvimGetirAsync(
        string hayvanAdi,
        string kullaniciId,
        bool yoneticiVeyaVeterinerMi = false)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi) ||
            (!yoneticiVeyaVeterinerMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return new List<AsiKaydi>();
        }

        string arananAd = hayvanAdi.Trim().ToLower();

        IQueryable<AsiKaydi> sorgu = _baglam.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .Where(a => a.EvcilHayvan != null && a.EvcilHayvan.Ad.ToLower() == arananAd);

        if (!yoneticiVeyaVeterinerMi)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipKullaniciId == kullaniciId);
        }

        return await sorgu.OrderByDescending(a => a.YapilmaTarihi).ToListAsync();
    }

    public async Task<AsiKaydi?> IdIleGetirAsync(int id, string kullaniciId, bool yoneticiVeyaVeterinerMi = false)
    {
        if (id <= 0 || (!yoneticiVeyaVeterinerMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return null;
        }

        IQueryable<AsiKaydi> sorgu = _baglam.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan);

        if (!yoneticiVeyaVeterinerMi)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipKullaniciId == kullaniciId);
        }

        return await sorgu.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<ServisSonucu<AsiKaydi>> OlusturAsync(
        AsiKaydi asiKaydi,
        string kullaniciId,
        bool yoneticiVeyaVeterinerMi = false)
    {
        ServisSonucu dogrulama = await DogrulaVeSahiplikKontrolEtAsync(asiKaydi, kullaniciId, yoneticiVeyaVeterinerMi);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<AsiKaydi>.Hata(dogrulama.Mesaj);
        }

        asiKaydi.AsiAdi = asiKaydi.AsiAdi.Trim();
        asiKaydi.Notlar = string.IsNullOrWhiteSpace(asiKaydi.Notlar) ? null : asiKaydi.Notlar.Trim();

        _baglam.AsiKayitlari.Add(asiKaydi);
        await _baglam.SaveChangesAsync();

        return ServisSonucu<AsiKaydi>.Basari(asiKaydi, "Asi kaydi olusturuldu.");
    }

    public async Task<ServisSonucu<AsiKaydi>> GuncelleAsync(
        AsiKaydi asiKaydi,
        string kullaniciId,
        bool yoneticiVeyaVeterinerMi = false)
    {
        if (asiKaydi == null || asiKaydi.Id <= 0)
        {
            return ServisSonucu<AsiKaydi>.Hata("Gecersiz asi kaydi bilgisi.");
        }

        ServisSonucu dogrulama = await DogrulaVeSahiplikKontrolEtAsync(asiKaydi, kullaniciId, yoneticiVeyaVeterinerMi);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<AsiKaydi>.Hata(dogrulama.Mesaj);
        }

        AsiKaydi? mevcut = await _baglam.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiKaydi.Id);

        if (mevcut == null)
        {
            return ServisSonucu<AsiKaydi>.Hata("Guncellenecek asi kaydi bulunamadi.");
        }

        if (!yoneticiVeyaVeterinerMi &&
            (mevcut.EvcilHayvan == null || mevcut.EvcilHayvan.SahipKullaniciId != kullaniciId))
        {
            return ServisSonucu<AsiKaydi>.Hata("Bu asi kaydini guncelleme yetkiniz yok.");
        }

        mevcut.AsiAdi = asiKaydi.AsiAdi.Trim();
        mevcut.YapilmaTarihi = asiKaydi.YapilmaTarihi;
        mevcut.SonrakiDozTarihi = asiKaydi.SonrakiDozTarihi;
        mevcut.Notlar = string.IsNullOrWhiteSpace(asiKaydi.Notlar) ? null : asiKaydi.Notlar.Trim();
        mevcut.EvcilHayvanId = asiKaydi.EvcilHayvanId;

        await _baglam.SaveChangesAsync();
        return ServisSonucu<AsiKaydi>.Basari(mevcut, "Asi kaydi guncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id, string kullaniciId, bool yoneticiVeyaVeterinerMi = false)
    {
        if (id <= 0 || (!yoneticiVeyaVeterinerMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return ServisSonucu.Hata("Gecersiz istek.");
        }

        AsiKaydi? mevcut = await _baglam.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (mevcut == null)
        {
            return ServisSonucu.Hata("Silinecek asi kaydi bulunamadi.");
        }

        if (!yoneticiVeyaVeterinerMi &&
            (mevcut.EvcilHayvan == null || mevcut.EvcilHayvan.SahipKullaniciId != kullaniciId))
        {
            return ServisSonucu.Hata("Bu asi kaydini silme yetkiniz yok.");
        }

        _baglam.AsiKayitlari.Remove(mevcut);
        await _baglam.SaveChangesAsync();
        return ServisSonucu.Basari("Asi kaydi silindi.");
    }

    private async Task<ServisSonucu> DogrulaVeSahiplikKontrolEtAsync(
        AsiKaydi? asiKaydi,
        string kullaniciId,
        bool yoneticiVeyaVeterinerMi)
    {
        if (asiKaydi == null)
        {
            return ServisSonucu.Hata("Asi kaydi bilgisi bos olamaz.");
        }

        if (!yoneticiVeyaVeterinerMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu.Hata("Kullanici kimligi dogrulanamadi.");
        }

        if (string.IsNullOrWhiteSpace(asiKaydi.AsiAdi))
        {
            return ServisSonucu.Hata("Asi adi bos birakilamaz.");
        }

        if (asiKaydi.SonrakiDozTarihi.HasValue && asiKaydi.SonrakiDozTarihi.Value < asiKaydi.YapilmaTarihi)
        {
            return ServisSonucu.Hata("Sonraki doz tarihi, yapilma tarihinden once olamaz.");
        }

        EvcilHayvan? hayvan = await _baglam.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == asiKaydi.EvcilHayvanId);

        if (hayvan == null)
        {
            return ServisSonucu.Hata("Secilen evcil hayvan bulunamadi.");
        }

        if (!yoneticiVeyaVeterinerMi && hayvan.SahipKullaniciId != kullaniciId)
        {
            return ServisSonucu.Hata("Sadece kendi evcil hayvaniniz icin asi kaydi ekleyebilirsiniz.");
        }

        return ServisSonucu.Basari();
    }
}
