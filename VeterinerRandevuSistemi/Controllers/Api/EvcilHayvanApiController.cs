using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Controllers.Api;

[Authorize]
[Route("api/evcil-hayvanlar")]
public class EvcilHayvanApiController : TemelApiController
{
    private readonly IRaporApiServisi _raporApiServisi;
    private readonly IEvcilHayvanServisi _evcilHayvanServisi;

    public EvcilHayvanApiController(
        IRaporApiServisi raporApiServisi,
        IEvcilHayvanServisi evcilHayvanServisi)
    {
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
        _evcilHayvanServisi = evcilHayvanServisi ?? throw new ArgumentNullException(nameof(evcilHayvanServisi));
    }

    [HttpGet]
    public async Task<ActionResult<ApiYanitDto<SayfaliSonucDto<EvcilHayvanDto>>>> Listele(
        [FromQuery] SayfalamaParametreDto? sayfalama,
        CancellationToken iptalBelirteci = default)
    {
        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<SayfaliSonucDto<EvcilHayvanDto>>();
        }

        bool adminMi = AdminMi();
        SayfaliSonucDto<EvcilHayvanDto> sonuc = await _raporApiServisi.EvcilHayvanlariGetirAsync(
            sayfalama,
            kullaniciId,
            adminMi,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Evcil hayvanlar basariyla listelendi.");
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiYanitDto<EvcilHayvanDto>>> Detay(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<EvcilHayvanDto>("Gecersiz evcil hayvan kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<EvcilHayvanDto>();
        }

        KayitErisimSonucu<EvcilHayvanDto> erisim = await _raporApiServisi.EvcilHayvanGetirAsync(
            id,
            kullaniciId,
            AdminMi(),
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return BulunamadiYanit<EvcilHayvanDto>("Evcil hayvan kaydi bulunamadi.");
        }

        if (!erisim.YetkiliMi || erisim.Veri == null)
        {
            return YetkisizErisimYanit<EvcilHayvanDto>("Bu evcil hayvan kaydina erisim yetkiniz yok.");
        }

        return BasariliYanit(erisim.Veri, "Evcil hayvan bilgileri getirildi.");
    }

    [HttpPost]
    public async Task<ActionResult<ApiYanitDto<EvcilHayvanDto>>> Olustur(
        [FromBody] EvcilHayvanIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<EvcilHayvanDto>();
        }

        EvcilHayvan yeniHayvan = new EvcilHayvan
        {
            SahipKullaniciId = kullaniciId,
            Ad = istek.Ad,
            Tur = istek.Tur,
            Irk = istek.Irk,
            DogumTarihi = istek.DogumTarihi,
            KiloKg = istek.KiloKg
        };

        ServisSonucu<EvcilHayvan> sonuc = await _evcilHayvanServisi.OlusturAsync(yeniHayvan, kullaniciId);
        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return GecersizIstekYanit<EvcilHayvanDto>(sonuc.Mesaj);
        }

        KayitErisimSonucu<EvcilHayvanDto> olusturulan = await _raporApiServisi.EvcilHayvanGetirAsync(
            sonuc.Veri.Id,
            kullaniciId,
            AdminMi(),
            iptalBelirteci);

        if (!olusturulan.BulunduMu || olusturulan.Veri == null)
        {
            return BulunamadiYanit<EvcilHayvanDto>("Olusturulan evcil hayvan kaydina ulasilamadi.");
        }

        return OlusturulduYanit(
            nameof(Detay),
            new { id = olusturulan.Veri.Id },
            olusturulan.Veri,
            "Evcil hayvan kaydi basariyla olusturuldu.");
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiYanitDto<EvcilHayvanDto>>> Guncelle(
        int id,
        [FromBody] EvcilHayvanIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<EvcilHayvanDto>("Gecersiz evcil hayvan kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<EvcilHayvanDto>();
        }

        bool adminMi = AdminMi();
        KayitErisimSonucu<EvcilHayvanDto> erisim = await _raporApiServisi.EvcilHayvanGetirAsync(
            id,
            kullaniciId,
            adminMi,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return BulunamadiYanit<EvcilHayvanDto>("Guncellenecek evcil hayvan kaydi bulunamadi.");
        }

        if (!erisim.YetkiliMi || erisim.Veri == null)
        {
            return YetkisizErisimYanit<EvcilHayvanDto>("Bu evcil hayvan kaydini guncelleme yetkiniz yok.");
        }

        EvcilHayvan guncellenecek = new EvcilHayvan
        {
            Id = id,
            SahipKullaniciId = erisim.Veri.SahipKullaniciId,
            Ad = istek.Ad,
            Tur = istek.Tur,
            Irk = istek.Irk,
            DogumTarihi = istek.DogumTarihi,
            KiloKg = istek.KiloKg,
            FotografYolu = erisim.Veri.FotografYolu
        };

        ServisSonucu<EvcilHayvan> sonuc = await _evcilHayvanServisi.GuncelleAsync(guncellenecek, kullaniciId, adminMi);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<EvcilHayvanDto>(sonuc.Mesaj);
        }

        KayitErisimSonucu<EvcilHayvanDto> guncel = await _raporApiServisi.EvcilHayvanGetirAsync(
            id,
            kullaniciId,
            adminMi,
            iptalBelirteci);

        if (!guncel.BulunduMu || guncel.Veri == null)
        {
            return BulunamadiYanit<EvcilHayvanDto>("Evcil hayvan kaydi bulunamadi.");
        }

        return BasariliYanit(guncel.Veri, "Evcil hayvan kaydi basariyla guncellendi.");
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiYanitDto<object>>> Sil(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<object>("Gecersiz evcil hayvan kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<object>();
        }

        bool adminMi = AdminMi();
        KayitErisimSonucu<EvcilHayvanDto> erisim = await _raporApiServisi.EvcilHayvanGetirAsync(
            id,
            kullaniciId,
            adminMi,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return BulunamadiYanit<object>("Silinecek evcil hayvan kaydi bulunamadi.");
        }

        if (!erisim.YetkiliMi)
        {
            return YetkisizErisimYanit<object>("Bu evcil hayvan kaydini silme yetkiniz yok.");
        }

        ServisSonucu sonuc = await _evcilHayvanServisi.SilAsync(id, kullaniciId, adminMi);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<object>(sonuc.Mesaj);
        }

        return BasariliYanit<object>(new { Id = id }, "Evcil hayvan kaydi basariyla silindi.");
    }
}
