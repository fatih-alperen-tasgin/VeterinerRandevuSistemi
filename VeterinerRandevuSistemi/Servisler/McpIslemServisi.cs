using System.Globalization;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class McpIslemServisi : IMcpIslemServisi
{
    private const int MaksimumMuayeneNotuUzunlugu = 1000;

    private static readonly string[] UyeVeyaAdminRoller =
    [
        VeriBaslatici.RolUye,
        VeriBaslatici.RolAdmin
    ];

    private static readonly string[] HekimVeyaAdminRoller =
    [
        VeriBaslatici.RolAdmin,
        VeriBaslatici.RolVeteriner
    ];

    private static readonly string[] GecerliRandevuDurumlari =
    [
        RandevuServisi.DurumBekliyor,
        RandevuServisi.DurumOnaylandi,
        RandevuServisi.DurumReddedildi,
        RandevuServisi.DurumTamamlandi,
        RandevuServisi.DurumIptalEdildi
    ];

    private readonly IMcpKimlikBaglami _kimlikBaglami;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IRaporApiServisi _raporApiServisi;

    public McpIslemServisi(
        IMcpKimlikBaglami kimlikBaglami,
        IRandevuServisi randevuServisi,
        IRaporApiServisi raporApiServisi)
    {
        _kimlikBaglami = kimlikBaglami ?? throw new ArgumentNullException(nameof(kimlikBaglami));
        _randevuServisi = randevuServisi ?? throw new ArgumentNullException(nameof(randevuServisi));
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
    }

    public async Task<McpYanitDto<RandevuDto>> RandevuOlusturAsync(
        int evcilHayvanId,
        int klinikId,
        int hizmetId,
        int veterinerHekimId,
        string randevuTarihi,
        string? notlar = null,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<RandevuDto>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<RandevuDto>(UyeVeyaAdminRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        if (evcilHayvanId <= 0 || klinikId <= 0 || hizmetId <= 0 || veterinerHekimId <= 0)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.GecersizGirdi,
                "Evcil hayvan, klinik, hizmet ve veteriner hekim kimlikleri 0'dan buyuk olmalidir.");
        }

        if (!TarihSaatAyristir(randevuTarihi, out DateTime ayristirilanTarih))
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.GecersizGirdi,
                "Randevu tarihi gecersiz. Ornek ISO-8601 bicimi: 2026-12-20T14:30:00.");
        }

        if (ayristirilanTarih <= DateTime.Now)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.GecersizGirdi,
                "Gecmis bir tarih veya saate randevu olusturulamaz.");
        }

        // Randevu varliginda yalnizca hekim/admin muayene notu alani bulundugu icin
        // uye tarafi notlar parametresi MuayeneNotu alanina yazilmaz.
        _ = notlar;

        string kullaniciId = _kimlikBaglami.KullaniciId ?? string.Empty;
        bool adminMi = _kimlikBaglami.AdminMi;

        KayitErisimSonucu<EvcilHayvanDto> hayvanErisimi = await _raporApiServisi.EvcilHayvanGetirAsync(
            evcilHayvanId,
            kullaniciId,
            adminMi,
            iptalBelirteci);

        if (!hayvanErisimi.BulunduMu)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Secilen evcil hayvan bulunamadi.");
        }

        if (!hayvanErisimi.YetkiliMi)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.IdorIhlali,
                "Yalnizca kendi evcil hayvaniniz icin randevu olusturabilirsiniz.");
        }

        McpYanitDto<RandevuDto>? iliskiHatasi = await KlinikHizmetHekimIliskisiniDogrulaAsync(
            klinikId,
            hizmetId,
            veterinerHekimId,
            iptalBelirteci);
        if (iliskiHatasi != null)
        {
            return iliskiHatasi;
        }

        ServisSonucu<Randevu> sonuc = await _randevuServisi.OlusturAsync(
            evcilHayvanId,
            hizmetId,
            veterinerHekimId,
            ayristirilanTarih,
            kullaniciId,
            adminMi);

        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return McpYanitDto<RandevuDto>.Hata(McpHataKodu.IsKuraliIhlali, sonuc.Mesaj);
        }

        KayitErisimSonucu<RandevuDto> olusturulan = await _raporApiServisi.RandevuGetirAsync(
            sonuc.Veri.Id,
            kullaniciId,
            adminMi,
            veterinerMi: false,
            iptalBelirteci);

        if (!olusturulan.BulunduMu || olusturulan.Veri == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Olusturulan randevu kaydina ulasilamadi.");
        }

        return McpYanitDto<RandevuDto>.Basari(olusturulan.Veri, "Randevu basariyla olusturuldu.");
    }

    public async Task<McpYanitDto<RandevuDto>> RandevuGuncelleAsync(
        int randevuId,
        int? klinikId = null,
        int? hizmetId = null,
        int? veterinerHekimId = null,
        string? yeniTarih = null,
        string? notlar = null,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<RandevuDto>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<RandevuDto>(UyeVeyaAdminRoller);
        if (yetkiHatasi != null)
        {
            if (_kimlikBaglami.KimlikDogrulandiMi && _kimlikBaglami.VeterinerMi && !_kimlikBaglami.AdminMi)
            {
                return McpYanitDto<RandevuDto>.Hata(
                    McpHataKodu.YetkisizErisim,
                    "Veteriner rolu genel randevu bilgilerini guncelleyemez. Durum ve muayene notu icin randevu_durum_ve_not_guncelle aracini kullanin.");
            }

            return yetkiHatasi;
        }

        if (randevuId <= 0)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.GecersizGirdi,
                "Randevu kimligi 0'dan buyuk olmalidir.");
        }

        if ((klinikId.HasValue && klinikId.Value <= 0) ||
            (hizmetId.HasValue && hizmetId.Value <= 0) ||
            (veterinerHekimId.HasValue && veterinerHekimId.Value <= 0))
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.GecersizGirdi,
                "Klinik, hizmet ve veteriner hekim kimlikleri 0'dan buyuk olmalidir.");
        }

        DateTime? ayristirilanTarih = null;
        if (!string.IsNullOrWhiteSpace(yeniTarih))
        {
            if (!TarihSaatAyristir(yeniTarih, out DateTime parsed))
            {
                return McpYanitDto<RandevuDto>.Hata(
                    McpHataKodu.GecersizGirdi,
                    "Yeni randevu tarihi gecersiz. Ornek ISO-8601 bicimi: 2026-12-20T14:30:00.");
            }

            if (parsed <= DateTime.Now)
            {
                return McpYanitDto<RandevuDto>.Hata(
                    McpHataKodu.GecersizGirdi,
                    "Gecmis bir tarih veya saate randevu guncellenemez.");
            }

            ayristirilanTarih = parsed;
        }

        _ = notlar;

        string kullaniciId = _kimlikBaglami.KullaniciId ?? string.Empty;
        bool adminMi = _kimlikBaglami.AdminMi;

        KayitErisimSonucu<RandevuDto> erisim = await _raporApiServisi.RandevuGetirAsync(
            randevuId,
            kullaniciId,
            adminMi,
            veterinerMi: false,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Guncellenecek randevu bulunamadi.");
        }

        if (!erisim.YetkiliMi || erisim.Veri == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.IdorIhlali,
                "Yalnizca kendi randevularinizi guncelleyebilirsiniz.");
        }

        RandevuDto mevcut = erisim.Veri;

        if (!adminMi &&
            (mevcut.Durum == RandevuServisi.DurumTamamlandi || !string.IsNullOrWhiteSpace(mevcut.MuayeneNotu)))
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.IsKuraliIhlali,
                "Tamamlanmis veya muayene notu girilmis randevular uye tarafindan guncellenemez.");
        }

        int hedefHizmetId = hizmetId ?? mevcut.HizmetId;
        int hedefHekimId = veterinerHekimId ?? mevcut.VeterinerHekimId;
        DateTime hedefTarih = ayristirilanTarih ?? mevcut.BaslangicZamani;

        if (klinikId.HasValue)
        {
            McpYanitDto<RandevuDto>? iliskiHatasi = await KlinikHizmetHekimIliskisiniDogrulaAsync(
                klinikId.Value,
                hedefHizmetId,
                hedefHekimId,
                iptalBelirteci);
            if (iliskiHatasi != null)
            {
                return iliskiHatasi;
            }
        }
        else
        {
            if (hizmetId.HasValue)
            {
                HizmetDto? hedefHizmet = await _raporApiServisi.HizmetGetirAsync(hedefHizmetId, iptalBelirteci);
                if (hedefHizmet == null)
                {
                    return McpYanitDto<RandevuDto>.Hata(
                        McpHataKodu.KayitBulunamadi,
                        "Secilen hizmet bulunamadi.");
                }
            }

            if (veterinerHekimId.HasValue)
            {
                VeterinerHekimDto? hedefHekim = await _raporApiServisi.VeterinerHekimGetirAsync(
                    hedefHekimId,
                    iptalBelirteci);
                if (hedefHekim == null)
                {
                    return McpYanitDto<RandevuDto>.Hata(
                        McpHataKodu.KayitBulunamadi,
                        "Secilen veteriner hekim bulunamadi.");
                }
            }
        }

        ServisSonucu<Randevu> sonuc = await _randevuServisi.BekleyenRandevuDuzenleAsync(
            randevuId,
            mevcut.EvcilHayvanId,
            hedefHizmetId,
            hedefHekimId,
            hedefTarih,
            kullaniciId,
            adminMi);

        if (!sonuc.Basarili)
        {
            return McpYanitDto<RandevuDto>.Hata(McpHataKodu.IsKuraliIhlali, sonuc.Mesaj);
        }

        KayitErisimSonucu<RandevuDto> guncel = await _raporApiServisi.RandevuGetirAsync(
            randevuId,
            kullaniciId,
            adminMi,
            veterinerMi: false,
            iptalBelirteci);

        if (!guncel.BulunduMu || guncel.Veri == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Guncellenen randevu kaydina ulasilamadi.");
        }

        return McpYanitDto<RandevuDto>.Basari(guncel.Veri, "Randevu basariyla guncellendi.");
    }

    public async Task<McpYanitDto<bool>> RandevuSilAsync(
        int randevuId,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<bool>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<bool>(UyeVeyaAdminRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        if (randevuId <= 0)
        {
            return McpYanitDto<bool>.Hata(
                McpHataKodu.GecersizGirdi,
                "Randevu kimligi 0'dan buyuk olmalidir.");
        }

        string kullaniciId = _kimlikBaglami.KullaniciId ?? string.Empty;
        bool adminMi = _kimlikBaglami.AdminMi;

        KayitErisimSonucu<RandevuDto> erisim = await _raporApiServisi.RandevuGetirAsync(
            randevuId,
            kullaniciId,
            adminMi,
            veterinerMi: false,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return McpYanitDto<bool>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Silinecek randevu bulunamadi.");
        }

        if (!erisim.YetkiliMi)
        {
            return McpYanitDto<bool>.Hata(
                McpHataKodu.IdorIhlali,
                "Yalnizca kendi randevularinizi silebilirsiniz.");
        }

        ServisSonucu sonuc = await _randevuServisi.SilAsync(randevuId, kullaniciId, adminMi);
        if (!sonuc.Basarili)
        {
            return McpYanitDto<bool>.Hata(McpHataKodu.IsKuraliIhlali, sonuc.Mesaj);
        }

        return McpYanitDto<bool>.Basari(true, "Randevu basariyla silindi.");
    }

    public async Task<McpYanitDto<RandevuDto>> RandevuDurumVeNotGuncelleAsync(
        int randevuId,
        string yeniDurum,
        string? muayeneNotu = null,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<RandevuDto>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<RandevuDto>(HekimVeyaAdminRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        if (randevuId <= 0)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.GecersizGirdi,
                "Randevu kimligi 0'dan buyuk olmalidir.");
        }

        if (!RandevuDurumuNormalizeEt(yeniDurum, out string? normalizeDurum) || normalizeDurum == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.GecersizGirdi,
                $"Gecersiz randevu durumu. Gecerli degerler: {string.Join(", ", GecerliRandevuDurumlari)}.");
        }

        if (!string.IsNullOrWhiteSpace(muayeneNotu) &&
            muayeneNotu.Trim().Length > MaksimumMuayeneNotuUzunlugu)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.GecersizGirdi,
                $"Muayene notu en fazla {MaksimumMuayeneNotuUzunlugu} karakter olabilir.");
        }

        string kullaniciId = _kimlikBaglami.KullaniciId ?? string.Empty;
        bool adminMi = _kimlikBaglami.AdminMi;
        bool veterinerMi = !adminMi && _kimlikBaglami.VeterinerMi;

        KayitErisimSonucu<RandevuDto> erisim = await _raporApiServisi.RandevuGetirAsync(
            randevuId,
            kullaniciId,
            adminMi,
            veterinerMi,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Randevu kaydi bulunamadi.");
        }

        if (!erisim.YetkiliMi)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.IdorIhlali,
                "Yalnizca kendinize atanmis randevularin durumunu ve muayene notunu guncelleyebilirsiniz.");
        }

        ServisSonucu<Randevu> sonuc = await _randevuServisi.DurumVeMuayeneNotuGuncelleAsync(
            randevuId,
            normalizeDurum,
            muayeneNotu,
            kullaniciId,
            adminMi);

        if (!sonuc.Basarili)
        {
            return McpYanitDto<RandevuDto>.Hata(McpHataKodu.IsKuraliIhlali, sonuc.Mesaj);
        }

        KayitErisimSonucu<RandevuDto> guncel = await _raporApiServisi.RandevuGetirAsync(
            randevuId,
            kullaniciId,
            adminMi,
            veterinerMi,
            iptalBelirteci);

        if (!guncel.BulunduMu || guncel.Veri == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Guncellenen randevu kaydina ulasilamadi.");
        }

        return McpYanitDto<RandevuDto>.Basari(
            guncel.Veri,
            "Randevu durumu ve muayene notu basariyla guncellendi.");
    }

    private async Task<McpYanitDto<RandevuDto>?> KlinikHizmetHekimIliskisiniDogrulaAsync(
        int klinikId,
        int hizmetId,
        int veterinerHekimId,
        CancellationToken iptalBelirteci)
    {
        KlinikDto? klinik = await _raporApiServisi.KlinikGetirAsync(klinikId, iptalBelirteci);
        if (klinik == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Secilen klinik bulunamadi.");
        }

        HizmetDto? hizmet = await _raporApiServisi.HizmetGetirAsync(hizmetId, iptalBelirteci);
        if (hizmet == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Secilen hizmet bulunamadi.");
        }

        if (hizmet.KlinikId != klinikId)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.IsKuraliIhlali,
                "Secilen hizmet belirtilen klinige ait degildir.");
        }

        VeterinerHekimDto? hekim = await _raporApiServisi.VeterinerHekimGetirAsync(
            veterinerHekimId,
            iptalBelirteci);
        if (hekim == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Secilen veteriner hekim bulunamadi.");
        }

        if (hekim.KlinikId != klinikId)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.IsKuraliIhlali,
                "Secilen veteriner hekim belirtilen klinikte gorev yapmamaktadir.");
        }

        return null;
    }

    private static bool TarihSaatAyristir(string? tarihMetni, out DateTime tarih)
    {
        if (string.IsNullOrWhiteSpace(tarihMetni))
        {
            tarih = default;
            return false;
        }

        return DateTime.TryParse(
            tarihMetni.Trim(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out tarih);
    }

    private static bool RandevuDurumuNormalizeEt(string? durum, out string? normalizeDurum)
    {
        if (string.IsNullOrWhiteSpace(durum))
        {
            normalizeDurum = null;
            return false;
        }

        string aday = durum.Trim();
        foreach (string gecerliDurum in GecerliRandevuDurumlari)
        {
            if (string.Equals(aday, gecerliDurum, StringComparison.OrdinalIgnoreCase))
            {
                normalizeDurum = gecerliDurum;
                return true;
            }
        }

        normalizeDurum = null;
        return false;
    }
}
