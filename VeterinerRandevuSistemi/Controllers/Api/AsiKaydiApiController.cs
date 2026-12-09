using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Controllers.Api;

[Authorize]
[Route("api/asi-kayitlari")]
public class AsiKaydiApiController : TemelApiController
{
    private readonly IRaporApiServisi _raporApiServisi;
    private readonly IAsiKaydiServisi _asiKaydiServisi;

    public AsiKaydiApiController(
        IRaporApiServisi raporApiServisi,
        IAsiKaydiServisi asiKaydiServisi)
    {
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
        _asiKaydiServisi = asiKaydiServisi ?? throw new ArgumentNullException(nameof(asiKaydiServisi));
    }

    [HttpGet]
    public async Task<ActionResult<ApiYanitDto<SayfaliSonucDto<AsiKaydiDto>>>> Listele(
        [FromQuery] SayfalamaParametreDto? sayfalama,
        [FromQuery] int? evcilHayvanId = null,
        CancellationToken iptalBelirteci = default)
    {
        if (evcilHayvanId.HasValue && evcilHayvanId.Value <= 0)
        {
            return GecersizIstekYanit<SayfaliSonucDto<AsiKaydiDto>>("Gecersiz evcil hayvan filtresi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<SayfaliSonucDto<AsiKaydiDto>>();
        }

        bool tumKayitlaraYetkiliMi = AdminMi() || VeterinerMi();

        if (!tumKayitlaraYetkiliMi && evcilHayvanId.HasValue)
        {
            KayitErisimSonucu<EvcilHayvanDto> hayvanErisimi = await _raporApiServisi.EvcilHayvanGetirAsync(
                evcilHayvanId.Value,
                kullaniciId,
                adminMi: false,
                iptalBelirteci);

            if (!hayvanErisimi.BulunduMu)
            {
                return BulunamadiYanit<SayfaliSonucDto<AsiKaydiDto>>("Secilen evcil hayvan bulunamadi.");
            }

            if (!hayvanErisimi.YetkiliMi)
            {
                return YetkisizErisimYanit<SayfaliSonucDto<AsiKaydiDto>>("Bu evcil hayvanin asi kayitlarina erisim yetkiniz yok.");
            }
        }

        SayfaliSonucDto<AsiKaydiDto> sonuc = await _raporApiServisi.AsiKayitlariniGetirAsync(
            sayfalama,
            evcilHayvanId,
            kullaniciId,
            tumKayitlaraYetkiliMi,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Asi kayitlari basariyla listelendi.");
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiYanitDto<AsiKaydiDto>>> Detay(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<AsiKaydiDto>("Gecersiz asi kaydi kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<AsiKaydiDto>();
        }

        bool tumKayitlaraYetkiliMi = AdminMi() || VeterinerMi();
        KayitErisimSonucu<AsiKaydiDto> erisim = await _raporApiServisi.AsiKaydiGetirAsync(
            id,
            kullaniciId,
            tumKayitlaraYetkiliMi,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return BulunamadiYanit<AsiKaydiDto>("Asi kaydi bulunamadi.");
        }

        if (!erisim.YetkiliMi || erisim.Veri == null)
        {
            return YetkisizErisimYanit<AsiKaydiDto>("Bu asi kaydina erisim yetkiniz yok.");
        }

        return BasariliYanit(erisim.Veri, "Asi kaydi bilgileri getirildi.");
    }

    [HttpPost]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    public async Task<ActionResult<ApiYanitDto<AsiKaydiDto>>> Olustur(
        [FromBody] AsiKaydiIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<AsiKaydiDto>();
        }

        KayitErisimSonucu<EvcilHayvanDto> hayvanErisimi = await _raporApiServisi.EvcilHayvanGetirAsync(
            istek.EvcilHayvanId,
            kullaniciId,
            adminMi: true,
            iptalBelirteci);

        if (!hayvanErisimi.BulunduMu)
        {
            return BulunamadiYanit<AsiKaydiDto>("Secilen evcil hayvan bulunamadi.");
        }

        AsiKaydi yeniKayit = new AsiKaydi
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            AsiAdi = istek.AsiAdi,
            YapilmaTarihi = istek.YapilmaTarihi,
            SonrakiDozTarihi = istek.SonrakiDozTarihi,
            Notlar = istek.Notlar
        };

        ServisSonucu<AsiKaydi> sonuc = await _asiKaydiServisi.OlusturAsync(
            yeniKayit,
            kullaniciId,
            yoneticiVeyaVeterinerMi: true);

        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return GecersizIstekYanit<AsiKaydiDto>(sonuc.Mesaj);
        }

        KayitErisimSonucu<AsiKaydiDto> olusturulan = await _raporApiServisi.AsiKaydiGetirAsync(
            sonuc.Veri.Id,
            kullaniciId,
            tumKayitlaraYetkiliMi: true,
            iptalBelirteci);

        if (!olusturulan.BulunduMu || olusturulan.Veri == null)
        {
            return BulunamadiYanit<AsiKaydiDto>("Olusturulan asi kaydina ulasilamadi.");
        }

        return OlusturulduYanit(
            nameof(Detay),
            new { id = olusturulan.Veri.Id },
            olusturulan.Veri,
            "Asi kaydi basariyla olusturuldu.");
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    public async Task<ActionResult<ApiYanitDto<AsiKaydiDto>>> Guncelle(
        int id,
        [FromBody] AsiKaydiIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<AsiKaydiDto>("Gecersiz asi kaydi kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<AsiKaydiDto>();
        }

        KayitErisimSonucu<AsiKaydiDto> mevcut = await _raporApiServisi.AsiKaydiGetirAsync(
            id,
            kullaniciId,
            tumKayitlaraYetkiliMi: true,
            iptalBelirteci);

        if (!mevcut.BulunduMu)
        {
            return BulunamadiYanit<AsiKaydiDto>("Guncellenecek asi kaydi bulunamadi.");
        }

        KayitErisimSonucu<EvcilHayvanDto> hayvanErisimi = await _raporApiServisi.EvcilHayvanGetirAsync(
            istek.EvcilHayvanId,
            kullaniciId,
            adminMi: true,
            iptalBelirteci);

        if (!hayvanErisimi.BulunduMu)
        {
            return BulunamadiYanit<AsiKaydiDto>("Secilen evcil hayvan bulunamadi.");
        }

        AsiKaydi guncellenecek = new AsiKaydi
        {
            Id = id,
            EvcilHayvanId = istek.EvcilHayvanId,
            AsiAdi = istek.AsiAdi,
            YapilmaTarihi = istek.YapilmaTarihi,
            SonrakiDozTarihi = istek.SonrakiDozTarihi,
            Notlar = istek.Notlar
        };

        ServisSonucu<AsiKaydi> sonuc = await _asiKaydiServisi.GuncelleAsync(
            guncellenecek,
            kullaniciId,
            yoneticiVeyaVeterinerMi: true);

        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<AsiKaydiDto>(sonuc.Mesaj);
        }

        KayitErisimSonucu<AsiKaydiDto> guncel = await _raporApiServisi.AsiKaydiGetirAsync(
            id,
            kullaniciId,
            tumKayitlaraYetkiliMi: true,
            iptalBelirteci);

        if (!guncel.BulunduMu || guncel.Veri == null)
        {
            return BulunamadiYanit<AsiKaydiDto>("Asi kaydi bulunamadi.");
        }

        return BasariliYanit(guncel.Veri, "Asi kaydi basariyla guncellendi.");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolVeteriner}")]
    public async Task<ActionResult<ApiYanitDto<object>>> Sil(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<object>("Gecersiz asi kaydi kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<object>();
        }

        KayitErisimSonucu<AsiKaydiDto> mevcut = await _raporApiServisi.AsiKaydiGetirAsync(
            id,
            kullaniciId,
            tumKayitlaraYetkiliMi: true,
            iptalBelirteci);

        if (!mevcut.BulunduMu)
        {
            return BulunamadiYanit<object>("Silinecek asi kaydi bulunamadi.");
        }

        ServisSonucu sonuc = await _asiKaydiServisi.SilAsync(id, kullaniciId, yoneticiVeyaVeterinerMi: true);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<object>(sonuc.Mesaj);
        }

        return BasariliYanit<object>(new { Id = id }, "Asi kaydi basariyla silindi.");
    }
}
