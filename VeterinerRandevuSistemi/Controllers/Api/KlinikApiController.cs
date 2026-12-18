using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Controllers.Api;

[Route("api/klinikler")]
public class KlinikApiController : TemelApiController
{
    private readonly IRaporApiServisi _raporApiServisi;
    private readonly IKlinikServisi _klinikServisi;

    public KlinikApiController(
        IRaporApiServisi raporApiServisi,
        IKlinikServisi klinikServisi)
    {
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
        _klinikServisi = klinikServisi ?? throw new ArgumentNullException(nameof(klinikServisi));
    }

    [HttpGet]
    public async Task<ActionResult<ApiYanitDto<SayfaliSonucDto<KlinikDto>>>> Listele(
        [FromQuery] SayfalamaParametreDto? sayfalama,
        [FromQuery] string? arama = null,
        CancellationToken iptalBelirteci = default)
    {
        SayfaliSonucDto<KlinikDto> sonuc = await _raporApiServisi.KlinikleriGetirAsync(
            sayfalama,
            arama,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Klinikler basariyla listelendi.");
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiYanitDto<KlinikDto>>> Detay(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<KlinikDto>("Gecersiz klinik kimligi.");
        }

        KlinikDto? klinik = await _raporApiServisi.KlinikGetirAsync(id, iptalBelirteci);
        if (klinik == null)
        {
            return BulunamadiYanit<KlinikDto>("Klinik bulunamadi.");
        }

        return BasariliYanit(klinik, "Klinik bilgileri getirildi.");
    }

    [HttpPost]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<KlinikDto>>> Olustur(
        [FromBody] KlinikIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        Klinik yeniKlinik = new Klinik
        {
            Ad = istek.Ad,
            Adres = istek.Adres,
            Telefon = istek.Telefon,
            CalismaSaatiModu = istek.CalismaSaatiModu,
            AcilisSaati = istek.AcilisSaati,
            KapanisSaati = istek.KapanisSaati
        };

        ServisSonucu<Klinik> sonuc = await _klinikServisi.OlusturAsync(yeniKlinik);
        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return GecersizIstekYanit<KlinikDto>(sonuc.Mesaj);
        }

        KlinikDto? olusturulan = await _raporApiServisi.KlinikGetirAsync(sonuc.Veri.Id, iptalBelirteci);
        if (olusturulan == null)
        {
            return BulunamadiYanit<KlinikDto>("Olusturulan klinik kaydina ulasilamadi.");
        }

        return OlusturulduYanit(
            nameof(Detay),
            new { id = olusturulan.Id },
            olusturulan,
            "Klinik basariyla olusturuldu.");
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<KlinikDto>>> Guncelle(
        int id,
        [FromBody] KlinikIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<KlinikDto>("Gecersiz klinik kimligi.");
        }

        KlinikDto? mevcut = await _raporApiServisi.KlinikGetirAsync(id, iptalBelirteci);
        if (mevcut == null)
        {
            return BulunamadiYanit<KlinikDto>("Guncellenecek klinik bulunamadi.");
        }

        Klinik guncellenecek = new Klinik
        {
            Id = id,
            Ad = istek.Ad,
            Adres = istek.Adres,
            Telefon = istek.Telefon,
            CalismaSaatiModu = istek.CalismaSaatiModu,
            AcilisSaati = istek.AcilisSaati,
            KapanisSaati = istek.KapanisSaati
        };

        ServisSonucu<Klinik> sonuc = await _klinikServisi.GuncelleAsync(guncellenecek);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<KlinikDto>(sonuc.Mesaj);
        }

        KlinikDto? guncel = await _raporApiServisi.KlinikGetirAsync(id, iptalBelirteci);
        if (guncel == null)
        {
            return BulunamadiYanit<KlinikDto>("Klinik bulunamadi.");
        }

        return BasariliYanit(guncel, "Klinik basariyla guncellendi.");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = VeriBaslatici.RolAdmin)]
    public async Task<ActionResult<ApiYanitDto<object>>> Sil(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<object>("Gecersiz klinik kimligi.");
        }

        KlinikDto? mevcut = await _raporApiServisi.KlinikGetirAsync(id, iptalBelirteci);
        if (mevcut == null)
        {
            return BulunamadiYanit<object>("Silinecek klinik bulunamadi.");
        }

        ServisSonucu sonuc = await _klinikServisi.SilAsync(id);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<object>(sonuc.Mesaj);
        }

        return BasariliYanit<object>(new { Id = id }, "Klinik basariyla silindi.");
    }
}
