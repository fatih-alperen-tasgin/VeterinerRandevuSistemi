using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class RaporApiServisi : IRaporApiServisi
{
    public const string AsiDurumGecikmis = "Gecikmis";
    public const string AsiDurumYaklasan = "Yaklasan";
    public const int VarsayilanYaklasanGunSayisi = 30;
    public const int MaksimumYaklasanGunSayisi = 3650;

    private readonly VeritabaniBaglami _baglam;

    public RaporApiServisi(VeritabaniBaglami baglam)
    {
        _baglam = baglam ?? throw new ArgumentNullException(nameof(baglam));
    }

    public async Task<SayfaliSonucDto<KlinikDto>> KlinikleriGetirAsync(
        SayfalamaParametreDto? sayfalama = null,
        string? arama = null,
        CancellationToken iptalBelirteci = default)
    {
        sayfalama ??= new SayfalamaParametreDto();

        IQueryable<Klinik> sorgu = _baglam.Klinikler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            string aranan = arama.Trim();
            sorgu = sorgu.Where(k =>
                k.Ad.Contains(aranan) ||
                (k.Adres != null && k.Adres.Contains(aranan)));
        }

        int toplamKayit = await sorgu.CountAsync(iptalBelirteci);

        List<KlinikDto> ogeler = await sorgu
            .OrderBy(k => k.Ad)
            .Skip(sayfalama.AtlanacakKayit)
            .Take(sayfalama.SayfaBoyutu)
            .Select(k => new KlinikDto
            {
                Id = k.Id,
                Ad = k.Ad,
                Adres = k.Adres,
                Telefon = k.Telefon,
                CalismaSaatiModu = k.CalismaSaatiModu,
                AcilisSaati = k.AcilisSaati,
                KapanisSaati = k.KapanisSaati
            })
            .ToListAsync(iptalBelirteci);

        return SayfaliSonucDto<KlinikDto>.Olustur(ogeler, toplamKayit, sayfalama.SayfaNo, sayfalama.SayfaBoyutu);
    }

    public async Task<KlinikDto?> KlinikGetirAsync(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _baglam.Klinikler
            .AsNoTracking()
            .Where(k => k.Id == id)
            .Select(k => new KlinikDto
            {
                Id = k.Id,
                Ad = k.Ad,
                Adres = k.Adres,
                Telefon = k.Telefon,
                CalismaSaatiModu = k.CalismaSaatiModu,
                AcilisSaati = k.AcilisSaati,
                KapanisSaati = k.KapanisSaati
            })
            .FirstOrDefaultAsync(iptalBelirteci);
    }

    public async Task<SayfaliSonucDto<HizmetDto>> HizmetleriGetirAsync(
        SayfalamaParametreDto? sayfalama = null,
        string? arama = null,
        int? klinikId = null,
        CancellationToken iptalBelirteci = default)
    {
        sayfalama ??= new SayfalamaParametreDto();

        if (klinikId.HasValue && klinikId.Value <= 0)
        {
            return SayfaliSonucDto<HizmetDto>.Olustur(new List<HizmetDto>(), 0, sayfalama.SayfaNo, sayfalama.SayfaBoyutu);
        }

        IQueryable<Hizmet> sorgu = _baglam.Hizmetler.AsNoTracking();

        if (klinikId.HasValue)
        {
            int seciliKlinikId = klinikId.Value;
            sorgu = sorgu.Where(h => h.KlinikId == seciliKlinikId);
        }

        if (!string.IsNullOrWhiteSpace(arama))
        {
            string aranan = arama.Trim();
            sorgu = sorgu.Where(h =>
                h.Ad.Contains(aranan) ||
                (h.Aciklama != null && h.Aciklama.Contains(aranan)));
        }

        int toplamKayit = await sorgu.CountAsync(iptalBelirteci);

        List<HizmetDto> ogeler = await sorgu
            .OrderBy(h => h.Ad)
            .Skip(sayfalama.AtlanacakKayit)
            .Take(sayfalama.SayfaBoyutu)
            .Select(h => new HizmetDto
            {
                Id = h.Id,
                KlinikId = h.KlinikId,
                KlinikAdi = h.Klinik != null ? h.Klinik.Ad : string.Empty,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            })
            .ToListAsync(iptalBelirteci);

        return SayfaliSonucDto<HizmetDto>.Olustur(ogeler, toplamKayit, sayfalama.SayfaNo, sayfalama.SayfaBoyutu);
    }

    public async Task<HizmetDto?> HizmetGetirAsync(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _baglam.Hizmetler
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new HizmetDto
            {
                Id = h.Id,
                KlinikId = h.KlinikId,
                KlinikAdi = h.Klinik != null ? h.Klinik.Ad : string.Empty,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            })
            .FirstOrDefaultAsync(iptalBelirteci);
    }

    public async Task<SayfaliSonucDto<VeterinerHekimDto>> VeterinerHekimleriGetirAsync(
        SayfalamaParametreDto? sayfalama = null,
        int? klinikId = null,
        CancellationToken iptalBelirteci = default)
    {
        sayfalama ??= new SayfalamaParametreDto();

        if (klinikId.HasValue && klinikId.Value <= 0)
        {
            return SayfaliSonucDto<VeterinerHekimDto>.Olustur(
                new List<VeterinerHekimDto>(),
                0,
                sayfalama.SayfaNo,
                sayfalama.SayfaBoyutu);
        }

        IQueryable<VeterinerHekim> sorgu = _baglam.VeterinerHekimler.AsNoTracking();

        if (klinikId.HasValue)
        {
            int seciliKlinikId = klinikId.Value;
            sorgu = sorgu.Where(vh => vh.KlinikId == seciliKlinikId);
        }

        int toplamKayit = await sorgu.CountAsync(iptalBelirteci);

        List<VeterinerHekimDto> ogeler = await sorgu
            .OrderBy(vh => vh.AdSoyad)
            .Skip(sayfalama.AtlanacakKayit)
            .Take(sayfalama.SayfaBoyutu)
            .Select(vh => new VeterinerHekimDto
            {
                Id = vh.Id,
                KlinikId = vh.KlinikId,
                KlinikAdi = vh.Klinik != null ? vh.Klinik.Ad : string.Empty,
                AdSoyad = vh.AdSoyad,
                UzmanlikAlani = vh.UzmanlikAlani,
                CalismaBaslangic = vh.CalismaBaslangic,
                CalismaBitis = vh.CalismaBitis
            })
            .ToListAsync(iptalBelirteci);

        return SayfaliSonucDto<VeterinerHekimDto>.Olustur(ogeler, toplamKayit, sayfalama.SayfaNo, sayfalama.SayfaBoyutu);
    }

    public async Task<VeterinerHekimDto?> VeterinerHekimGetirAsync(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return null;
        }

        return await _baglam.VeterinerHekimler
            .AsNoTracking()
            .Where(vh => vh.Id == id)
            .Select(vh => new VeterinerHekimDto
            {
                Id = vh.Id,
                KlinikId = vh.KlinikId,
                KlinikAdi = vh.Klinik != null ? vh.Klinik.Ad : string.Empty,
                AdSoyad = vh.AdSoyad,
                UzmanlikAlani = vh.UzmanlikAlani,
                CalismaBaslangic = vh.CalismaBaslangic,
                CalismaBitis = vh.CalismaBitis
            })
            .FirstOrDefaultAsync(iptalBelirteci);
    }

    public async Task<SayfaliSonucDto<EvcilHayvanDto>> EvcilHayvanlariGetirAsync(
        SayfalamaParametreDto? sayfalama,
        string? sahipKullaniciId,
        bool tumKayitlaraYetkiliMi,
        CancellationToken iptalBelirteci = default)
    {
        sayfalama ??= new SayfalamaParametreDto();

        if (!tumKayitlaraYetkiliMi && string.IsNullOrWhiteSpace(sahipKullaniciId))
        {
            return SayfaliSonucDto<EvcilHayvanDto>.Olustur(
                new List<EvcilHayvanDto>(),
                0,
                sayfalama.SayfaNo,
                sayfalama.SayfaBoyutu);
        }

        IQueryable<EvcilHayvan> sorgu = _baglam.EvcilHayvanlar.AsNoTracking();

        if (!tumKayitlaraYetkiliMi)
        {
            string temizKullaniciId = sahipKullaniciId!.Trim();
            sorgu = sorgu.Where(eh => eh.SahipKullaniciId == temizKullaniciId);
        }

        int toplamKayit = await sorgu.CountAsync(iptalBelirteci);

        List<EvcilHayvanDto> ogeler = await sorgu
            .OrderBy(eh => eh.Ad)
            .Skip(sayfalama.AtlanacakKayit)
            .Take(sayfalama.SayfaBoyutu)
            .Select(eh => new EvcilHayvanDto
            {
                Id = eh.Id,
                Ad = eh.Ad,
                Tur = eh.Tur,
                Irk = eh.Irk,
                DogumTarihi = eh.DogumTarihi,
                KiloKg = eh.KiloKg,
                FotografYolu = eh.FotografYolu,
                SahipKullaniciId = eh.SahipKullaniciId
            })
            .ToListAsync(iptalBelirteci);

        return SayfaliSonucDto<EvcilHayvanDto>.Olustur(ogeler, toplamKayit, sayfalama.SayfaNo, sayfalama.SayfaBoyutu);
    }

    public async Task<KayitErisimSonucu<EvcilHayvanDto>> EvcilHayvanGetirAsync(
        int id,
        string? sahipKullaniciId,
        bool adminMi,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return KayitErisimSonucu<EvcilHayvanDto>.Bulunamadi();
        }

        EvcilHayvanDto? kayit = await _baglam.EvcilHayvanlar
            .AsNoTracking()
            .Where(eh => eh.Id == id)
            .Select(eh => new EvcilHayvanDto
            {
                Id = eh.Id,
                Ad = eh.Ad,
                Tur = eh.Tur,
                Irk = eh.Irk,
                DogumTarihi = eh.DogumTarihi,
                KiloKg = eh.KiloKg,
                FotografYolu = eh.FotografYolu,
                SahipKullaniciId = eh.SahipKullaniciId
            })
            .FirstOrDefaultAsync(iptalBelirteci);

        if (kayit == null)
        {
            return KayitErisimSonucu<EvcilHayvanDto>.Bulunamadi();
        }

        if (!adminMi)
        {
            string temizKullaniciId = sahipKullaniciId?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(temizKullaniciId) ||
                !string.Equals(kayit.SahipKullaniciId, temizKullaniciId, StringComparison.Ordinal))
            {
                return KayitErisimSonucu<EvcilHayvanDto>.Yetkisiz();
            }
        }

        return KayitErisimSonucu<EvcilHayvanDto>.Basarili(kayit);
    }

    public async Task<SayfaliSonucDto<AsiKaydiDto>> AsiKayitlariniGetirAsync(
        SayfalamaParametreDto? sayfalama,
        int? evcilHayvanId,
        string? sahipKullaniciId,
        bool tumKayitlaraYetkiliMi,
        CancellationToken iptalBelirteci = default)
    {
        sayfalama ??= new SayfalamaParametreDto();

        if ((!tumKayitlaraYetkiliMi && string.IsNullOrWhiteSpace(sahipKullaniciId)) ||
            (evcilHayvanId.HasValue && evcilHayvanId.Value <= 0))
        {
            return SayfaliSonucDto<AsiKaydiDto>.Olustur(
                new List<AsiKaydiDto>(),
                0,
                sayfalama.SayfaNo,
                sayfalama.SayfaBoyutu);
        }

        IQueryable<AsiKaydi> sorgu = _baglam.AsiKayitlari.AsNoTracking();

        if (!tumKayitlaraYetkiliMi)
        {
            string temizKullaniciId = sahipKullaniciId!.Trim();
            sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipKullaniciId == temizKullaniciId);
        }

        if (evcilHayvanId.HasValue)
        {
            int seciliHayvanId = evcilHayvanId.Value;
            sorgu = sorgu.Where(a => a.EvcilHayvanId == seciliHayvanId);
        }

        int toplamKayit = await sorgu.CountAsync(iptalBelirteci);

        List<AsiKaydiDto> ogeler = await sorgu
            .OrderByDescending(a => a.YapilmaTarihi)
            .Skip(sayfalama.AtlanacakKayit)
            .Take(sayfalama.SayfaBoyutu)
            .Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAdi = a.EvcilHayvan != null ? a.EvcilHayvan.Ad : string.Empty,
                AsiAdi = a.AsiAdi,
                YapilmaTarihi = a.YapilmaTarihi,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .ToListAsync(iptalBelirteci);

        return SayfaliSonucDto<AsiKaydiDto>.Olustur(ogeler, toplamKayit, sayfalama.SayfaNo, sayfalama.SayfaBoyutu);
    }

    public async Task<KayitErisimSonucu<AsiKaydiDto>> AsiKaydiGetirAsync(
        int id,
        string? sahipKullaniciId,
        bool tumKayitlaraYetkiliMi,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return KayitErisimSonucu<AsiKaydiDto>.Bulunamadi();
        }

        var kayit = await _baglam.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                SahipKullaniciId = a.EvcilHayvan != null ? a.EvcilHayvan.SahipKullaniciId : string.Empty,
                Dto = new AsiKaydiDto
                {
                    Id = a.Id,
                    EvcilHayvanId = a.EvcilHayvanId,
                    EvcilHayvanAdi = a.EvcilHayvan != null ? a.EvcilHayvan.Ad : string.Empty,
                    AsiAdi = a.AsiAdi,
                    YapilmaTarihi = a.YapilmaTarihi,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    Notlar = a.Notlar
                }
            })
            .FirstOrDefaultAsync(iptalBelirteci);

        if (kayit == null)
        {
            return KayitErisimSonucu<AsiKaydiDto>.Bulunamadi();
        }

        if (!tumKayitlaraYetkiliMi)
        {
            string temizKullaniciId = sahipKullaniciId?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(temizKullaniciId) ||
                !string.Equals(kayit.SahipKullaniciId, temizKullaniciId, StringComparison.Ordinal))
            {
                return KayitErisimSonucu<AsiKaydiDto>.Yetkisiz();
            }
        }

        return KayitErisimSonucu<AsiKaydiDto>.Basarili(kayit.Dto);
    }

    public Task<SayfaliSonucDto<RandevuDto>> RandevulariGetirAsync(
        SayfalamaParametreDto? sayfalama,
        RaporFiltreDto? filtre,
        string? kullaniciId,
        bool tumKayitlaraYetkiliMi,
        bool veterinerMi = false,
        CancellationToken iptalBelirteci = default)
    {
        return RandevulariGetirAsync(
            sayfalama,
            filtre,
            durum: null,
            kullaniciId,
            tumKayitlaraYetkiliMi,
            veterinerMi,
            iptalBelirteci);
    }

    public async Task<SayfaliSonucDto<RandevuDto>> RandevulariGetirAsync(
        SayfalamaParametreDto? sayfalama,
        RaporFiltreDto? filtre,
        string? durum,
        string? kullaniciId,
        bool tumKayitlaraYetkiliMi,
        bool veterinerMi = false,
        CancellationToken iptalBelirteci = default)
    {
        sayfalama ??= new SayfalamaParametreDto();

        if ((!tumKayitlaraYetkiliMi && string.IsNullOrWhiteSpace(kullaniciId)) ||
            RandevuFiltresiGecersizMi(filtre))
        {
            return SayfaliSonucDto<RandevuDto>.Olustur(
                new List<RandevuDto>(),
                0,
                sayfalama.SayfaNo,
                sayfalama.SayfaBoyutu);
        }

        IQueryable<Randevu> sorgu = RandevuFiltresiUygula(_baglam.Randevular.AsNoTracking(), filtre);

        if (!string.IsNullOrWhiteSpace(durum))
        {
            string temizDurum = durum.Trim();
            sorgu = sorgu.Where(r => r.Durum == temizDurum);
        }

        if (!tumKayitlaraYetkiliMi)
        {
            string temizKullaniciId = kullaniciId!.Trim();
            if (veterinerMi)
            {
                sorgu = sorgu.Where(r => r.VeterinerHekim != null && r.VeterinerHekim.KullaniciId == temizKullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipKullaniciId == temizKullaniciId);
            }
        }

        int toplamKayit = await sorgu.CountAsync(iptalBelirteci);

        List<RandevuDto> ogeler = await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .Skip(sayfalama.AtlanacakKayit)
            .Take(sayfalama.SayfaBoyutu)
            .Select(r => new RandevuDto
            {
                Id = r.Id,
                BaslangicZamani = r.BaslangicZamani,
                BitisZamani = r.BitisZamani,
                Durum = r.Durum,
                Ucret = r.Ucret,
                MuayeneNotu = r.MuayeneNotu,
                KlinikId = r.KlinikId,
                KlinikAdi = r.Klinik != null ? r.Klinik.Ad : string.Empty,
                VeterinerHekimId = r.VeterinerHekimId,
                VeterinerHekimAdi = r.VeterinerHekim != null ? r.VeterinerHekim.AdSoyad : string.Empty,
                HizmetId = r.HizmetId,
                HizmetAdi = r.Hizmet != null ? r.Hizmet.Ad : string.Empty,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAdi = r.EvcilHayvan != null ? r.EvcilHayvan.Ad : string.Empty,
                DegisiklikTalepDurumu = r.DegisiklikTalepDurumu
            })
            .ToListAsync(iptalBelirteci);

        return SayfaliSonucDto<RandevuDto>.Olustur(ogeler, toplamKayit, sayfalama.SayfaNo, sayfalama.SayfaBoyutu);
    }

    public async Task<KayitErisimSonucu<RandevuDto>> RandevuGetirAsync(
        int id,
        string? kullaniciId,
        bool adminMi,
        bool veterinerMi,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return KayitErisimSonucu<RandevuDto>.Bulunamadi();
        }

        var kayit = await _baglam.Randevular
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new
            {
                SahipKullaniciId = r.EvcilHayvan != null ? r.EvcilHayvan.SahipKullaniciId : string.Empty,
                HekimKullaniciId = r.VeterinerHekim != null ? r.VeterinerHekim.KullaniciId : null,
                Dto = new RandevuDto
                {
                    Id = r.Id,
                    BaslangicZamani = r.BaslangicZamani,
                    BitisZamani = r.BitisZamani,
                    Durum = r.Durum,
                    Ucret = r.Ucret,
                    MuayeneNotu = r.MuayeneNotu,
                    KlinikId = r.KlinikId,
                    KlinikAdi = r.Klinik != null ? r.Klinik.Ad : string.Empty,
                    VeterinerHekimId = r.VeterinerHekimId,
                    VeterinerHekimAdi = r.VeterinerHekim != null ? r.VeterinerHekim.AdSoyad : string.Empty,
                    HizmetId = r.HizmetId,
                    HizmetAdi = r.Hizmet != null ? r.Hizmet.Ad : string.Empty,
                    EvcilHayvanId = r.EvcilHayvanId,
                    EvcilHayvanAdi = r.EvcilHayvan != null ? r.EvcilHayvan.Ad : string.Empty,
                    DegisiklikTalepDurumu = r.DegisiklikTalepDurumu
                }
            })
            .FirstOrDefaultAsync(iptalBelirteci);

        if (kayit == null)
        {
            return KayitErisimSonucu<RandevuDto>.Bulunamadi();
        }

        if (!adminMi)
        {
            string temizKullaniciId = kullaniciId?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(temizKullaniciId))
            {
                return KayitErisimSonucu<RandevuDto>.Yetkisiz();
            }

            bool yetkiliMi = veterinerMi
                ? string.Equals(kayit.HekimKullaniciId, temizKullaniciId, StringComparison.Ordinal)
                : string.Equals(kayit.SahipKullaniciId, temizKullaniciId, StringComparison.Ordinal);

            if (!yetkiliMi)
            {
                return KayitErisimSonucu<RandevuDto>.Yetkisiz();
            }
        }

        return KayitErisimSonucu<RandevuDto>.Basarili(kayit.Dto);
    }

    public async Task<int?> KullaniciyaGoreHekimIdGetirAsync(
        string kullaniciId,
        CancellationToken iptalBelirteci = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return null;
        }

        string temizKullaniciId = kullaniciId.Trim();
        return await _baglam.VeterinerHekimler
            .AsNoTracking()
            .Where(vh => vh.KullaniciId == temizKullaniciId)
            .Select(vh => (int?)vh.Id)
            .FirstOrDefaultAsync(iptalBelirteci);
    }

    public async Task<List<KlinikRandevuYogunlukDto>> KlinikRandevuYogunluguGetirAsync(
        RaporFiltreDto? filtre = null,
        CancellationToken iptalBelirteci = default)
    {
        if (RandevuFiltresiGecersizMi(filtre))
        {
            return new List<KlinikRandevuYogunlukDto>();
        }

        IQueryable<Randevu> sorgu = RandevuFiltresiUygula(_baglam.Randevular.AsNoTracking(), filtre);

        List<KlinikRandevuYogunlukDto> sonuclar = await sorgu
            .GroupBy(r => new
            {
                r.KlinikId,
                KlinikAdi = r.Klinik != null ? r.Klinik.Ad : string.Empty
            })
            .Select(g => new KlinikRandevuYogunlukDto
            {
                KlinikId = g.Key.KlinikId,
                KlinikAdi = g.Key.KlinikAdi,
                ToplamRandevu = g.Count(),
                BekleyenRandevu = g.Sum(r => r.Durum == RandevuServisi.DurumBekliyor ? 1 : 0),
                OnaylananRandevu = g.Sum(r => r.Durum == RandevuServisi.DurumOnaylandi ? 1 : 0),
                TamamlananRandevu = g.Sum(r => r.Durum == RandevuServisi.DurumTamamlandi ? 1 : 0),
                ReddedilenRandevu = g.Sum(r => r.Durum == RandevuServisi.DurumReddedildi ? 1 : 0),
                IptalEdilenRandevu = g.Sum(r => r.Durum == RandevuServisi.DurumIptalEdildi ? 1 : 0)
            })
            .OrderByDescending(x => x.ToplamRandevu)
            .ThenBy(x => x.KlinikAdi)
            .ToListAsync(iptalBelirteci);

        foreach (KlinikRandevuYogunlukDto satir in sonuclar)
        {
            satir.TamamlanmaOraniYuzde = satir.ToplamRandevu == 0
                ? 0m
                : Math.Round((satir.TamamlananRandevu * 100m) / satir.ToplamRandevu, 2);
        }

        return sonuclar;
    }

    public async Task<List<HekimPerformansDto>> HekimPerformansRaporuGetirAsync(
        RaporFiltreDto? filtre = null,
        string? kullaniciId = null,
        bool adminMi = false,
        CancellationToken iptalBelirteci = default)
    {
        if (RandevuFiltresiGecersizMi(filtre) || (!adminMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return new List<HekimPerformansDto>();
        }

        IQueryable<Randevu> sorgu = RandevuFiltresiUygula(_baglam.Randevular.AsNoTracking(), filtre);

        if (!adminMi)
        {
            string temizKullaniciId = kullaniciId!.Trim();
            sorgu = sorgu.Where(r => r.VeterinerHekim != null && r.VeterinerHekim.KullaniciId == temizKullaniciId);
        }

        List<HekimPerformansDto> sonuclar = await sorgu
            .GroupBy(r => new
            {
                r.VeterinerHekimId,
                VeterinerHekimAdi = r.VeterinerHekim != null ? r.VeterinerHekim.AdSoyad : string.Empty,
                r.KlinikId,
                KlinikAdi = r.Klinik != null ? r.Klinik.Ad : string.Empty
            })
            .Select(g => new HekimPerformansDto
            {
                VeterinerHekimId = g.Key.VeterinerHekimId,
                VeterinerHekimAdi = g.Key.VeterinerHekimAdi,
                KlinikId = g.Key.KlinikId,
                KlinikAdi = g.Key.KlinikAdi,
                ToplamRandevu = g.Count(),
                TamamlananRandevu = g.Sum(r => r.Durum == RandevuServisi.DurumTamamlandi ? 1 : 0),
                ReddedilenRandevu = g.Sum(r => r.Durum == RandevuServisi.DurumReddedildi ? 1 : 0),
                IptalEdilenRandevu = g.Sum(r => r.Durum == RandevuServisi.DurumIptalEdildi ? 1 : 0)
            })
            .OrderByDescending(x => x.ToplamRandevu)
            .ThenBy(x => x.VeterinerHekimAdi)
            .ToListAsync(iptalBelirteci);

        foreach (HekimPerformansDto satir in sonuclar)
        {
            satir.TamamlanmaOraniYuzde = satir.ToplamRandevu == 0
                ? 0m
                : Math.Round((satir.TamamlananRandevu * 100m) / satir.ToplamRandevu, 2);
        }

        return sonuclar;
    }

    public async Task<List<RandevuDurumDagilimDto>> RandevuDurumDagilimiGetirAsync(
        RaporFiltreDto? filtre = null,
        string? kullaniciId = null,
        bool adminMi = false,
        bool veterinerMi = false,
        CancellationToken iptalBelirteci = default)
    {
        if (RandevuFiltresiGecersizMi(filtre) || (!adminMi && string.IsNullOrWhiteSpace(kullaniciId)))
        {
            return new List<RandevuDurumDagilimDto>();
        }

        IQueryable<Randevu> sorgu = RandevuFiltresiUygula(_baglam.Randevular.AsNoTracking(), filtre);

        if (!adminMi)
        {
            string temizKullaniciId = kullaniciId!.Trim();
            if (veterinerMi)
            {
                sorgu = sorgu.Where(r => r.VeterinerHekim != null && r.VeterinerHekim.KullaniciId == temizKullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipKullaniciId == temizKullaniciId);
            }
        }

        List<RandevuDurumDagilimDto> sonuclar = await sorgu
            .GroupBy(r => r.Durum)
            .Select(g => new RandevuDurumDagilimDto
            {
                Durum = g.Key,
                RandevuSayisi = g.Count()
            })
            .OrderByDescending(x => x.RandevuSayisi)
            .ThenBy(x => x.Durum)
            .ToListAsync(iptalBelirteci);

        int toplamRandevu = sonuclar.Sum(x => x.RandevuSayisi);

        foreach (RandevuDurumDagilimDto satir in sonuclar)
        {
            satir.OranYuzde = toplamRandevu == 0
                ? 0m
                : Math.Round((satir.RandevuSayisi * 100m) / toplamRandevu, 2);
        }

        return sonuclar;
    }

    public async Task<List<HizmetDagilimDto>> HizmetDagilimRaporuGetirAsync(
        RaporFiltreDto? filtre = null,
        CancellationToken iptalBelirteci = default)
    {
        if (RandevuFiltresiGecersizMi(filtre))
        {
            return new List<HizmetDagilimDto>();
        }

        IQueryable<Randevu> sorgu = RandevuFiltresiUygula(_baglam.Randevular.AsNoTracking(), filtre)
            .Where(r =>
                r.Durum != RandevuServisi.DurumIptalEdildi &&
                r.Durum != RandevuServisi.DurumReddedildi);

        List<HizmetDagilimDto> sonuclar = await sorgu
            .GroupBy(r => new
            {
                r.HizmetId,
                HizmetAdi = r.Hizmet != null ? r.Hizmet.Ad : string.Empty,
                r.KlinikId,
                KlinikAdi = r.Klinik != null ? r.Klinik.Ad : string.Empty,
                BirimUcret = r.Hizmet != null ? r.Hizmet.Ucret : 0m
            })
            .Select(g => new HizmetDagilimDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.HizmetAdi,
                KlinikId = g.Key.KlinikId,
                KlinikAdi = g.Key.KlinikAdi,
                BirimUcret = g.Key.BirimUcret,
                RandevuSayisi = g.Count()
            })
            .OrderByDescending(x => x.RandevuSayisi)
            .ThenBy(x => x.HizmetAdi)
            .ToListAsync(iptalBelirteci);

        int toplamRandevu = sonuclar.Sum(x => x.RandevuSayisi);

        foreach (HizmetDagilimDto satir in sonuclar)
        {
            satir.TahminiToplamGelir = satir.RandevuSayisi * satir.BirimUcret;
            satir.PayYuzde = toplamRandevu == 0
                ? 0m
                : Math.Round((satir.RandevuSayisi * 100m) / toplamRandevu, 2);
        }

        return sonuclar;
    }

    public async Task<List<AsiDurumRaporDto>> AsiDurumRaporuGetirAsync(
        int yaklasanGunSayisi = VarsayilanYaklasanGunSayisi,
        string? sahipKullaniciId = null,
        bool tumKayitlaraYetkiliMi = false,
        string? durumFiltresi = null,
        CancellationToken iptalBelirteci = default)
    {
        if (!tumKayitlaraYetkiliMi && string.IsNullOrWhiteSpace(sahipKullaniciId))
        {
            return new List<AsiDurumRaporDto>();
        }

        string? temizDurum = null;
        if (!string.IsNullOrWhiteSpace(durumFiltresi))
        {
            string aday = durumFiltresi.Trim();
            if (string.Equals(aday, AsiDurumGecikmis, StringComparison.OrdinalIgnoreCase))
            {
                temizDurum = AsiDurumGecikmis;
            }
            else if (string.Equals(aday, AsiDurumYaklasan, StringComparison.OrdinalIgnoreCase))
            {
                temizDurum = AsiDurumYaklasan;
            }
            else
            {
                return new List<AsiDurumRaporDto>();
            }
        }

        int gunLimiti = yaklasanGunSayisi < 1
            ? VarsayilanYaklasanGunSayisi
            : (yaklasanGunSayisi > MaksimumYaklasanGunSayisi ? MaksimumYaklasanGunSayisi : yaklasanGunSayisi);

        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        DateOnly esikTarihi = bugun.AddDays(gunLimiti);

        IQueryable<AsiKaydi> sorgu = _baglam.AsiKayitlari.AsNoTracking();

        if (!tumKayitlaraYetkiliMi)
        {
            string temizKullaniciId = sahipKullaniciId!.Trim();
            sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipKullaniciId == temizKullaniciId);
        }

        if (temizDurum == AsiDurumGecikmis)
        {
            sorgu = sorgu.Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value < bugun);
        }
        else if (temizDurum == AsiDurumYaklasan)
        {
            sorgu = sorgu.Where(a =>
                a.SonrakiDozTarihi.HasValue &&
                a.SonrakiDozTarihi.Value >= bugun &&
                a.SonrakiDozTarihi.Value <= esikTarihi);
        }
        else
        {
            sorgu = sorgu.Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value <= esikTarihi);
        }

        List<AsiDurumRaporDto> sonuclar = await sorgu
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiDurumRaporDto
            {
                AsiKaydiId = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAdi = a.EvcilHayvan != null ? a.EvcilHayvan.Ad : string.Empty,
                HayvanTuru = a.EvcilHayvan != null ? a.EvcilHayvan.Tur : string.Empty,
                AsiAdi = a.AsiAdi,
                YapilmaTarihi = a.YapilmaTarihi,
                SonrakiDozTarihi = a.SonrakiDozTarihi!.Value,
                Durum = a.SonrakiDozTarihi!.Value < bugun ? AsiDurumGecikmis : AsiDurumYaklasan
            })
            .ToListAsync(iptalBelirteci);

        foreach (AsiDurumRaporDto kayit in sonuclar)
        {
            kayit.KalanGun = kayit.SonrakiDozTarihi.DayNumber - bugun.DayNumber;
        }

        return sonuclar;
    }

    private static bool RandevuFiltresiGecersizMi(RaporFiltreDto? filtre)
    {
        if (filtre is null)
        {
            return false;
        }

        if (filtre.BaslangicTarihi.HasValue &&
            filtre.BitisTarihi.HasValue &&
            filtre.BaslangicTarihi.Value.Date > filtre.BitisTarihi.Value.Date)
        {
            return true;
        }

        if (filtre.KlinikId.HasValue && filtre.KlinikId.Value <= 0)
        {
            return true;
        }

        if (filtre.VeterinerHekimId.HasValue && filtre.VeterinerHekimId.Value <= 0)
        {
            return true;
        }

        return false;
    }

    private static IQueryable<Randevu> RandevuFiltresiUygula(
        IQueryable<Randevu> sorgu,
        RaporFiltreDto? filtre)
    {
        if (filtre is null)
        {
            return sorgu;
        }

        if (filtre.BaslangicTarihi.HasValue)
        {
            DateTime baslangic = filtre.BaslangicTarihi.Value.Date;
            sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic);
        }

        if (filtre.BitisTarihi.HasValue)
        {
            DateTime bitisUstSinir = filtre.BitisTarihi.Value.Date.AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitisUstSinir);
        }

        if (filtre.KlinikId.HasValue)
        {
            int seciliKlinikId = filtre.KlinikId.Value;
            sorgu = sorgu.Where(r => r.KlinikId == seciliKlinikId);
        }

        if (filtre.VeterinerHekimId.HasValue)
        {
            int seciliHekimId = filtre.VeterinerHekimId.Value;
            sorgu = sorgu.Where(r => r.VeterinerHekimId == seciliHekimId);
        }

        return sorgu;
    }
}
