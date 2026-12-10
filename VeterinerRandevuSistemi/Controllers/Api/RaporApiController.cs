using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Controllers.Api;

[Authorize]
[Route("api/rapor")]
public class RaporApiController : TemelApiController
{
    private readonly IRaporApiServisi _raporApiServisi;

    public RaporApiController(IRaporApiServisi raporApiServisi)
    {
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
    }

    [HttpGet("klinik-yogunluk")]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    public async Task<ActionResult<ApiYanitDto<List<KlinikRandevuYogunlukDto>>>> KlinikYogunluk(
        [FromQuery] RaporFiltreDto? filtre,
        CancellationToken iptalBelirteci = default)
    {
        string? filtreHatasi = RaporFiltresiDogrula(filtre);
        if (filtreHatasi != null)
        {
            return GecersizIstekYanit<List<KlinikRandevuYogunlukDto>>(filtreHatasi);
        }

        List<KlinikRandevuYogunlukDto> sonuc = await _raporApiServisi.KlinikRandevuYogunluguGetirAsync(
            filtre,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Klinik randevu yogunluk raporu olusturuldu.");
    }

    [HttpGet("hekim-performans")]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    public async Task<ActionResult<ApiYanitDto<List<HekimPerformansDto>>>> HekimPerformans(
        [FromQuery] RaporFiltreDto? filtre,
        CancellationToken iptalBelirteci = default)
    {
        string? filtreHatasi = RaporFiltresiDogrula(filtre);
        if (filtreHatasi != null)
        {
            return GecersizIstekYanit<List<HekimPerformansDto>>(filtreHatasi);
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<List<HekimPerformansDto>>();
        }

        bool adminMi = AdminMi();
        if (!adminMi && filtre?.VeterinerHekimId.HasValue == true)
        {
            int? kendiHekimId = await _raporApiServisi.KullaniciyaGoreHekimIdGetirAsync(kullaniciId, iptalBelirteci);
            if (!kendiHekimId.HasValue || filtre.VeterinerHekimId.Value != kendiHekimId.Value)
            {
                return YetkisizErisimYanit<List<HekimPerformansDto>>(
                    "Yalnizca kendi hekim performans raporunuzu goruntuleyebilirsiniz.");
            }
        }

        List<HekimPerformansDto> sonuc = await _raporApiServisi.HekimPerformansRaporuGetirAsync(
            filtre,
            kullaniciId,
            adminMi,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Hekim performans raporu olusturuldu.");
    }

    [HttpGet("randevu-durum-dagilimi")]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    public async Task<ActionResult<ApiYanitDto<List<RandevuDurumDagilimDto>>>> RandevuDurumDagilimi(
        [FromQuery] RaporFiltreDto? filtre,
        CancellationToken iptalBelirteci = default)
    {
        string? filtreHatasi = RaporFiltresiDogrula(filtre);
        if (filtreHatasi != null)
        {
            return GecersizIstekYanit<List<RandevuDurumDagilimDto>>(filtreHatasi);
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<List<RandevuDurumDagilimDto>>();
        }

        bool adminMi = AdminMi();
        bool veterinerMi = VeterinerMi();

        if (!adminMi && filtre?.VeterinerHekimId.HasValue == true)
        {
            int? kendiHekimId = await _raporApiServisi.KullaniciyaGoreHekimIdGetirAsync(kullaniciId, iptalBelirteci);
            if (!kendiHekimId.HasValue || filtre.VeterinerHekimId.Value != kendiHekimId.Value)
            {
                return YetkisizErisimYanit<List<RandevuDurumDagilimDto>>(
                    "Yalnizca kendi randevulariniza ait durum dagilimini goruntuleyebilirsiniz.");
            }
        }

        List<RandevuDurumDagilimDto> sonuc = await _raporApiServisi.RandevuDurumDagilimiGetirAsync(
            filtre,
            kullaniciId,
            adminMi,
            veterinerMi,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Randevu durum dagilimi raporu olusturuldu.");
    }

    [HttpGet("hizmet-dagilimi")]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    public async Task<ActionResult<ApiYanitDto<List<HizmetDagilimDto>>>> HizmetDagilimi(
        [FromQuery] RaporFiltreDto? filtre,
        CancellationToken iptalBelirteci = default)
    {
        string? filtreHatasi = RaporFiltresiDogrula(filtre);
        if (filtreHatasi != null)
        {
            return GecersizIstekYanit<List<HizmetDagilimDto>>(filtreHatasi);
        }

        List<HizmetDagilimDto> sonuc = await _raporApiServisi.HizmetDagilimRaporuGetirAsync(
            filtre,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Hizmet dagilim raporu olusturuldu.");
    }

    [HttpGet("asi-durumu")]
    public async Task<ActionResult<ApiYanitDto<List<AsiDurumRaporDto>>>> AsiDurumu(
        [FromQuery] int yaklasanGunSayisi = RaporApiServisi.VarsayilanYaklasanGunSayisi,
        [FromQuery] string? durum = null,
        CancellationToken iptalBelirteci = default)
    {
        if (yaklasanGunSayisi < 1 || yaklasanGunSayisi > RaporApiServisi.MaksimumYaklasanGunSayisi)
        {
            return GecersizIstekYanit<List<AsiDurumRaporDto>>(
                $"Yaklasan gun sayisi 1 ile {RaporApiServisi.MaksimumYaklasanGunSayisi} arasinda olmalidir.");
        }

        string? normalizeDurum = null;
        if (!string.IsNullOrWhiteSpace(durum))
        {
            string aday = durum.Trim();
            if (string.Equals(aday, RaporApiServisi.AsiDurumGecikmis, StringComparison.OrdinalIgnoreCase))
            {
                normalizeDurum = RaporApiServisi.AsiDurumGecikmis;
            }
            else if (string.Equals(aday, RaporApiServisi.AsiDurumYaklasan, StringComparison.OrdinalIgnoreCase))
            {
                normalizeDurum = RaporApiServisi.AsiDurumYaklasan;
            }
            else
            {
                return GecersizIstekYanit<List<AsiDurumRaporDto>>(
                    "Gecersiz asi durum filtresi. 'Gecikmis' veya 'Yaklasan' degerlerinden biri kullanilmalidir.");
            }
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<List<AsiDurumRaporDto>>();
        }

        bool tumKayitlaraYetkiliMi = AdminMi() || VeterinerMi();

        List<AsiDurumRaporDto> sonuc = await _raporApiServisi.AsiDurumRaporuGetirAsync(
            yaklasanGunSayisi,
            kullaniciId,
            tumKayitlaraYetkiliMi,
            normalizeDurum,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Asi durum raporu olusturuldu.");
    }

    private static string? RaporFiltresiDogrula(RaporFiltreDto? filtre)
    {
        if (filtre == null)
        {
            return null;
        }

        if (filtre.BaslangicTarihi.HasValue &&
            filtre.BitisTarihi.HasValue &&
            filtre.BaslangicTarihi.Value.Date > filtre.BitisTarihi.Value.Date)
        {
            return "Baslangic tarihi bitis tarihinden buyuk olamaz.";
        }

        if (filtre.KlinikId.HasValue && filtre.KlinikId.Value <= 0)
        {
            return "Gecersiz klinik filtresi.";
        }

        if (filtre.VeterinerHekimId.HasValue && filtre.VeterinerHekimId.Value <= 0)
        {
            return "Gecersiz veteriner hekim filtresi.";
        }

        if (filtre.YaklasanGunSayisi < 1 || filtre.YaklasanGunSayisi > RaporApiServisi.MaksimumYaklasanGunSayisi)
        {
            return $"Yaklasan gun sayisi 1 ile {RaporApiServisi.MaksimumYaklasanGunSayisi} arasinda olmalidir.";
        }

        return null;
    }
}
