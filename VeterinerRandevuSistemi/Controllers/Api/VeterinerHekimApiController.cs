using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Controllers.Api;

[Route("api/veteriner-hekimler")]
public class VeterinerHekimApiController : TemelApiController
{
    private readonly IRaporApiServisi _raporApiServisi;
    private readonly IVeterinerHekimServisi _veterinerHekimServisi;

    public VeterinerHekimApiController(
        IRaporApiServisi raporApiServisi,
        IVeterinerHekimServisi veterinerHekimServisi)
    {
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
        _veterinerHekimServisi = veterinerHekimServisi ?? throw new ArgumentNullException(nameof(veterinerHekimServisi));
    }

    [HttpGet]
    public async Task<ActionResult<ApiYanitDto<SayfaliSonucDto<VeterinerHekimDto>>>> Listele(
        [FromQuery] SayfalamaParametreDto? sayfalama,
        [FromQuery] int? klinikId = null,
        CancellationToken iptalBelirteci = default)
    {
        if (klinikId.HasValue && klinikId.Value <= 0)
        {
            return GecersizIstekYanit<SayfaliSonucDto<VeterinerHekimDto>>("Gecersiz klinik filtresi.");
        }

        SayfaliSonucDto<VeterinerHekimDto> sonuc = await _raporApiServisi.VeterinerHekimleriGetirAsync(
            sayfalama,
            klinikId,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Veteriner hekimler basariyla listelendi.");
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiYanitDto<VeterinerHekimDto>>> Detay(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<VeterinerHekimDto>("Gecersiz veteriner hekim kimligi.");
        }

        VeterinerHekimDto? hekim = await _raporApiServisi.VeterinerHekimGetirAsync(id, iptalBelirteci);
        if (hekim == null)
        {
            return BulunamadiYanit<VeterinerHekimDto>("Veteriner hekim bulunamadi.");
        }

        return BasariliYanit(hekim, "Veteriner hekim bilgileri getirildi.");
    }

    [HttpPost]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<VeterinerHekimDto>>> Olustur(
        [FromBody] VeterinerHekimIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        VeterinerHekim yeniHekim = new VeterinerHekim
        {
            KlinikId = istek.KlinikId,
            KullaniciId = istek.KullaniciId,
            AdSoyad = istek.AdSoyad,
            UzmanlikAlani = istek.UzmanlikAlani,
            CalismaBaslangic = istek.CalismaBaslangic,
            CalismaBitis = istek.CalismaBitis
        };

        ServisSonucu<VeterinerHekim> sonuc = await _veterinerHekimServisi.OlusturAsync(yeniHekim);
        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return GecersizIstekYanit<VeterinerHekimDto>(sonuc.Mesaj);
        }

        VeterinerHekimDto? olusturulan = await _raporApiServisi.VeterinerHekimGetirAsync(sonuc.Veri.Id, iptalBelirteci);
        if (olusturulan == null)
        {
            return BulunamadiYanit<VeterinerHekimDto>("Olusturulan veteriner hekim kaydina ulasilamadi.");
        }

        return OlusturulduYanit(
            nameof(Detay),
            new { id = olusturulan.Id },
            olusturulan,
            "Veteriner hekim basariyla olusturuldu.");
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<VeterinerHekimDto>>> Guncelle(
        int id,
        [FromBody] VeterinerHekimIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<VeterinerHekimDto>("Gecersiz veteriner hekim kimligi.");
        }

        VeterinerHekimDto? mevcut = await _raporApiServisi.VeterinerHekimGetirAsync(id, iptalBelirteci);
        if (mevcut == null)
        {
            return BulunamadiYanit<VeterinerHekimDto>("Guncellenecek veteriner hekim bulunamadi.");
        }

        VeterinerHekim guncellenecek = new VeterinerHekim
        {
            Id = id,
            KlinikId = istek.KlinikId,
            KullaniciId = istek.KullaniciId,
            AdSoyad = istek.AdSoyad,
            UzmanlikAlani = istek.UzmanlikAlani,
            CalismaBaslangic = istek.CalismaBaslangic,
            CalismaBitis = istek.CalismaBitis
        };

        ServisSonucu<VeterinerHekim> sonuc = await _veterinerHekimServisi.GuncelleAsync(guncellenecek);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<VeterinerHekimDto>(sonuc.Mesaj);
        }

        VeterinerHekimDto? guncel = await _raporApiServisi.VeterinerHekimGetirAsync(id, iptalBelirteci);
        if (guncel == null)
        {
            return BulunamadiYanit<VeterinerHekimDto>("Veteriner hekim bulunamadi.");
        }

        return BasariliYanit(guncel, "Veteriner hekim basariyla guncellendi.");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<object>>> Sil(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<object>("Gecersiz veteriner hekim kimligi.");
        }

        VeterinerHekimDto? mevcut = await _raporApiServisi.VeterinerHekimGetirAsync(id, iptalBelirteci);
        if (mevcut == null)
        {
            return BulunamadiYanit<object>("Silinecek veteriner hekim bulunamadi.");
        }

        ServisSonucu sonuc = await _veterinerHekimServisi.SilAsync(id);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<object>(sonuc.Mesaj);
        }

        return BasariliYanit<object>(new { Id = id }, "Veteriner hekim basariyla silindi.");
    }
}
