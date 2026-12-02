using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class HizmetServisi : IHizmetServisi
{
    private readonly VeritabaniBaglami _baglam;

    public HizmetServisi(VeritabaniBaglami baglam)
    {
        _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
    }

    public async Task<List<Hizmet>> TumunuGetirAsync(int? klinikId = null)
    {
        IQueryable<Hizmet> sorgu = _baglam.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik);

        if (klinikId.HasValue && klinikId.Value > 0)
        {
            sorgu = sorgu.Where(h => h.KlinikId == klinikId.Value);
        }

        return await sorgu.OrderBy(h => h.Ad).ToListAsync();
    }

    public async Task<Hizmet?> IdIleGetirAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _baglam.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<ServisSonucu<Hizmet>> OlusturAsync(Hizmet hizmet)
    {
        ServisSonucu dogrulama = await DogrulaAsync(hizmet);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<Hizmet>.Hata(dogrulama.Mesaj);
        }

        hizmet.Ad = hizmet.Ad.Trim();
        hizmet.Aciklama = string.IsNullOrWhiteSpace(hizmet.Aciklama) ? null : hizmet.Aciklama.Trim();

        _baglam.Hizmetler.Add(hizmet);
        await _baglam.SaveChangesAsync();

        return ServisSonucu<Hizmet>.Basari(hizmet, "Hizmet basariyla olusturuldu.");
    }

    public async Task<ServisSonucu<Hizmet>> GuncelleAsync(Hizmet hizmet)
    {
        if (hizmet == null || hizmet.Id <= 0)
        {
            return ServisSonucu<Hizmet>.Hata("Gecersiz hizmet bilgisi.");
        }

        ServisSonucu dogrulama = await DogrulaAsync(hizmet);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<Hizmet>.Hata(dogrulama.Mesaj);
        }

        Hizmet? mevcut = await _baglam.Hizmetler.FindAsync(hizmet.Id);
        if (mevcut == null)
        {
            return ServisSonucu<Hizmet>.Hata("Guncellenecek hizmet bulunamadi.");
        }

        mevcut.Ad = hizmet.Ad.Trim();
        mevcut.Aciklama = string.IsNullOrWhiteSpace(hizmet.Aciklama) ? null : hizmet.Aciklama.Trim();
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        mevcut.KlinikId = hizmet.KlinikId;

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Hizmet>.Basari(mevcut, "Hizmet basariyla guncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id)
    {
        if (id <= 0)
        {
            return ServisSonucu.Hata("Gecersiz hizmet kimligi.");
        }

        Hizmet? mevcut = await _baglam.Hizmetler.FindAsync(id);
        if (mevcut == null)
        {
            return ServisSonucu.Hata("Silinecek hizmet bulunamadi.");
        }

        bool randevudaKullaniliyor = await _baglam.Randevular.AnyAsync(r => r.HizmetId == id);
        if (randevudaKullaniliyor)
        {
            return ServisSonucu.Hata("Bu hizmete ait randevu kayitlari oldugu icin silinemez.");
        }

        _baglam.Hizmetler.Remove(mevcut);
        await _baglam.SaveChangesAsync();
        return ServisSonucu.Basari("Hizmet basariyla silindi.");
    }

    private async Task<ServisSonucu> DogrulaAsync(Hizmet? hizmet)
    {
        if (hizmet == null)
        {
            return ServisSonucu.Hata("Hizmet bilgisi bos olamaz.");
        }

        if (string.IsNullOrWhiteSpace(hizmet.Ad))
        {
            return ServisSonucu.Hata("Hizmet adi bos birakilamaz.");
        }

        if (hizmet.SureDakika <= 0 || hizmet.SureDakika > 480)
        {
            return ServisSonucu.Hata("Hizmet suresi 1 ile 480 dakika arasinda olmalidir.");
        }

        if (hizmet.Ucret < 0)
        {
            return ServisSonucu.Hata("Hizmet ucreti negatif olamaz.");
        }

        bool klinikVar = await _baglam.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId);
        if (!klinikVar)
        {
            return ServisSonucu.Hata("Secilen klinik bulunamadi.");
        }

        return ServisSonucu.Basari();
    }
}
