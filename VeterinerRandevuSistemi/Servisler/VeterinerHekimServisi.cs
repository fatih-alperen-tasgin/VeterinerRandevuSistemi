using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class VeterinerHekimServisi : IVeterinerHekimServisi
{
    private readonly VeritabaniBaglami _baglam;

    public VeterinerHekimServisi(VeritabaniBaglami baglam)
    {
        _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
    }

    public async Task<List<VeterinerHekim>> TumunuGetirAsync(int? klinikId = null, string? uzmanlikFiltresi = null)
    {
        IQueryable<VeterinerHekim> sorgu = _baglam.VeterinerHekimler
            .AsNoTracking()
            .Include(h => h.Klinik);

        if (klinikId.HasValue && klinikId.Value > 0)
        {
            sorgu = sorgu.Where(h => h.KlinikId == klinikId.Value);
        }

        if (!string.IsNullOrWhiteSpace(uzmanlikFiltresi))
        {
            string aranan = uzmanlikFiltresi.Trim().ToLower();
            sorgu = sorgu.Where(h => h.UzmanlikAlani.ToLower().Contains(aranan));
        }

        return await sorgu.OrderBy(h => h.AdSoyad).ToListAsync();
    }

    public async Task<VeterinerHekim?> IdIleGetirAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _baglam.VeterinerHekimler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<VeterinerHekim?> KullaniciIdIleGetirAsync(string kullaniciId)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return null;
        }

        string temizKullaniciId = kullaniciId.Trim();
        return await _baglam.VeterinerHekimler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.KullaniciId == temizKullaniciId);
    }

    public async Task<ServisSonucu<VeterinerHekim>> OlusturAsync(VeterinerHekim hekim)
    {
        ServisSonucu dogrulama = await DogrulaAsync(hekim);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<VeterinerHekim>.Hata(dogrulama.Mesaj);
        }

        hekim.AdSoyad = hekim.AdSoyad.Trim();
        hekim.UzmanlikAlani = hekim.UzmanlikAlani.Trim();
        hekim.KullaniciId = string.IsNullOrWhiteSpace(hekim.KullaniciId) ? null : hekim.KullaniciId.Trim();

        _baglam.VeterinerHekimler.Add(hekim);
        await _baglam.SaveChangesAsync();

        return ServisSonucu<VeterinerHekim>.Basari(hekim, "Veteriner hekim basariyla eklendi.");
    }

    public async Task<ServisSonucu<VeterinerHekim>> GuncelleAsync(VeterinerHekim hekim)
    {
        if (hekim == null || hekim.Id <= 0)
        {
            return ServisSonucu<VeterinerHekim>.Hata("Gecersiz hekim bilgisi.");
        }

        ServisSonucu dogrulama = await DogrulaAsync(hekim);
        if (!dogrulama.Basarili)
        {
            return ServisSonucu<VeterinerHekim>.Hata(dogrulama.Mesaj);
        }

        VeterinerHekim? mevcut = await _baglam.VeterinerHekimler.FindAsync(hekim.Id);
        if (mevcut == null)
        {
            return ServisSonucu<VeterinerHekim>.Hata("Guncellenecek veteriner hekim bulunamadi.");
        }

        mevcut.AdSoyad = hekim.AdSoyad.Trim();
        mevcut.UzmanlikAlani = hekim.UzmanlikAlani.Trim();
        mevcut.CalismaBaslangic = hekim.CalismaBaslangic;
        mevcut.CalismaBitis = hekim.CalismaBitis;
        mevcut.KlinikId = hekim.KlinikId;
        mevcut.KullaniciId = string.IsNullOrWhiteSpace(hekim.KullaniciId) ? null : hekim.KullaniciId.Trim();

        await _baglam.SaveChangesAsync();
        return ServisSonucu<VeterinerHekim>.Basari(mevcut, "Veteriner hekim basariyla guncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id)
    {
        if (id <= 0)
        {
            return ServisSonucu.Hata("Gecersiz hekim kimligi.");
        }

        VeterinerHekim? mevcut = await _baglam.VeterinerHekimler.FindAsync(id);
        if (mevcut == null)
        {
            return ServisSonucu.Hata("Silinecek veteriner hekim bulunamadi.");
        }

        bool randevusuVar = await _baglam.Randevular.AnyAsync(r => r.VeterinerHekimId == id);
        if (randevusuVar)
        {
            return ServisSonucu.Hata("Bu hekime ait randevu kayitlari oldugu icin silinemez.");
        }

        _baglam.VeterinerHekimler.Remove(mevcut);
        await _baglam.SaveChangesAsync();
        return ServisSonucu.Basari("Veteriner hekim basariyla silindi.");
    }

    private async Task<ServisSonucu> DogrulaAsync(VeterinerHekim? hekim)
    {
        if (hekim == null)
        {
            return ServisSonucu.Hata("Hekim bilgisi bos olamaz.");
        }

        if (string.IsNullOrWhiteSpace(hekim.AdSoyad))
        {
            return ServisSonucu.Hata("Hekim ad soyad alani bos birakilamaz.");
        }

        if (hekim.AdSoyad.Any(char.IsDigit))
        {
            return ServisSonucu.Hata("Hekim ad soyad alani rakam iceremez.");
        }

        if (string.IsNullOrWhiteSpace(hekim.UzmanlikAlani))
        {
            return ServisSonucu.Hata("Uzmanlik alani bos birakilamaz.");
        }

        if (hekim.CalismaBaslangic >= hekim.CalismaBitis)
        {
            return ServisSonucu.Hata("Calisma baslangic saati bitis saatinden once olmalidir.");
        }

        Klinik? klinik = await _baglam.Klinikler.AsNoTracking().FirstOrDefaultAsync(k => k.Id == hekim.KlinikId);
        if (klinik == null)
        {
            return ServisSonucu.Hata("Secilen klinik bulunamadi.");
        }

        if (hekim.CalismaBaslangic < klinik.AcilisSaati || hekim.CalismaBitis > klinik.KapanisSaati)
        {
            return ServisSonucu.Hata(
                $"Hekim calisma saatleri klinik saatleri ({klinik.AcilisSaati:HH:mm} - {klinik.KapanisSaati:HH:mm}) icinde olmalidir.");
        }

        return ServisSonucu.Basari();
    }
}
