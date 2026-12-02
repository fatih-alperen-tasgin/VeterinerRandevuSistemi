using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class KlinikServisi : IKlinikServisi
{
    private readonly VeritabaniBaglami _baglam;

    public KlinikServisi(VeritabaniBaglami baglam)
    {
        _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
    }

    public async Task<List<Klinik>> TumunuGetirAsync()
    {
        return await _baglam.Klinikler
            .AsNoTracking()
            .OrderBy(k => k.Ad)
            .ToListAsync();
    }

    public async Task<Klinik?> IdIleGetirAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _baglam.Klinikler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);
    }

    public async Task<ServisSonucu<Klinik>> OlusturAsync(Klinik klinik)
    {
        ServisSonucu dogrulama = Dogrula(klinik);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<Klinik>.Hata(dogrulama.Mesaj);
        }

        Temizle(klinik);
        _baglam.Klinikler.Add(klinik);
        await _baglam.SaveChangesAsync();

        return ServisSonucu<Klinik>.Basari(klinik, "Klinik basariyla olusturuldu.");
    }

    public async Task<ServisSonucu<Klinik>> GuncelleAsync(Klinik klinik)
    {
        if (klinik == null || klinik.Id <= 0)
        {
            return ServisSonucu<Klinik>.Hata("Gecersiz klinik bilgisi.");
        }

        ServisSonucu dogrulama = Dogrula(klinik);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<Klinik>.Hata(dogrulama.Mesaj);
        }

        Klinik? mevcut = await _baglam.Klinikler.FindAsync(klinik.Id);
        if (mevcut == null)
        {
            return ServisSonucu<Klinik>.Hata("Guncellenecek klinik bulunamadi.");
        }

        Temizle(klinik);
        mevcut.Ad = klinik.Ad;
        mevcut.Adres = klinik.Adres;
        mevcut.Telefon = klinik.Telefon;
        mevcut.AcilisSaati = klinik.AcilisSaati;
        mevcut.KapanisSaati = klinik.KapanisSaati;

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Klinik>.Basari(mevcut, "Klinik basariyla guncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id)
    {
        if (id <= 0)
        {
            return ServisSonucu.Hata("Gecersiz klinik kimligi.");
        }

        Klinik? mevcut = await _baglam.Klinikler.FindAsync(id);
        if (mevcut == null)
        {
            return ServisSonucu.Hata("Silinecek klinik bulunamadi.");
        }

        bool bagliHekimVar = await _baglam.VeterinerHekimler.AnyAsync(h => h.KlinikId == id);
        bool bagliHizmetVar = await _baglam.Hizmetler.AnyAsync(h => h.KlinikId == id);
        bool bagliRandevuVar = await _baglam.Randevular.AnyAsync(r => r.KlinikId == id);
        if (bagliHekimVar || bagliHizmetVar || bagliRandevuVar)
        {
            return ServisSonucu.Hata("Bu klinige bagli hekim, hizmet veya randevu kayitlari oldugu icin silinemez.");
        }

        _baglam.Klinikler.Remove(mevcut);
        await _baglam.SaveChangesAsync();
        return ServisSonucu.Basari("Klinik basariyla silindi.");
    }

    private static ServisSonucu Dogrula(Klinik? klinik)
    {
        if (klinik == null)
        {
            return ServisSonucu.Hata("Klinik bilgisi bos olamaz.");
        }

        if (string.IsNullOrWhiteSpace(klinik.Ad))
        {
            return ServisSonucu.Hata("Klinik adi bos birakilamaz.");
        }

        if (string.IsNullOrWhiteSpace(klinik.Adres))
        {
            return ServisSonucu.Hata("Klinik adresi bos birakilamaz.");
        }

        if (string.IsNullOrWhiteSpace(klinik.Telefon))
        {
            return ServisSonucu.Hata("Telefon numarasi bos birakilamaz.");
        }

        if (klinik.AcilisSaati >= klinik.KapanisSaati)
        {
            return ServisSonucu.Hata("Acilis saati kapanis saatinden once olmalidir.");
        }

        return ServisSonucu.Basari();
    }

    private static void Temizle(Klinik klinik)
    {
        klinik.Ad = klinik.Ad.Trim();
        klinik.Adres = klinik.Adres?.Trim();
        klinik.Telefon = klinik.Telefon?.Trim();
    }
}
