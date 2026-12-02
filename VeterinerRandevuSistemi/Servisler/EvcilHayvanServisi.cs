using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class EvcilHayvanServisi : IEvcilHayvanServisi
{
    private readonly VeritabaniBaglami _baglam;

    public EvcilHayvanServisi(VeritabaniBaglami baglam)
    {
        _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
    }

    public async Task<List<EvcilHayvan>> KullaniciyaGoreGetirAsync(string kullaniciId, bool yoneticiMi = false)
    {
        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return new List<EvcilHayvan>();
        }

        IQueryable<EvcilHayvan> sorgu = _baglam.EvcilHayvanlar.AsNoTracking();

        if (!yoneticiMi)
        {
            sorgu = sorgu.Where(e => e.SahipKullaniciId == kullaniciId);
        }

        return await sorgu.OrderBy(e => e.Ad).ToListAsync();
    }

    public async Task<EvcilHayvan?> IdIleGetirAsync(int id, string kullaniciId, bool yoneticiMi = false)
    {
        if (id <= 0 || (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return null;
        }

        IQueryable<EvcilHayvan> sorgu = _baglam.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari);

        if (!yoneticiMi)
        {
            sorgu = sorgu.Where(e => e.SahipKullaniciId == kullaniciId);
        }

        return await sorgu.FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<ServisSonucu<EvcilHayvan>> OlusturAsync(EvcilHayvan evcilHayvan, string kullaniciId)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<EvcilHayvan>.Hata("Kullanici kimligi dogrulanamadi.");
        }

        ServisSonucu dogrulama = Dogrula(evcilHayvan);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<EvcilHayvan>.Hata(dogrulama.Mesaj);
        }

        Temizle(evcilHayvan);
        evcilHayvan.SahipKullaniciId = kullaniciId.Trim();

        _baglam.EvcilHayvanlar.Add(evcilHayvan);
        await _baglam.SaveChangesAsync();

        return ServisSonucu<EvcilHayvan>.Basari(evcilHayvan, "Evcil hayvan kaydi olusturuldu.");
    }

    public async Task<ServisSonucu<EvcilHayvan>> GuncelleAsync(
        EvcilHayvan evcilHayvan,
        string kullaniciId,
        bool yoneticiMi = false)
    {
        if (evcilHayvan == null || evcilHayvan.Id <= 0)
        {
            return ServisSonucu<EvcilHayvan>.Hata("Gecersiz evcil hayvan bilgisi.");
        }

        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<EvcilHayvan>.Hata("Kullanici kimligi dogrulanamadi.");
        }

        ServisSonucu dogrulama = Dogrula(evcilHayvan);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<EvcilHayvan>.Hata(dogrulama.Mesaj);
        }

        EvcilHayvan? mevcut = await _baglam.EvcilHayvanlar.FindAsync(evcilHayvan.Id);
        if (mevcut == null)
        {
            return ServisSonucu<EvcilHayvan>.Hata("Evcil hayvan kaydi bulunamadi.");
        }

        if (!yoneticiMi && mevcut.SahipKullaniciId != kullaniciId)
        {
            return ServisSonucu<EvcilHayvan>.Hata("Bu evcil hayvan kaydini guncelleme yetkiniz yok.");
        }

        Temizle(evcilHayvan);
        mevcut.Ad = evcilHayvan.Ad;
        mevcut.Tur = evcilHayvan.Tur;
        mevcut.Irk = evcilHayvan.Irk;
        mevcut.DogumTarihi = evcilHayvan.DogumTarihi;
        mevcut.KiloKg = evcilHayvan.KiloKg;
        mevcut.FotografYolu = evcilHayvan.FotografYolu;

        await _baglam.SaveChangesAsync();
        return ServisSonucu<EvcilHayvan>.Basari(mevcut, "Evcil hayvan kaydi guncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id, string kullaniciId, bool yoneticiMi = false)
    {
        if (id <= 0 || (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return ServisSonucu.Hata("Gecersiz istek.");
        }

        EvcilHayvan? mevcut = await _baglam.EvcilHayvanlar.FindAsync(id);
        if (mevcut == null)
        {
            return ServisSonucu.Hata("Silinecek evcil hayvan bulunamadi.");
        }

        if (!yoneticiMi && mevcut.SahipKullaniciId != kullaniciId)
        {
            return ServisSonucu.Hata("Bu evcil hayvan kaydini silme yetkiniz yok.");
        }

        bool randevusuVar = await _baglam.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
        if (randevusuVar)
        {
            return ServisSonucu.Hata("Bu evcil hayvana ait randevu kayitlari oldugu icin silinemez.");
        }

        _baglam.EvcilHayvanlar.Remove(mevcut);
        await _baglam.SaveChangesAsync();
        return ServisSonucu.Basari("Evcil hayvan kaydi silindi.");
    }

    private static ServisSonucu Dogrula(EvcilHayvan? evcilHayvan)
    {
        if (evcilHayvan == null)
        {
            return ServisSonucu.Hata("Evcil hayvan bilgisi bos olamaz.");
        }

        if (string.IsNullOrWhiteSpace(evcilHayvan.Ad))
        {
            return ServisSonucu.Hata("Evcil hayvan adi bos birakilamaz.");
        }

        if (string.IsNullOrWhiteSpace(evcilHayvan.Tur))
        {
            return ServisSonucu.Hata("Tur alani bos birakilamaz.");
        }

        if (string.IsNullOrWhiteSpace(evcilHayvan.Irk))
        {
            return ServisSonucu.Hata("Irk alani bos birakilamaz.");
        }

        if (evcilHayvan.DogumTarihi.HasValue && evcilHayvan.DogumTarihi.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            return ServisSonucu.Hata("Dogum tarihi bugunden ileri bir tarih olamaz.");
        }

        if (evcilHayvan.KiloKg.HasValue && (evcilHayvan.KiloKg.Value <= 0 || evcilHayvan.KiloKg.Value > 500))
        {
            return ServisSonucu.Hata("Kilo degeri 0 ile 500 kg arasinda olmalidir.");
        }

        return ServisSonucu.Basari();
    }

    private static void Temizle(EvcilHayvan evcilHayvan)
    {
        evcilHayvan.Ad = evcilHayvan.Ad.Trim();
        evcilHayvan.Tur = evcilHayvan.Tur.Trim();
        evcilHayvan.Irk = evcilHayvan.Irk?.Trim();
        evcilHayvan.FotografYolu = string.IsNullOrWhiteSpace(evcilHayvan.FotografYolu)
            ? null
            : evcilHayvan.FotografYolu.Trim();
    }
}
