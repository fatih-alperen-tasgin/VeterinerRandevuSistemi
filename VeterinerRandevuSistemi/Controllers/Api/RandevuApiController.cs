using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Controllers.Api;

[Authorize]
[Route("api/randevular")]
public class RandevuApiController : TemelApiController
{
    private readonly IRaporApiServisi _raporApiServisi;
    private readonly IRandevuServisi _randevuServisi;

    public RandevuApiController(
        IRaporApiServisi raporApiServisi,
        IRandevuServisi randevuServisi)
    {
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
        _randevuServisi = randevuServisi ?? throw new ArgumentNullException(nameof(randevuServisi));
    }

    [HttpGet]
    public async Task<ActionResult<ApiYanitDto<SayfaliSonucDto<RandevuDto>>>> Listele(
        [FromQuery] SayfalamaParametreDto? sayfalama,
        [FromQuery] RaporFiltreDto? filtre,
        CancellationToken iptalBelirteci = default)
    {
        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<SayfaliSonucDto<RandevuDto>>();
        }

        string? filtreHatasi = FiltreDogrula(filtre);
        if (filtreHatasi != null)
        {
            return GecersizIstekYanit<SayfaliSonucDto<RandevuDto>>(filtreHatasi);
        }

        bool adminMi = AdminMi();
        bool veterinerMi = VeterinerMi();

        SayfaliSonucDto<RandevuDto> sonuc = await _raporApiServisi.RandevulariGetirAsync(
            sayfalama,
            filtre,
            kullaniciId,
            adminMi,
            veterinerMi,
            iptalBelirteci);

        return BasariliYanit(sonuc, "Randevular basariyla listelendi.");
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiYanitDto<RandevuDto>>> Detay(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<RandevuDto>("Gecersiz randevu kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<RandevuDto>();
        }

        KayitErisimSonucu<RandevuDto> erisim = await _raporApiServisi.RandevuGetirAsync(
            id,
            kullaniciId,
            AdminMi(),
            VeterinerMi(),
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return BulunamadiYanit<RandevuDto>("Randevu bulunamadi.");
        }

        if (!erisim.YetkiliMi || erisim.Veri == null)
        {
            return YetkisizErisimYanit<RandevuDto>("Bu randevu kaydina erisim yetkiniz yok.");
        }

        return BasariliYanit(erisim.Veri, "Randevu bilgileri getirildi.");
    }

    [HttpPost]
    public async Task<ActionResult<ApiYanitDto<RandevuDto>>> Olustur(
        [FromBody] RandevuOlusturIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<RandevuDto>();
        }

        bool adminMi = AdminMi();

        KayitErisimSonucu<EvcilHayvanDto> hayvanErisimi = await _raporApiServisi.EvcilHayvanGetirAsync(
            istek.EvcilHayvanId,
            kullaniciId,
            adminMi,
            iptalBelirteci);

        if (!hayvanErisimi.BulunduMu)
        {
            return BulunamadiYanit<RandevuDto>("Secilen evcil hayvan bulunamadi.");
        }

        if (!hayvanErisimi.YetkiliMi)
        {
            return YetkisizErisimYanit<RandevuDto>("Yalnizca kendi evcil hayvaniniz icin randevu olusturabilirsiniz.");
        }

        ServisSonucu<Randevu> sonuc = await _randevuServisi.OlusturAsync(
            istek.EvcilHayvanId,
            istek.HizmetId,
            istek.VeterinerHekimId,
            istek.RandevuTarihi,
            kullaniciId,
            adminMi);

        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return GecersizIstekYanit<RandevuDto>(sonuc.Mesaj);
        }

        KayitErisimSonucu<RandevuDto> olusturulan = await _raporApiServisi.RandevuGetirAsync(
            sonuc.Veri.Id,
            kullaniciId,
            adminMi,
            veterinerMi: false,
            iptalBelirteci);

        if (!olusturulan.BulunduMu || olusturulan.Veri == null)
        {
            return BulunamadiYanit<RandevuDto>("Olusturulan randevu kaydina ulasilamadi.");
        }

        return OlusturulduYanit(
            nameof(Detay),
            new { id = olusturulan.Veri.Id },
            olusturulan.Veri,
            "Randevu basariyla olusturuldu.");
    }

    [HttpPatch("{id:int}/durum")]
    public async Task<ActionResult<ApiYanitDto<RandevuDto>>> DurumGuncelle(
        int id,
        [FromBody] RandevuDurumIstekDto istek,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<RandevuDto>("Gecersiz randevu kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<RandevuDto>();
        }

        bool adminMi = AdminMi();
        bool veterinerMi = VeterinerMi();

        KayitErisimSonucu<RandevuDto> erisim = await _raporApiServisi.RandevuGetirAsync(
            id,
            kullaniciId,
            adminMi,
            veterinerMi,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return BulunamadiYanit<RandevuDto>("Randevu bulunamadi.");
        }

        if (!erisim.YetkiliMi)
        {
            return YetkisizErisimYanit<RandevuDto>("Bu randevunun durumunu degistirme yetkiniz yok.");
        }

        string yeniDurum = istek.Durum.Trim();
        ServisSonucu<Randevu> sonuc;

        if (adminMi || veterinerMi)
        {
            sonuc = await _randevuServisi.DurumGuncelleAsync(id, yeniDurum, kullaniciId, adminMi);
        }
        else
        {
            if (!string.Equals(yeniDurum, RandevuServisi.DurumIptalEdildi, StringComparison.Ordinal))
            {
                return YetkisizErisimYanit<RandevuDto>("Uye kullanicilar yalnizca kendi randevularini iptal edebilir.");
            }

            sonuc = await _randevuServisi.UyeRandevuIptalEtAsync(id, kullaniciId);
        }

        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<RandevuDto>(sonuc.Mesaj);
        }

        KayitErisimSonucu<RandevuDto> guncel = await _raporApiServisi.RandevuGetirAsync(
            id,
            kullaniciId,
            adminMi,
            veterinerMi,
            iptalBelirteci);

        if (!guncel.BulunduMu || guncel.Veri == null)
        {
            return BulunamadiYanit<RandevuDto>("Randevu bulunamadi.");
        }

        return BasariliYanit(guncel.Veri, "Randevu durumu basariyla guncellendi.");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{VeriBaslatici.RolAdmin},{VeriBaslatici.RolUye}")]
    public async Task<ActionResult<ApiYanitDto<object>>> Sil(
        int id,
        CancellationToken iptalBelirteci = default)
    {
        if (id <= 0)
        {
            return GecersizIstekYanit<object>("Gecersiz randevu kimligi.");
        }

        string? kullaniciId = AktifKullaniciId();
        if (kullaniciId == null)
        {
            return KimlikDogrulamaGerekliYanit<object>();
        }

        bool adminMi = AdminMi();
        KayitErisimSonucu<RandevuDto> erisim = await _raporApiServisi.RandevuGetirAsync(
            id,
            kullaniciId,
            adminMi,
            veterinerMi: false,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return BulunamadiYanit<object>("Silinecek randevu bulunamadi.");
        }

        if (!erisim.YetkiliMi)
        {
            return YetkisizErisimYanit<object>("Bu randevuyu silme yetkiniz yok.");
        }

        ServisSonucu sonuc = await _randevuServisi.SilAsync(id, kullaniciId, adminMi);
        if (!sonuc.Basarili)
        {
            return GecersizIstekYanit<object>(sonuc.Mesaj);
        }

        return BasariliYanit<object>(new { Id = id }, "Randevu basariyla silindi.");
    }

    private static string? FiltreDogrula(RaporFiltreDto? filtre)
    {
        if (filtre == null)
        {
            return null;
        }

        if (filtre.KlinikId.HasValue && filtre.KlinikId.Value <= 0)
        {
            return "Gecersiz klinik filtresi.";
        }

        if (filtre.VeterinerHekimId.HasValue && filtre.VeterinerHekimId.Value <= 0)
        {
            return "Gecersiz veteriner hekim filtresi.";
        }

        if (filtre.BaslangicTarihi.HasValue &&
            filtre.BitisTarihi.HasValue &&
            filtre.BaslangicTarihi.Value.Date > filtre.BitisTarihi.Value.Date)
        {
            return "Baslangic tarihi bitis tarihinden buyuk olamaz.";
        }

        return null;
    }
}
