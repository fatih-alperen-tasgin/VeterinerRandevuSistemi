using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class RandevuServisi : IRandevuServisi
{
    public const string DurumBekliyor = "Bekliyor";
    public const string DurumOnaylandi = "Onaylandi";
    public const string DurumReddedildi = "Reddedildi";
    public const string DurumTamamlandi = "Tamamlandi";
    public const string DurumIptalEdildi = "IptalEdildi";

    private static readonly string[] GecerliDurumlar =
    [
        DurumBekliyor,
        DurumOnaylandi,
        DurumReddedildi,
        DurumTamamlandi,
        DurumIptalEdildi
    ];

    private readonly VeritabaniBaglami _baglam;

    public RandevuServisi(VeritabaniBaglami baglam)
    {
        _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
    }

    public async Task<List<Randevu>> KullaniciyaGoreGetirAsync(
        string kullaniciId,
        bool yoneticiMi = false,
        bool veterinerMi = false)
    {
        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return new List<Randevu>();
        }

        IQueryable<Randevu> sorgu = _baglam.Randevular
            .AsNoTracking()
            .Include(r => r.Klinik)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim);

        if (!yoneticiMi)
        {
            if (veterinerMi)
            {
                sorgu = sorgu.Where(r => r.VeterinerHekim != null && r.VeterinerHekim.KullaniciId == kullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipKullaniciId == kullaniciId);
            }
        }

        return await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
    }

    public async Task<Randevu?> IdIleGetirAsync(
        int id,
        string kullaniciId,
        bool yoneticiMi = false,
        bool veterinerMi = false)
    {
        if (id <= 0 || (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return null;
        }

        IQueryable<Randevu> sorgu = _baglam.Randevular
            .AsNoTracking()
            .Include(r => r.Klinik)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim);

        if (!yoneticiMi)
        {
            if (veterinerMi)
            {
                sorgu = sorgu.Where(r => r.VeterinerHekim != null && r.VeterinerHekim.KullaniciId == kullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipKullaniciId == kullaniciId);
            }
        }

        return await sorgu.FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<UygunSaatBilgisi>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        List<UygunSaatBilgisi> uygunSaatler = new List<UygunSaatBilgisi>();
        if (hizmetId <= 0 || tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return uygunSaatler;
        }

        Hizmet? hizmet = await _baglam.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null || hizmet.SureDakika <= 0)
        {
            return uygunSaatler;
        }

        List<VeterinerHekim> hekimler = await _baglam.VeterinerHekimler
            .AsNoTracking()
            .Where(h => h.KlinikId == hizmet.KlinikId)
            .OrderBy(h => h.AdSoyad)
            .ToListAsync();

        DateTime gunBaslangici = tarih.ToDateTime(TimeOnly.MinValue);
        DateTime gunBitisi = gunBaslangici.AddDays(1);

        List<Randevu> gununRandevulari = await _baglam.Randevular
            .AsNoTracking()
            .Where(r => r.BaslangicZamani >= gunBaslangici
                     && r.BaslangicZamani < gunBitisi
                     && r.Durum != DurumReddedildi
                     && r.Durum != DurumIptalEdildi)
            .ToListAsync();

        DateTime simdi = DateTime.Now;

        foreach (VeterinerHekim hekim in hekimler)
        {
            List<Randevu> hekimRandevulari = gununRandevulari
                .Where(r => r.VeterinerHekimId == hekim.Id)
                .ToList();

            DateTime adayBaslangicZamani = tarih.ToDateTime(hekim.CalismaBaslangic);
            DateTime calismaBitisZamani = tarih.ToDateTime(hekim.CalismaBitis);

            while (adayBaslangicZamani.AddMinutes(hizmet.SureDakika) <= calismaBitisZamani)
            {
                DateTime adayBitisZamani = adayBaslangicZamani.AddMinutes(hizmet.SureDakika);

                if (adayBaslangicZamani > simdi)
                {
                    bool cakismaVar = hekimRandevulari.Any(r =>
                        r.BaslangicZamani < adayBitisZamani && adayBaslangicZamani < r.BitisZamani);

                    if (!cakismaVar)
                    {
                        uygunSaatler.Add(new UygunSaatBilgisi
                        {
                            VeterinerHekimId = hekim.Id,
                            HekimAdSoyad = hekim.AdSoyad,
                            UzmanlikAlani = hekim.UzmanlikAlani,
                            Tarih = tarih,
                            BaslangicSaati = TimeOnly.FromDateTime(adayBaslangicZamani),
                            BitisSaati = TimeOnly.FromDateTime(adayBitisZamani)
                        });
                    }
                }

                adayBaslangicZamani = adayBitisZamani;
            }
        }

        return uygunSaatler;
    }

    public async Task<ServisSonucu<Randevu>> OlusturAsync(
        int evcilHayvanId,
        int hizmetId,
        int veterinerHekimId,
        DateTime randevuTarihi,
        string kullaniciId,
        bool yoneticiMi = false)
    {
        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanici kimligi dogrulanamadi.");
        }

        if (randevuTarihi <= DateTime.Now)
        {
            return ServisSonucu<Randevu>.Hata("Gecmis bir tarih veya saate randevu olusturulamaz.");
        }

        EvcilHayvan? hayvan = await _baglam.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

        if (hayvan == null)
        {
            return ServisSonucu<Randevu>.Hata("Secilen evcil hayvan bulunamadi.");
        }

        if (!yoneticiMi && hayvan.SahipKullaniciId != kullaniciId)
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi evcil hayvaniniz icin randevu alabilirsiniz.");
        }

        Hizmet? hizmet = await _baglam.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null || hizmet.SureDakika <= 0)
        {
            return ServisSonucu<Randevu>.Hata("Secilen hizmet bulunamadi.");
        }

        VeterinerHekim? hekim = await _baglam.VeterinerHekimler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == veterinerHekimId);

        if (hekim == null)
        {
            return ServisSonucu<Randevu>.Hata("Secilen veteriner hekim bulunamadi.");
        }

        if (hekim.KlinikId != hizmet.KlinikId)
        {
            return ServisSonucu<Randevu>.Hata("Secilen hekim bu hizmeti sunan klinikte gorev yapmamaktadir.");
        }

        DateTime yeniBitis = randevuTarihi.AddMinutes(hizmet.SureDakika);
        if (yeniBitis.Date != randevuTarihi.Date)
        {
            return ServisSonucu<Randevu>.Hata("Randevu suresi gun sonunu asamaz.");
        }

        TimeOnly baslangicSaati = TimeOnly.FromDateTime(randevuTarihi);
        TimeOnly bitisSaati = TimeOnly.FromDateTime(yeniBitis);

        if (baslangicSaati < hekim.CalismaBaslangic || bitisSaati > hekim.CalismaBitis)
        {
            return ServisSonucu<Randevu>.Hata(
                $"Secilen saat hekimin calisma araligi ({hekim.CalismaBaslangic:HH:mm} - {hekim.CalismaBitis:HH:mm}) disindadir.");
        }

        DateTime gunBaslangici = randevuTarihi.Date;
        DateTime gunBitisi = gunBaslangici.AddDays(1);

        List<Randevu> hekimRandevulari = await _baglam.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerHekimId == veterinerHekimId
                     && r.BaslangicZamani >= gunBaslangici
                     && r.BaslangicZamani < gunBitisi
                     && r.Durum != DurumReddedildi
                     && r.Durum != DurumIptalEdildi)
            .ToListAsync();

        bool cakismaVar = hekimRandevulari.Any(r =>
            r.BaslangicZamani < yeniBitis && randevuTarihi < r.BitisZamani);

        if (cakismaVar)
        {
            return ServisSonucu<Randevu>.Hata(
                "Secilen tarih ve saatte hekimin baska bir randevusu ile cakisma bulunmaktadir.");
        }

        Randevu yeniRandevu = new Randevu
        {
            KlinikId = hizmet.KlinikId,
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerHekimId = hekim.Id,
            BaslangicZamani = randevuTarihi,
            BitisZamani = yeniBitis,
            Ucret = hizmet.Ucret,
            Durum = DurumBekliyor,
            MuayeneNotu = null
        };

        _baglam.Randevular.Add(yeniRandevu);
        await _baglam.SaveChangesAsync();

        return ServisSonucu<Randevu>.Basari(yeniRandevu, "Randevu 'Bekliyor' durumunda olusturuldu.");
    }

    public async Task<ServisSonucu<Randevu>> DurumGuncelleAsync(
        int randevuId,
        string yeniDurum,
        string kullaniciId,
        bool yoneticiMi = false)
    {
        if (randevuId <= 0 || string.IsNullOrWhiteSpace(yeniDurum))
        {
            return ServisSonucu<Randevu>.Hata("Gecersiz randevu veya durum bilgisi.");
        }

        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanici kimligi dogrulanamadi.");
        }

        string temizDurum = yeniDurum.Trim();
        if (!GecerliDurumlar.Contains(temizDurum))
        {
            return ServisSonucu<Randevu>.Hata("Gecersiz randevu durumu.");
        }

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.VeterinerHekim)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadi.");
        }

        if (!yoneticiMi && (mevcut.VeterinerHekim == null || mevcut.VeterinerHekim.KullaniciId != kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevularinizin durumunu degistirebilirsiniz.");
        }

        mevcut.Durum = temizDurum;
        await _baglam.SaveChangesAsync();

        return ServisSonucu<Randevu>.Basari(mevcut, $"Randevu durumu '{temizDurum}' olarak guncellendi.");
    }

    public async Task<ServisSonucu<Randevu>> MuayeneNotuGuncelleAsync(
        int randevuId,
        string muayeneNotu,
        string kullaniciId,
        bool yoneticiMi = false)
    {
        if (randevuId <= 0)
        {
            return ServisSonucu<Randevu>.Hata("Gecersiz randevu kimligi.");
        }

        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanici kimligi dogrulanamadi.");
        }

        if (string.IsNullOrWhiteSpace(muayeneNotu))
        {
            return ServisSonucu<Randevu>.Hata("Muayene notu bos birakilamaz.");
        }

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.VeterinerHekim)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadi.");
        }

        if (!yoneticiMi && (mevcut.VeterinerHekim == null || mevcut.VeterinerHekim.KullaniciId != kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevulariniza muayene notu ekleyebilirsiniz.");
        }

        mevcut.MuayeneNotu = muayeneNotu.Trim();
        if (mevcut.Durum == DurumOnaylandi)
        {
            mevcut.Durum = DurumTamamlandi;
        }

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Randevu>.Basari(mevcut, "Muayene notu kaydedildi.");
    }

    public async Task<ServisSonucu> SilAsync(int randevuId, string kullaniciId, bool yoneticiMi = false)
    {
        if (randevuId <= 0 || (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return ServisSonucu.Hata("Gecersiz istek.");
        }

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu.Hata("Silinecek randevu bulunamadi.");
        }

        if (!yoneticiMi && (mevcut.EvcilHayvan == null || mevcut.EvcilHayvan.SahipKullaniciId != kullaniciId))
        {
            return ServisSonucu.Hata("Bu randevuyu silme yetkiniz yok.");
        }

        _baglam.Randevular.Remove(mevcut);
        await _baglam.SaveChangesAsync();
        return ServisSonucu.Basari("Randevu silindi.");
    }
}
