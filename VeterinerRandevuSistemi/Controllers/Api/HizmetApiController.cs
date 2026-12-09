using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Controllers.Api;

[Route("api/hizmetler")]
public class HizmetApiController : TemelApiController
{
    private readonly IRaporApiServisi _raporApiServisi;
    private readonly IHizmetServisi _hizmetServisi;

    public HizmetApiController(
        IRaporApiServisi raporApiServisi,
        IHizmetServisi hizmetServisi)
    {
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
        _hizmetServisi = hizmetServisi ?? throw new ArgumentNullException(nameof(hizmetServisi));
    }

    [HttpGet]
    public async Task<ActionResult<ApiYanitDto<SayfaliSonucDto<HizmetDto>>>> Listele(
        [FromQuery] SayfalamaParametreDto? sayfalama,
        [FromQuery] string? arama = null,
        [FromQuery] int? klinikId = null,
        CancellationToken iptalBelirteci = default)
    {
        if (klinikId.HasValue && klinikId.Value <= 0)
        {
            return GecersizIstekYanit<SayfaliSonucDto<HizmetDto>>("Gecersiz klinik filtresi.");
        }

        SayfaliSonucDto<HizmetDto> sonuc = await _raporApiServisi.HizmetleriGetirAsync(
            sayfalama,
            arama,
            klinikId,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Hizmetler basariyla listelendi.");
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiYanitDto<HizmetDto>>> Detay(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<HizmetDto>("Gecersiz hizmet kimligi.");
        }

        HizmetDto? hizmet = await _raporApiServisi.HizmetGetirAsync(id, iptalBelirteci);
        if (hizmet == null)
        {
            return BulunamadiYanit<HizmetDto>("Hizmet bulunamadi.");
        }

        return BasariliYanit(hizmet, "Hizmet bilgileri getirildi.");
    }

    [HttpPost]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<HizmetDto>>> Olustur(
        [FromBody] HizmetIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        Hizmet yeniHizmet = new Hizmet
        {
            KlinikId = istek.KlinikId,
            Ad = istek.Ad,
            Aciklama = istek.Aciklama,
            SureDakika = istek.SureDakika,
            Ucret = istek.Ucret
        };

        ServisSonucu<Hizmet> sonuc = await _hizmetServisi.OlusturAsync(yeniHizmet);
        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return GecersizIstekYanit<HizmetDto>(sonuc.Mesaj);
        }

        HizmetDto? olusturulan = await _raporApiServisi.HizmetGetirAsync(sonuc.Veri.Id, iptalBelirteci);
        if (olusturulan == null)
        {
            return BulunamadiYanit<HizmetDto>("Olusturulan hizmet kaydina ulasilamadi.");
        }

        return OlusturulduYanit(
            nameof(Detay),
            new { id = olusturulan.Id },
            olusturulan,
            "Hizmet basariyla olusturuldu.");
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<HizmetDto>>> Guncelle(
        int id,
        [FromBody] HizmetIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<HizmetDto>("Gecersiz hizmet kimligi.");
        }

        HizmetDto? mevcut = await _raporApiServisi.HizmetGetirAsync(id, iptalBelirteci);
        if (mevcut == null)
        {
            return BulunamadiYanit<HizmetDto>("Guncellenecek hizmet bulunamadi.");
        }

        Hizmet guncellenecek = new Hizmet
        {
            Id = id,
            KlinikId = istek.KlinikId,
            Ad = istek.Ad,
            Aciklama = istek.Aciklama,
            SureDakika = istek.SureDakika,
            Ucret = istek.Ucret
        };

        ServisSonucu<Hizmet> sonuc = await _hizmetServisi.GuncelleAsync(guncellenecek);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<HizmetDto>(sonuc.Mesaj);
        }

        HizmetDto? guncel = await _raporApiServisi.HizmetGetirAsync(id, iptalBelirteci);
        if (guncel == null)
        {
            return BulunamadiYanit<HizmetDto>("Hizmet bulunamadi.");
        }

        return BasariliYanit(guncel, "Hizmet basariyla guncellendi.");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<object>>> Sil(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<object>("Gecersiz hizmet kimligi.");
        }

        HizmetDto? mevcut = await _raporApiServisi.HizmetGetirAsync(id, iptalBelirteci);
        if (mevcut == null)
        {
            return BulunamadiYanit<object>("Silinecek hizmet bulunamadi.");
        }

        ServisSonucu sonuc = await _hizmetServisi.SilAsync(id);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<object>(sonuc.Mesaj);
        }

        return BasariliYanit<object>(new { Id = id }, "Hizmet basariyla silindi.");
    }
}
