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

    public const string TalepDurumBekliyor = "TalepBekliyor";
    public const string TalepDurumOnaylandi = "TalepOnaylandi";
    public const string TalepDurumReddedildi = "TalepReddedildi";

    public const int TalepAciklamaEnAzUzunluk = 5;
    public const int TalepAciklamaEnCokUzunluk = 500;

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

    public Task<List<Randevu>> KullaniciyaGoreGetirAsync(
        string kullaniciId,
        bool yoneticiMi = false,
        bool veterinerMi = false)
    {
        return KullaniciyaGoreGetirAsync(kullaniciId, yoneticiMi, veterinerMi, null, null, null);
    }

    public async Task<List<Randevu>> KullaniciyaGoreGetirAsync(
        string kullaniciId,
        bool yoneticiMi,
        bool veterinerMi,
        string? durum,
        int? klinikId,
        int? veterinerHekimId)
    {
        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return new List<Randevu>();
        }

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;
        IQueryable<Randevu> sorgu = RandevuSorgusuOlustur();

        if (!yoneticiMi)
        {
            if (veterinerMi)
            {
                sorgu = sorgu.Where(r => r.VeterinerHekim != null && r.VeterinerHekim.KullaniciId == temizKullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipKullaniciId == temizKullaniciId);
            }
        }

        // Durum, klinik ve hekim filtreleri sunucu tarafinda AND mantigiyla birlikte uygulanir.
        if (!string.IsNullOrWhiteSpace(durum))
        {
            string temizDurum = durum.Trim();
            sorgu = sorgu.Where(r => r.Durum == temizDurum);
        }

        if (klinikId.HasValue && klinikId.Value > 0)
        {
            int seciliKlinikId = klinikId.Value;
            sorgu = sorgu.Where(r => r.KlinikId == seciliKlinikId);
        }

        if (veterinerHekimId.HasValue && veterinerHekimId.Value > 0)
        {
            int seciliHekimId = veterinerHekimId.Value;
            sorgu = sorgu.Where(r => r.VeterinerHekimId == seciliHekimId);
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

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;
        IQueryable<Randevu> sorgu = RandevuSorgusuOlustur();

        if (!yoneticiMi)
        {
            if (veterinerMi)
            {
                sorgu = sorgu.Where(r => r.VeterinerHekim != null && r.VeterinerHekim.KullaniciId == temizKullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipKullaniciId == temizKullaniciId);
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
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null || hizmet.SureDakika <= 0 || hizmet.Klinik == null)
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
            TimeOnly etkiliBaslangic = hekim.CalismaBaslangic > hizmet.Klinik.AcilisSaati
                ? hekim.CalismaBaslangic
                : hizmet.Klinik.AcilisSaati;

            TimeOnly etkiliBitis = hekim.CalismaBitis < hizmet.Klinik.KapanisSaati
                ? hekim.CalismaBitis
                : hizmet.Klinik.KapanisSaati;

            if (etkiliBaslangic >= etkiliBitis)
            {
                continue;
            }

            List<Randevu> hekimRandevulari = gununRandevulari
                .Where(r => r.VeterinerHekimId == hekim.Id)
                .ToList();

            DateTime adayBaslangicZamani = tarih.ToDateTime(etkiliBaslangic);
            DateTime calismaBitisZamani = tarih.ToDateTime(etkiliBitis);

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
            return ServisSonucu<Randevu>.Hata("Kullanıcı kimliği doğrulanamadı.");
        }

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;

        ServisSonucu<EvcilHayvan> hayvanSonucu = await EvcilHayvanSahipliginiDogrulaAsync(
            evcilHayvanId,
            temizKullaniciId,
            yoneticiMi);

        if (!hayvanSonucu.Basarili || hayvanSonucu.Veri == null)
        {
            return ServisSonucu<Randevu>.Hata(hayvanSonucu.Mesaj);
        }

        ServisSonucu<DogrulanmisRandevuPlani> planSonucu = await RandevuPlaniniDogrulaAsync(
            hizmetId,
            veterinerHekimId,
            randevuTarihi,
            haricRandevuId: null);

        if (!planSonucu.Basarili || planSonucu.Veri == null)
        {
            return ServisSonucu<Randevu>.Hata(planSonucu.Mesaj);
        }

        DogrulanmisRandevuPlani plan = planSonucu.Veri;

        Randevu yeniRandevu = new Randevu
        {
            KlinikId = plan.Hizmet.KlinikId,
            EvcilHayvanId = hayvanSonucu.Veri.Id,
            HizmetId = plan.Hizmet.Id,
            VeterinerHekimId = plan.Hekim.Id,
            BaslangicZamani = randevuTarihi,
            BitisZamani = plan.BitisZamani,
            Ucret = plan.Ucret,
            Durum = DurumBekliyor,
            MuayeneNotu = null
        };

        _baglam.Randevular.Add(yeniRandevu);
        await _baglam.SaveChangesAsync();

        return ServisSonucu<Randevu>.Basari(yeniRandevu, "Randevu 'Bekliyor' durumunda oluşturuldu.");
    }

    public async Task<ServisSonucu<Randevu>> BekleyenRandevuDuzenleAsync(
        int randevuId,
        int evcilHayvanId,
        int hizmetId,
        int veterinerHekimId,
        DateTime randevuTarihi,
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

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Duzenlenecek randevu bulunamadi.");
        }

        if (!yoneticiMi && (mevcut.EvcilHayvan == null || mevcut.EvcilHayvan.SahipKullaniciId != temizKullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevularinizi duzenleyebilirsiniz.");
        }

        if (!yoneticiMi && !string.IsNullOrWhiteSpace(mevcut.MuayeneNotu))
        {
            return ServisSonucu<Randevu>.Hata("Muayene notu girilmis randevular uye tarafindan duzenlenemez.");
        }

        if (mevcut.Durum != DurumBekliyor)
        {
            return ServisSonucu<Randevu>.Hata("Yalnizca 'Bekliyor' durumundaki randevular dogrudan duzenlenebilir.");
        }

        ServisSonucu<EvcilHayvan> hayvanSonucu = await EvcilHayvanSahipliginiDogrulaAsync(
            evcilHayvanId,
            temizKullaniciId,
            yoneticiMi);

        if (!hayvanSonucu.Basarili || hayvanSonucu.Veri == null)
        {
            return ServisSonucu<Randevu>.Hata(hayvanSonucu.Mesaj);
        }

        ServisSonucu<DogrulanmisRandevuPlani> planSonucu = await RandevuPlaniniDogrulaAsync(
            hizmetId,
            veterinerHekimId,
            randevuTarihi,
            haricRandevuId: mevcut.Id);

        if (!planSonucu.Basarili || planSonucu.Veri == null)
        {
            return ServisSonucu<Randevu>.Hata(planSonucu.Mesaj);
        }

        DogrulanmisRandevuPlani plan = planSonucu.Veri;

        mevcut.KlinikId = plan.Hizmet.KlinikId;
        mevcut.EvcilHayvanId = hayvanSonucu.Veri.Id;
        mevcut.HizmetId = plan.Hizmet.Id;
        mevcut.VeterinerHekimId = plan.Hekim.Id;
        mevcut.BaslangicZamani = randevuTarihi;
        mevcut.BitisZamani = plan.BitisZamani;
        mevcut.Ucret = plan.Ucret;

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Randevu>.Basari(mevcut, "Randevu bilgileri başarıyla güncellendi.");
    }

    public async Task<ServisSonucu<Randevu>> DegisiklikTalebiOlusturAsync(
        int randevuId,
        int talepEdilenHizmetId,
        int talepEdilenVeterinerHekimId,
        DateTime talepEdilenBaslangicZamani,
        string degisiklikTalepAciklamasi,
        string kullaniciId)
    {
        if (randevuId <= 0)
        {
            return ServisSonucu<Randevu>.Hata("Geçersiz randevu kimliği.");
        }

        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanıcı kimliği doğrulanamadı.");
        }

        string temizAciklama = degisiklikTalepAciklamasi?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(temizAciklama))
        {
            return ServisSonucu<Randevu>.Hata("Değişiklik talebi açıklaması boş bırakılamaz.");
        }

        if (temizAciklama.Length < TalepAciklamaEnAzUzunluk || temizAciklama.Length > TalepAciklamaEnCokUzunluk)
        {
            return ServisSonucu<Randevu>.Hata(
                $"Değişiklik talebi açıklaması en az {TalepAciklamaEnAzUzunluk}, en fazla {TalepAciklamaEnCokUzunluk} karakter olmalıdır.");
        }

        string temizKullaniciId = kullaniciId.Trim();

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadı.");
        }

        if (mevcut.EvcilHayvan == null || mevcut.EvcilHayvan.SahipKullaniciId != temizKullaniciId)
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevularınız için değişiklik talebi oluşturabilirsiniz.");
        }

        if (mevcut.Durum != DurumOnaylandi)
        {
            return ServisSonucu<Randevu>.Hata("Yalnızca onaylanmış randevular için değişiklik talebi oluşturulabilir.");
        }

        if (mevcut.DegisiklikTalepDurumu == TalepDurumBekliyor)
        {
            return ServisSonucu<Randevu>.Hata("Bu randevu için zaten onay bekleyen bir değişiklik talebi bulunmaktadır.");
        }

        if (mevcut.HizmetId == talepEdilenHizmetId
            && mevcut.VeterinerHekimId == talepEdilenVeterinerHekimId
            && mevcut.BaslangicZamani == talepEdilenBaslangicZamani)
        {
            return ServisSonucu<Randevu>.Hata("Değişiklik talebi mevcut randevu bilgilerinden farklı olmalıdır.");
        }

        ServisSonucu<DogrulanmisRandevuPlani> planSonucu = await RandevuPlaniniDogrulaAsync(
            talepEdilenHizmetId,
            talepEdilenVeterinerHekimId,
            talepEdilenBaslangicZamani,
            haricRandevuId: mevcut.Id);

        if (!planSonucu.Basarili || planSonucu.Veri == null)
        {
            return ServisSonucu<Randevu>.Hata(planSonucu.Mesaj);
        }

        DogrulanmisRandevuPlani plan = planSonucu.Veri;

        // Onaylanana kadar asil randevu bilgileri degistirilmez.
        mevcut.TalepEdilenHizmetId = plan.Hizmet.Id;
        mevcut.TalepEdilenVeterinerHekimId = plan.Hekim.Id;
        mevcut.TalepEdilenBaslangicZamani = talepEdilenBaslangicZamani;
        mevcut.DegisiklikTalepAciklamasi = temizAciklama;
        mevcut.DegisiklikTalepDurumu = TalepDurumBekliyor;

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Randevu>.Basari(mevcut, "Değişiklik talebiniz oluşturuldu ve onay bekliyor.");
    }

    public async Task<ServisSonucu<Randevu>> DegisiklikTalebiniOnaylaAsync(
        int randevuId,
        string kullaniciId,
        bool yoneticiMi = false)
    {
        if (randevuId <= 0)
        {
            return ServisSonucu<Randevu>.Hata("Geçersiz randevu kimliği.");
        }

        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanıcı kimliği doğrulanamadı.");
        }

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.VeterinerHekim)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadı.");
        }

        if (!yoneticiMi && (mevcut.VeterinerHekim == null || mevcut.VeterinerHekim.KullaniciId != temizKullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevularınıza gelen değişiklik taleplerini onaylayabilirsiniz.");
        }

        if (mevcut.Durum != DurumOnaylandi)
        {
            return ServisSonucu<Randevu>.Hata("Yalnızca onaylanmış randevulardaki değişiklik talepleri onaylanabilir.");
        }

        if (mevcut.DegisiklikTalepDurumu != TalepDurumBekliyor)
        {
            return ServisSonucu<Randevu>.Hata("Bu randevu için onay bekleyen bir değişiklik talebi bulunmamaktadır.");
        }

        if (!mevcut.TalepEdilenHizmetId.HasValue
            || !mevcut.TalepEdilenVeterinerHekimId.HasValue
            || !mevcut.TalepEdilenBaslangicZamani.HasValue)
        {
            return ServisSonucu<Randevu>.Hata("Değişiklik talebi bilgileri eksik olduğu için onaylanamadı.");
        }

        DateTime talepBaslangic = mevcut.TalepEdilenBaslangicZamani.Value;
        ServisSonucu<DogrulanmisRandevuPlani> planSonucu = await RandevuPlaniniDogrulaAsync(
            mevcut.TalepEdilenHizmetId.Value,
            mevcut.TalepEdilenVeterinerHekimId.Value,
            talepBaslangic,
            haricRandevuId: mevcut.Id);

        if (!planSonucu.Basarili || planSonucu.Veri == null)
        {
            return ServisSonucu<Randevu>.Hata(planSonucu.Mesaj);
        }

        DogrulanmisRandevuPlani plan = planSonucu.Veri;

        mevcut.KlinikId = plan.Hizmet.KlinikId;
        mevcut.HizmetId = plan.Hizmet.Id;
        mevcut.VeterinerHekimId = plan.Hekim.Id;
        mevcut.BaslangicZamani = talepBaslangic;
        mevcut.BitisZamani = plan.BitisZamani;
        mevcut.Ucret = plan.Ucret;
        mevcut.DegisiklikTalepDurumu = TalepDurumOnaylandi;

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Randevu>.Basari(mevcut, "Değişiklik talebi onaylandı ve randevu bilgileri güncellendi.");
    }

    public async Task<ServisSonucu<Randevu>> DegisiklikTalebiniReddetAsync(
        int randevuId,
        string kullaniciId,
        bool yoneticiMi = false)
    {
        if (randevuId <= 0)
        {
            return ServisSonucu<Randevu>.Hata("Geçersiz randevu kimliği.");
        }

        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanıcı kimliği doğrulanamadı.");
        }

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.VeterinerHekim)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadı.");
        }

        if (!yoneticiMi && (mevcut.VeterinerHekim == null || mevcut.VeterinerHekim.KullaniciId != temizKullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevularınıza gelen değişiklik taleplerini reddedebilirsiniz.");
        }

        if (mevcut.DegisiklikTalepDurumu != TalepDurumBekliyor)
        {
            return ServisSonucu<Randevu>.Hata("Bu randevu için onay bekleyen bir değişiklik talebi bulunmamaktadır.");
        }

        // Red durumunda asil randevu tarih, saat, hizmet, hekim ve ucret bilgileri korunur.
        mevcut.DegisiklikTalepDurumu = TalepDurumReddedildi;

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Randevu>.Basari(mevcut, "Değişiklik talebi reddedildi; mevcut randevu bilgileri korundu.");
    }

    public async Task<ServisSonucu<Randevu>> DurumGuncelleAsync(
        int randevuId,
        string yeniDurum,
        string kullaniciId,
        bool yoneticiMi = false)
    {
        if (randevuId <= 0 || string.IsNullOrWhiteSpace(yeniDurum))
        {
            return ServisSonucu<Randevu>.Hata("Geçersiz randevu veya durum bilgisi.");
        }

        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanıcı kimliği doğrulanamadı.");
        }

        string temizDurum = yeniDurum.Trim();
        if (!GecerliDurumlar.Contains(temizDurum))
        {
            return ServisSonucu<Randevu>.Hata("Geçersiz randevu durumu.");
        }

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.VeterinerHekim)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadı.");
        }

        if (!yoneticiMi && (mevcut.VeterinerHekim == null || mevcut.VeterinerHekim.KullaniciId != temizKullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevularınızın durumunu değiştirebilirsiniz.");
        }

        mevcut.Durum = temizDurum;
        await _baglam.SaveChangesAsync();

        return ServisSonucu<Randevu>.Basari(mevcut, $"Randevu durumu '{temizDurum}' olarak güncellendi.");
    }

    public async Task<ServisSonucu<Randevu>> UyeRandevuIptalEtAsync(
        int randevuId,
        string kullaniciId)
    {
        if (randevuId <= 0)
        {
            return ServisSonucu<Randevu>.Hata("Gecersiz randevu kimligi.");
        }

        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanici kimligi dogrulanamadi.");
        }

        string temizKullaniciId = kullaniciId.Trim();

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadi.");
        }

        if (mevcut.EvcilHayvan == null || mevcut.EvcilHayvan.SahipKullaniciId != temizKullaniciId)
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevunuzu iptal edebilirsiniz.");
        }

        if (mevcut.Durum == DurumTamamlandi ||
            mevcut.Durum == DurumReddedildi ||
            mevcut.Durum == DurumIptalEdildi)
        {
            return ServisSonucu<Randevu>.Hata("Tamamlanmis, reddedilmis veya zaten iptal edilmis randevu iptal edilemez.");
        }

        mevcut.Durum = DurumIptalEdildi;
        await _baglam.SaveChangesAsync();

        return ServisSonucu<Randevu>.Basari(mevcut, "Randevu basariyla iptal edildi.");
    }

    public async Task<ServisSonucu<Randevu>> MuayeneNotuGuncelleAsync(
        int randevuId,
        string muayeneNotu,
        string kullaniciId,
        bool yoneticiMi = false)
    {
        if (randevuId <= 0)
        {
            return ServisSonucu<Randevu>.Hata("Geçersiz randevu kimliği.");
        }

        if (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Kullanıcı kimliği doğrulanamadı.");
        }

        if (string.IsNullOrWhiteSpace(muayeneNotu))
        {
            return ServisSonucu<Randevu>.Hata("Muayene notu boş bırakılamaz.");
        }

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.VeterinerHekim)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadı.");
        }

        if (!yoneticiMi && (mevcut.VeterinerHekim == null || mevcut.VeterinerHekim.KullaniciId != temizKullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevularınıza muayene notu ekleyebilirsiniz.");
        }

        mevcut.MuayeneNotu = muayeneNotu.Trim();
        if (mevcut.Durum == DurumOnaylandi)
        {
            mevcut.Durum = DurumTamamlandi;
        }

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Randevu>.Basari(mevcut, "Muayene notu kaydedildi.");
    }

    public async Task<ServisSonucu<Randevu>> DurumVeMuayeneNotuGuncelleAsync(
        int randevuId,
        string yeniDurum,
        string? muayeneNotu,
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

        string? temizNot = string.IsNullOrWhiteSpace(muayeneNotu) ? null : muayeneNotu.Trim();
        if (temizNot != null && temizNot.Length > 1000)
        {
            return ServisSonucu<Randevu>.Hata("Muayene notu en fazla 1000 karakter olabilir.");
        }

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.VeterinerHekim)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu<Randevu>.Hata("Randevu bulunamadi.");
        }

        if (!yoneticiMi && (mevcut.VeterinerHekim == null || mevcut.VeterinerHekim.KullaniciId != temizKullaniciId))
        {
            return ServisSonucu<Randevu>.Hata("Sadece kendi randevularinizin durumunu ve muayene notunu guncelleyebilirsiniz.");
        }

        mevcut.Durum = temizDurum;
        if (temizNot != null)
        {
            mevcut.MuayeneNotu = temizNot;
        }

        await _baglam.SaveChangesAsync();
        return ServisSonucu<Randevu>.Basari(mevcut, $"Randevu durumu '{temizDurum}' olarak guncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int randevuId, string kullaniciId, bool yoneticiMi = false)
    {
        if (randevuId <= 0 || (!yoneticiMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return ServisSonucu.Hata("Geçersiz istek.");
        }

        string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;

        Randevu? mevcut = await _baglam.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (mevcut == null)
        {
            return ServisSonucu.Hata("Silinecek randevu bulunamadı.");
        }

        if (!yoneticiMi && (mevcut.EvcilHayvan == null || mevcut.EvcilHayvan.SahipKullaniciId != temizKullaniciId))
        {
            return ServisSonucu.Hata("Bu randevuyu silme yetkiniz yok.");
        }

        if (!yoneticiMi &&
            (mevcut.Durum == DurumTamamlandi || !string.IsNullOrWhiteSpace(mevcut.MuayeneNotu)))
        {
            return ServisSonucu.Hata("Tamamlanmis veya muayene notu girilmis randevular uye tarafindan silinemez.");
        }

        _baglam.Randevular.Remove(mevcut);
        await _baglam.SaveChangesAsync();
        return ServisSonucu.Basari("Randevu silindi.");
    }

    private IQueryable<Randevu> RandevuSorgusuOlustur()
    {
        return _baglam.Randevular
            .AsNoTracking()
            .Include(r => r.Klinik)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim)
            .Include(r => r.TalepEdilenHizmet)
                .ThenInclude(h => h!.Klinik)
            .Include(r => r.TalepEdilenVeterinerHekim);
    }

    private async Task<ServisSonucu<EvcilHayvan>> EvcilHayvanSahipliginiDogrulaAsync(
        int evcilHayvanId,
        string kullaniciId,
        bool yoneticiMi)
    {
        if (evcilHayvanId <= 0)
        {
            return ServisSonucu<EvcilHayvan>.Hata("Geçersiz evcil hayvan seçimi.");
        }

        EvcilHayvan? hayvan = await _baglam.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

        if (hayvan == null)
        {
            return ServisSonucu<EvcilHayvan>.Hata("Seçilen evcil hayvan bulunamadı.");
        }

        if (!yoneticiMi && hayvan.SahipKullaniciId != kullaniciId)
        {
            return ServisSonucu<EvcilHayvan>.Hata("Sadece kendi evcil hayvanınız için randevu işlemi yapabilirsiniz.");
        }

        return ServisSonucu<EvcilHayvan>.Basari(hayvan);
    }

    private async Task<ServisSonucu<DogrulanmisRandevuPlani>> RandevuPlaniniDogrulaAsync(
        int hizmetId,
        int veterinerHekimId,
        DateTime baslangicZamani,
        int? haricRandevuId)
    {
        if (baslangicZamani <= DateTime.Now)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata("Geçmiş bir tarih veya saate randevu oluşturulamaz.");
        }

        if (hizmetId <= 0 || veterinerHekimId <= 0)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata("Geçersiz hizmet veya veteriner hekim seçimi.");
        }

        Hizmet? hizmet = await _baglam.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null || hizmet.SureDakika <= 0)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata("Seçilen hizmet bulunamadı.");
        }

        if (hizmet.Klinik == null)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata("Hizmete bağlı klinik bilgisi bulunamadı.");
        }

        VeterinerHekim? hekim = await _baglam.VeterinerHekimler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == veterinerHekimId);

        if (hekim == null)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata("Seçilen veteriner hekim bulunamadı.");
        }

        if (hekim.KlinikId != hizmet.KlinikId)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata("Seçilen hekim bu hizmeti sunan klinikte görev yapmamaktadır.");
        }

        DateTime bitisZamani = baslangicZamani.AddMinutes(hizmet.SureDakika);
        if (bitisZamani.Date != baslangicZamani.Date)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata("Randevu süresi gün sonunu aşamaz.");
        }

        TimeOnly baslangicSaati = TimeOnly.FromDateTime(baslangicZamani);
        TimeOnly bitisSaati = TimeOnly.FromDateTime(bitisZamani);

        if (baslangicSaati < hizmet.Klinik.AcilisSaati || bitisSaati > hizmet.Klinik.KapanisSaati)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata(
                $"Seçilen saat klinik çalışma aralığı ({hizmet.Klinik.AcilisSaati:HH:mm} - {hizmet.Klinik.KapanisSaati:HH:mm}) dışındadır.");
        }

        if (baslangicSaati < hekim.CalismaBaslangic || bitisSaati > hekim.CalismaBitis)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata(
                $"Seçilen saat hekimin çalışma aralığı ({hekim.CalismaBaslangic:HH:mm} - {hekim.CalismaBitis:HH:mm}) dışındadır.");
        }

        DateTime gunBaslangici = baslangicZamani.Date;
        DateTime gunBitisi = gunBaslangici.AddDays(1);

        IQueryable<Randevu> cakismaSorgusu = _baglam.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerHekimId == veterinerHekimId
                     && r.BaslangicZamani >= gunBaslangici
                     && r.BaslangicZamani < gunBitisi
                     && r.Durum != DurumReddedildi
                     && r.Durum != DurumIptalEdildi);

        if (haricRandevuId.HasValue && haricRandevuId.Value > 0)
        {
            cakismaSorgusu = cakismaSorgusu.Where(r => r.Id != haricRandevuId.Value);
        }

        List<Randevu> hekimRandevulari = await cakismaSorgusu.ToListAsync();
        bool cakismaVar = hekimRandevulari.Any(r =>
            r.BaslangicZamani < bitisZamani && baslangicZamani < r.BitisZamani);

        if (cakismaVar)
        {
            return ServisSonucu<DogrulanmisRandevuPlani>.Hata(
                "Seçilen tarih ve saatte hekimin başka bir randevusu ile çakışma bulunmaktadır.");
        }

        DogrulanmisRandevuPlani plan = new DogrulanmisRandevuPlani(hizmet, hekim, bitisZamani, hizmet.Ucret);
        return ServisSonucu<DogrulanmisRandevuPlani>.Basari(plan);
    }

    private sealed record DogrulanmisRandevuPlani(
        Hizmet Hizmet,
        VeterinerHekim Hekim,
        DateTime BitisZamani,
        decimal Ucret);
}
