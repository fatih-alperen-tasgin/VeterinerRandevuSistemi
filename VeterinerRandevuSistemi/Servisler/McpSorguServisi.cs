using System.Globalization;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.Servisler;

public class McpSorguServisi : IMcpSorguServisi
{
    private const int MaksimumSayfaBoyutu = 100;

    private static readonly string[] TumYetkiliRoller =
    [
        VeriBaslatici.RolUye,
        VeriBaslatici.RolVeteriner,
        VeriBaslatici.RolAdmin
    ];

    private static readonly string[] RaporYetkiliRoller =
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
    private readonly IRaporApiServisi _raporApiServisi;

    public McpSorguServisi(
        IMcpKimlikBaglami kimlikBaglami,
        IRaporApiServisi raporApiServisi)
    {
        _kimlikBaglami = kimlikBaglami ?? throw new ArgumentNullException(nameof(kimlikBaglami));
        _raporApiServisi = raporApiServisi ?? throw new ArgumentNullException(nameof(raporApiServisi));
    }

    public McpYanitDto<McpKullaniciOzetDto> OturumBilgisiGetir()
    {
        McpYanitDto<McpKullaniciOzetDto>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<McpKullaniciOzetDto>(TumYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        return _kimlikBaglami.OzetGetir();
    }

    public async Task<McpYanitDto<SayfaliSonucDto<KlinikDto>>> KlinikleriListeleAsync(
        int sayfa = 1,
        int sayfaBoyutu = 20,
        string? arama = null,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<SayfaliSonucDto<KlinikDto>>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<SayfaliSonucDto<KlinikDto>>(TumYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        McpYanitDto<SayfaliSonucDto<KlinikDto>>? sayfalamaHatasi =
            SayfalamaDogrula<SayfaliSonucDto<KlinikDto>>(sayfa, sayfaBoyutu, out SayfalamaParametreDto? sayfalama);
        if (sayfalamaHatasi != null)
        {
            return sayfalamaHatasi;
        }

        string? temizArama = string.IsNullOrWhiteSpace(arama) ? null : arama.Trim();
        SayfaliSonucDto<KlinikDto> sonuc = await _raporApiServisi.KlinikleriGetirAsync(
            sayfalama,
            temizArama,
            iptalBelirteci);

        return McpYanitDto<SayfaliSonucDto<KlinikDto>>.Basari(sonuc, "Klinikler basariyla listelendi.");
    }

    public async Task<McpYanitDto<SayfaliSonucDto<HizmetDto>>> HizmetleriListeleAsync(
        int sayfa = 1,
        int sayfaBoyutu = 20,
        string? arama = null,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<SayfaliSonucDto<HizmetDto>>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<SayfaliSonucDto<HizmetDto>>(TumYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        McpYanitDto<SayfaliSonucDto<HizmetDto>>? sayfalamaHatasi =
            SayfalamaDogrula<SayfaliSonucDto<HizmetDto>>(sayfa, sayfaBoyutu, out SayfalamaParametreDto? sayfalama);
        if (sayfalamaHatasi != null)
        {
            return sayfalamaHatasi;
        }

        string? temizArama = string.IsNullOrWhiteSpace(arama) ? null : arama.Trim();
        SayfaliSonucDto<HizmetDto> sonuc = await _raporApiServisi.HizmetleriGetirAsync(
            sayfalama,
            temizArama,
            klinikId: null,
            iptalBelirteci);

        return McpYanitDto<SayfaliSonucDto<HizmetDto>>.Basari(sonuc, "Hizmetler basariyla listelendi.");
    }

    public async Task<McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>>> HekimleriListeleAsync(
        int? klinikId = null,
        int sayfa = 1,
        int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<SayfaliSonucDto<VeterinerHekimDto>>(TumYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        if (klinikId.HasValue && klinikId.Value <= 0)
        {
            return McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>>.Hata(
                McpHataKodu.GecersizGirdi,
                "Klinik kimligi 0'dan buyuk olmalidir.");
        }

        McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>>? sayfalamaHatasi =
            SayfalamaDogrula<SayfaliSonucDto<VeterinerHekimDto>>(sayfa, sayfaBoyutu, out SayfalamaParametreDto? sayfalama);
        if (sayfalamaHatasi != null)
        {
            return sayfalamaHatasi;
        }

        SayfaliSonucDto<VeterinerHekimDto> sonuc = await _raporApiServisi.VeterinerHekimleriGetirAsync(
            sayfalama,
            klinikId,
            iptalBelirteci);

        return McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>>.Basari(
            sonuc,
            "Veteriner hekimler basariyla listelendi.");
    }

    public async Task<McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>>> EvcilHayvanlariListeleAsync(
        int sayfa = 1,
        int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<SayfaliSonucDto<EvcilHayvanDto>>(TumYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>>? sayfalamaHatasi =
            SayfalamaDogrula<SayfaliSonucDto<EvcilHayvanDto>>(sayfa, sayfaBoyutu, out SayfalamaParametreDto? sayfalama);
        if (sayfalamaHatasi != null)
        {
            return sayfalamaHatasi;
        }

        bool adminMi = _kimlikBaglami.AdminMi;
        SayfaliSonucDto<EvcilHayvanDto> sonuc = await _raporApiServisi.EvcilHayvanlariGetirAsync(
            sayfalama,
            _kimlikBaglami.KullaniciId,
            adminMi,
            iptalBelirteci);

        return McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>>.Basari(
            sonuc,
            "Evcil hayvanlar basariyla listelendi.");
    }

    public async Task<McpYanitDto<EvcilHayvanDto>> EvcilHayvanGetirAsync(
        int evcilHayvanId,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<EvcilHayvanDto>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<EvcilHayvanDto>(TumYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        if (evcilHayvanId <= 0)
        {
            return McpYanitDto<EvcilHayvanDto>.Hata(
                McpHataKodu.GecersizGirdi,
                "Evcil hayvan kimligi 0'dan buyuk olmalidir.");
        }

        KayitErisimSonucu<EvcilHayvanDto> erisim = await _raporApiServisi.EvcilHayvanGetirAsync(
            evcilHayvanId,
            _kimlikBaglami.KullaniciId,
            _kimlikBaglami.AdminMi,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return McpYanitDto<EvcilHayvanDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Evcil hayvan kaydi bulunamadi.");
        }

        if (!erisim.YetkiliMi || erisim.Veri == null)
        {
            return McpYanitDto<EvcilHayvanDto>.Hata(
                McpHataKodu.IdorIhlali,
                "Bu evcil hayvan kaydina erisim yetkiniz bulunmamaktadir.");
        }

        return McpYanitDto<EvcilHayvanDto>.Basari(erisim.Veri, "Evcil hayvan bilgileri getirildi.");
    }

    public async Task<McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>> AsiKayitlariniListeleAsync(
        int? evcilHayvanId = null,
        int sayfa = 1,
        int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<SayfaliSonucDto<AsiKaydiDto>>(TumYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        if (evcilHayvanId.HasValue && evcilHayvanId.Value <= 0)
        {
            return McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>.Hata(
                McpHataKodu.GecersizGirdi,
                "Evcil hayvan kimligi 0'dan buyuk olmalidir.");
        }

        McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>? sayfalamaHatasi =
            SayfalamaDogrula<SayfaliSonucDto<AsiKaydiDto>>(sayfa, sayfaBoyutu, out SayfalamaParametreDto? sayfalama);
        if (sayfalamaHatasi != null)
        {
            return sayfalamaHatasi;
        }

        bool tumKayitlaraYetkiliMi = _kimlikBaglami.AdminMi || _kimlikBaglami.VeterinerMi;

        if (!tumKayitlaraYetkiliMi && evcilHayvanId.HasValue)
        {
            KayitErisimSonucu<EvcilHayvanDto> hayvanErisimi = await _raporApiServisi.EvcilHayvanGetirAsync(
                evcilHayvanId.Value,
                _kimlikBaglami.KullaniciId,
                adminMi: false,
                iptalBelirteci);

            if (!hayvanErisimi.BulunduMu)
            {
                return McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>.Hata(
                    McpHataKodu.KayitBulunamadi,
                    "Secilen evcil hayvan bulunamadi.");
            }

            if (!hayvanErisimi.YetkiliMi)
            {
                return McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>.Hata(
                    McpHataKodu.IdorIhlali,
                    "Bu evcil hayvanin asi kayitlarina erisim yetkiniz bulunmamaktadir.");
            }
        }

        SayfaliSonucDto<AsiKaydiDto> sonuc = await _raporApiServisi.AsiKayitlariniGetirAsync(
            sayfalama,
            evcilHayvanId,
            _kimlikBaglami.KullaniciId,
            tumKayitlaraYetkiliMi,
            iptalBelirteci);

        return McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>.Basari(
            sonuc,
            "Asi kayitlari basariyla listelendi.");
    }

    public async Task<McpYanitDto<SayfaliSonucDto<RandevuDto>>> RandevulariListeleAsync(
        string? durum = null,
        string? baslangicTarihi = null,
        string? bitisTarihi = null,
        int sayfa = 1,
        int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<SayfaliSonucDto<RandevuDto>>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<SayfaliSonucDto<RandevuDto>>(TumYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        McpYanitDto<SayfaliSonucDto<RandevuDto>>? sayfalamaHatasi =
            SayfalamaDogrula<SayfaliSonucDto<RandevuDto>>(sayfa, sayfaBoyutu, out SayfalamaParametreDto? sayfalama);
        if (sayfalamaHatasi != null)
        {
            return sayfalamaHatasi;
        }

        if (!RandevuDurumuNormalizeEt(durum, out string? normalizeDurum))
        {
            return McpYanitDto<SayfaliSonucDto<RandevuDto>>.Hata(
                McpHataKodu.GecersizGirdi,
                $"Gecersiz randevu durumu. Gecerli degerler: {string.Join(", ", GecerliRandevuDurumlari)}.");
        }

        McpYanitDto<SayfaliSonucDto<RandevuDto>>? tarihHatasi =
            TarihAraligiAyristir<SayfaliSonucDto<RandevuDto>>(
                baslangicTarihi,
                bitisTarihi,
                out DateTime? baslangic,
                out DateTime? bitis);
        if (tarihHatasi != null)
        {
            return tarihHatasi;
        }

        RaporFiltreDto filtre = new RaporFiltreDto
        {
            BaslangicTarihi = baslangic,
            BitisTarihi = bitis
        };

        bool adminMi = _kimlikBaglami.AdminMi;
        bool veterinerMi = !adminMi && _kimlikBaglami.VeterinerMi;

        SayfaliSonucDto<RandevuDto> sonuc = await _raporApiServisi.RandevulariGetirAsync(
            sayfalama,
            filtre,
            normalizeDurum,
            _kimlikBaglami.KullaniciId,
            adminMi,
            veterinerMi,
            iptalBelirteci);

        return McpYanitDto<SayfaliSonucDto<RandevuDto>>.Basari(
            sonuc,
            "Randevular basariyla listelendi.");
    }

    public async Task<McpYanitDto<RandevuDto>> RandevuGetirAsync(
        int randevuId,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<RandevuDto>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<RandevuDto>(TumYetkiliRoller);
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

        bool adminMi = _kimlikBaglami.AdminMi;
        bool veterinerMi = !adminMi && _kimlikBaglami.VeterinerMi;

        KayitErisimSonucu<RandevuDto> erisim = await _raporApiServisi.RandevuGetirAsync(
            randevuId,
            _kimlikBaglami.KullaniciId,
            adminMi,
            veterinerMi,
            iptalBelirteci);

        if (!erisim.BulunduMu)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.KayitBulunamadi,
                "Randevu kaydi bulunamadi.");
        }

        if (!erisim.YetkiliMi || erisim.Veri == null)
        {
            return McpYanitDto<RandevuDto>.Hata(
                McpHataKodu.IdorIhlali,
                "Bu randevu kaydina erisim yetkiniz bulunmamaktadir.");
        }

        return McpYanitDto<RandevuDto>.Basari(erisim.Veri, "Randevu bilgileri getirildi.");
    }

    public async Task<McpYanitDto<RaporOzetiDto>> RaporOzetiGetirAsync(
        string? baslangicTarihi = null,
        string? bitisTarihi = null,
        CancellationToken iptalBelirteci = default)
    {
        McpYanitDto<RaporOzetiDto>? yetkiHatasi =
            _kimlikBaglami.KimlikVeyaRolHatasiGetir<RaporOzetiDto>(RaporYetkiliRoller);
        if (yetkiHatasi != null)
        {
            return yetkiHatasi;
        }

        McpYanitDto<RaporOzetiDto>? tarihHatasi =
            TarihAraligiAyristir<RaporOzetiDto>(
                baslangicTarihi,
                bitisTarihi,
                out DateTime? baslangic,
                out DateTime? bitis);
        if (tarihHatasi != null)
        {
            return tarihHatasi;
        }

        RaporFiltreDto filtre = new RaporFiltreDto
        {
            BaslangicTarihi = baslangic,
            BitisTarihi = bitis
        };

        bool adminMi = _kimlikBaglami.AdminMi;
        bool veterinerMi = !adminMi && _kimlikBaglami.VeterinerMi;
        string? kullaniciId = _kimlikBaglami.KullaniciId;

        List<KlinikRandevuYogunlukDto> klinikYogunluklari =
            await _raporApiServisi.KlinikRandevuYogunluguGetirAsync(filtre, iptalBelirteci);

        List<HekimPerformansDto> hekimPerformanslari =
            await _raporApiServisi.HekimPerformansRaporuGetirAsync(
                filtre,
                kullaniciId,
                adminMi,
                iptalBelirteci);

        List<RandevuDurumDagilimDto> randevuDurumDagilimlari =
            await _raporApiServisi.RandevuDurumDagilimiGetirAsync(
                filtre,
                kullaniciId,
                adminMi,
                veterinerMi,
                iptalBelirteci);

        List<HizmetDagilimDto> hizmetDagilimlari =
            await _raporApiServisi.HizmetDagilimRaporuGetirAsync(filtre, iptalBelirteci);

        List<AsiDurumRaporDto> asiDurumlari =
            await _raporApiServisi.AsiDurumRaporuGetirAsync(
                RaporApiServisi.VarsayilanYaklasanGunSayisi,
                kullaniciId,
                tumKayitlaraYetkiliMi: true,
                durumFiltresi: null,
                iptalBelirteci);

        RaporOzetiDto ozet = new RaporOzetiDto
        {
            BaslangicTarihi = baslangic,
            BitisTarihi = bitis,
            KlinikYogunluklari = klinikYogunluklari,
            HekimPerformanslari = hekimPerformanslari,
            RandevuDurumDagilimlari = randevuDurumDagilimlari,
            HizmetDagilimlari = hizmetDagilimlari,
            AsiDurumlari = asiDurumlari
        };

        return McpYanitDto<RaporOzetiDto>.Basari(ozet, "Rapor ozeti basariyla olusturuldu.");
    }

    private static McpYanitDto<T>? SayfalamaDogrula<T>(
        int sayfa,
        int sayfaBoyutu,
        out SayfalamaParametreDto? sayfalama)
    {
        if (sayfa < 1)
        {
            sayfalama = null;
            return McpYanitDto<T>.Hata(
                McpHataKodu.GecersizGirdi,
                "Sayfa numarasi en az 1 olmalidir.");
        }

        if (sayfaBoyutu < 1 || sayfaBoyutu > MaksimumSayfaBoyutu)
        {
            sayfalama = null;
            return McpYanitDto<T>.Hata(
                McpHataKodu.GecersizGirdi,
                $"Sayfa boyutu 1 ile {MaksimumSayfaBoyutu} arasinda olmalidir.");
        }

        sayfalama = new SayfalamaParametreDto
        {
            SayfaNo = sayfa,
            SayfaBoyutu = sayfaBoyutu
        };

        return null;
    }

    private static McpYanitDto<T>? TarihAraligiAyristir<T>(
        string? baslangicTarihi,
        string? bitisTarihi,
        out DateTime? baslangic,
        out DateTime? bitis)
    {
        baslangic = null;
        bitis = null;

        if (!string.IsNullOrWhiteSpace(baslangicTarihi))
        {
            if (!DateTime.TryParse(
                baslangicTarihi.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime ayristirilanBaslangic))
            {
                return McpYanitDto<T>.Hata(
                    McpHataKodu.GecersizGirdi,
                    "Baslangic tarihi gecersiz. Ornek bicim: yyyy-AA-gg.");
            }

            baslangic = ayristirilanBaslangic;
        }

        if (!string.IsNullOrWhiteSpace(bitisTarihi))
        {
            if (!DateTime.TryParse(
                bitisTarihi.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime ayristirilanBitis))
            {
                return McpYanitDto<T>.Hata(
                    McpHataKodu.GecersizGirdi,
                    "Bitis tarihi gecersiz. Ornek bicim: yyyy-AA-gg.");
            }

            bitis = ayristirilanBitis;
        }

        if (baslangic.HasValue && bitis.HasValue && baslangic.Value.Date > bitis.Value.Date)
        {
            return McpYanitDto<T>.Hata(
                McpHataKodu.GecersizGirdi,
                "Baslangic tarihi bitis tarihinden buyuk olamaz.");
        }

        return null;
    }

    private static bool RandevuDurumuNormalizeEt(string? durum, out string? normalizeDurum)
    {
        if (string.IsNullOrWhiteSpace(durum))
        {
            normalizeDurum = null;
            return true;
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
