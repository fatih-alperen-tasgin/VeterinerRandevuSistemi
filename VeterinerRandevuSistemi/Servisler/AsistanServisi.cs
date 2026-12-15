using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Servisler;

public class AsistanServisi : IAsistanServisi
{
    private const int SecenekSayfaBoyutu = 100;
    private const int MaksimumSoruUzunlugu = 300;
    private const int MaksimumNotUzunlugu = 500;

    private static readonly Regex IsoTarihDeseni = new(@"\b(20\d{2})-(\d{2})-(\d{2})\b", RegexOptions.Compiled);
    private static readonly Regex TrTarihDeseni = new(@"\b(\d{1,2})\.(\d{1,2})\.(20\d{2})\b", RegexOptions.Compiled);
    private static readonly Regex SaatDeseni = new(@"\b([01]?\d|2[0-3])[:.]([0-5]\d)\b", RegexOptions.Compiled);
    private static readonly Regex SaatKelimeDeseni = new(@"\bsaat\s+([01]?\d|2[0-3])\b", RegexOptions.Compiled);

    private readonly IMcpSorguServisi _mcpSorguServisi;
    private readonly IMcpIslemServisi _mcpIslemServisi;

    public AsistanServisi(
        IMcpSorguServisi mcpSorguServisi,
        IMcpIslemServisi mcpIslemServisi)
    {
        _mcpSorguServisi = mcpSorguServisi
            ?? throw new ArgumentNullException(nameof(mcpSorguServisi));
        _mcpIslemServisi = mcpIslemServisi
            ?? throw new ArgumentNullException(nameof(mcpIslemServisi));
    }

    public async Task<AsistanSayfaViewModel> SayfaHazirlaAsync(
        string? varsayilanKomut = null,
        CancellationToken iptalBelirteci = default)
    {
        string komut = string.IsNullOrWhiteSpace(varsayilanKomut)
            ? "ozet"
            : varsayilanKomut.Trim().ToLowerInvariant();

        return await SorgulaAsync(null, komut, iptalBelirteci);
    }

    public async Task<AsistanSayfaViewModel> SorgulaAsync(
        string? soru,
        string? hizliKomut,
        CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await TemelSayfaModeliOlusturAsync(iptalBelirteci);

        string? temizSoru = string.IsNullOrWhiteSpace(soru) ? null : soru.Trim();
        if (temizSoru != null && temizSoru.Length > MaksimumSoruUzunlugu)
        {
            temizSoru = temizSoru.Substring(0, MaksimumSoruUzunlugu);
        }

        model.Soru = temizSoru;

        string niyet = NiyetBelirle(temizSoru, hizliKomut);
        model.SeciliKomut = niyet;

        if (niyet == "ozet")
        {
            model.Yanit = await OzetYanitiOlusturAsync(iptalBelirteci);
            return model;
        }

        if (niyet == "hayvanlar")
        {
            model.Yanit = await HayvanlarYanitiOlusturAsync(temizSoru, model.EvcilHayvanSecenekleri, iptalBelirteci);
            return model;
        }

        if (niyet == "asilar")
        {
            model.Yanit = await AsilarYanitiOlusturAsync(temizSoru, model.EvcilHayvanSecenekleri, iptalBelirteci);
            return model;
        }

        if (niyet == "randevular")
        {
            model.Yanit = await RandevularYanitiOlusturAsync(temizSoru, iptalBelirteci);
            return model;
        }

        if (niyet == "klinikler")
        {
            model.Yanit = await KliniklerYanitiOlusturAsync(iptalBelirteci);
            return model;
        }

        if (niyet == "hizmetler")
        {
            model.Yanit = await HizmetlerYanitiOlusturAsync(iptalBelirteci);
            return model;
        }

        if (niyet == "hekimler")
        {
            model.Yanit = await HekimlerYanitiOlusturAsync(temizSoru, model.KlinikSecenekleri, iptalBelirteci);
            return model;
        }

        if (niyet == "calisma_saatleri")
        {
            model.Yanit = await CalismaSaatleriYanitiOlusturAsync(temizSoru, model.KlinikSecenekleri, iptalBelirteci);
            return model;
        }

        if (niyet == "randevu_hazirla")
        {
            AsistanRandevuOnayViewModel taslak = DogalDildenRandevuTaslagiCikar(temizSoru, model);
            model.RandevuOnayFormu = taslak;
            model.Yanit = await RandevuTaslakYanitiOlusturAsync(taslak, model, iptalBelirteci);
            return model;
        }

        model.Yanit = YardimYanitiOlustur(temizSoru);
        return model;
    }

    public async Task<AsistanSayfaViewModel> RandevuOnizleAsync(
        AsistanRandevuOnayViewModel form,
        CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await TemelSayfaModeliOlusturAsync(iptalBelirteci);
        model.SeciliKomut = "randevu_hazirla";
        model.RandevuOnayFormu = form ?? new AsistanRandevuOnayViewModel();
        model.RandevuOnayFormu.OnayHazirMi = false;

        string? dogrulamaHatasi = await RandevuSecimleriniDogrulaVeZenginlestirAsync(
            model.RandevuOnayFormu,
            model,
            iptalBelirteci);

        if (!string.IsNullOrWhiteSpace(dogrulamaHatasi))
        {
            model.Yanit = new AsistanYanitViewModel
            {
                Basarili = false,
                NiyetKodu = "randevu_onizleme",
                Baslik = "Randevu Özeti Hazırlanamadı",
                OzetMesaj = dogrulamaHatasi,
                HataKodu = McpHataKodu.GecersizGirdi
            };
            return model;
        }

        model.RandevuOnayFormu.OnayHazirMi = true;
        model.Yanit = new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "randevu_onizleme",
            Baslik = "Randevu Onay Özeti Hazır",
            OzetMesaj = "Aşağıdaki randevu özetini kontrol edip onayladığınızda randevunuz mevcut klinik ve çakışma kurallarıyla oluşturulacaktır.",
            OnayBekleyenRandevu = model.RandevuOnayFormu
        };

        return model;
    }

    public async Task<AsistanSayfaViewModel> RandevuOnaylaVeOlusturAsync(
        AsistanRandevuOnayViewModel form,
        CancellationToken iptalBelirteci = default)
    {
        AsistanSayfaViewModel model = await TemelSayfaModeliOlusturAsync(iptalBelirteci);
        model.SeciliKomut = "randevu_hazirla";
        model.RandevuOnayFormu = form ?? new AsistanRandevuOnayViewModel();
        model.RandevuOnayFormu.OnayHazirMi = false;

        string? dogrulamaHatasi = await RandevuSecimleriniDogrulaVeZenginlestirAsync(
            model.RandevuOnayFormu,
            model,
            iptalBelirteci);

        if (!string.IsNullOrWhiteSpace(dogrulamaHatasi))
        {
            model.Yanit = new AsistanYanitViewModel
            {
                Basarili = false,
                NiyetKodu = "randevu_onizleme",
                Baslik = "Randevu Oluşturulamadı",
                OzetMesaj = dogrulamaHatasi,
                HataKodu = McpHataKodu.GecersizGirdi
            };
            return model;
        }

        DateOnly seciliTarih = model.RandevuOnayFormu.RandevuTarihi!.Value;
        TimeOnly seciliSaat = model.RandevuOnayFormu.RandevuSaati!.Value;
        DateTime randevuZamani = seciliTarih.ToDateTime(seciliSaat);
        string isoRandevuZamani = randevuZamani.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);

        McpYanitDto<RandevuDto> islemSonucu = await _mcpIslemServisi.RandevuOlusturAsync(
            model.RandevuOnayFormu.EvcilHayvanId,
            model.RandevuOnayFormu.KlinikId,
            model.RandevuOnayFormu.HizmetId,
            model.RandevuOnayFormu.VeterinerHekimId,
            isoRandevuZamani,
            string.IsNullOrWhiteSpace(model.RandevuOnayFormu.Notlar) ? null : model.RandevuOnayFormu.Notlar.Trim(),
            iptalBelirteci);

        if (!islemSonucu.Basarili || islemSonucu.Veri == null)
        {
            model.RandevuOnayFormu.OnayHazirMi = true;
            model.Yanit = new AsistanYanitViewModel
            {
                Basarili = false,
                NiyetKodu = "randevu_onizleme",
                Baslik = "Randevu Oluşturulamadı",
                OzetMesaj = islemSonucu.Mesaj,
                HataKodu = islemSonucu.HataKodu,
                OnayBekleyenRandevu = model.RandevuOnayFormu,
                BilgiMaddeleri = new List<string>
                {
                    "Tarih veya saati değiştirip yeniden önizleme alarak farklı bir zaman dilimi deneyebilirsiniz."
                }
            };
            return model;
        }

        model.RandevuOnayFormu = VarsayilanRandevuFormuOlustur(model);
        model.Yanit = new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "randevu_olusturuldu",
            Baslik = "Randevunuz Oluşturuldu",
            OzetMesaj = islemSonucu.Mesaj,
            OlusturulanRandevu = islemSonucu.Veri
        };

        return model;
    }

    private async Task<AsistanSayfaViewModel> TemelSayfaModeliOlusturAsync(CancellationToken iptalBelirteci)
    {
        McpYanitDto<McpKullaniciOzetDto> oturum = _mcpSorguServisi.OturumBilgisiGetir();

        McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>> hayvanYaniti =
            await _mcpSorguServisi.EvcilHayvanlariListeleAsync(1, SecenekSayfaBoyutu, iptalBelirteci);
        McpYanitDto<SayfaliSonucDto<KlinikDto>> klinikYaniti =
            await _mcpSorguServisi.KlinikleriListeleAsync(1, SecenekSayfaBoyutu, null, iptalBelirteci);
        McpYanitDto<SayfaliSonucDto<HizmetDto>> hizmetYaniti =
            await _mcpSorguServisi.HizmetleriListeleAsync(1, SecenekSayfaBoyutu, null, iptalBelirteci);
        McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>> hekimYaniti =
            await _mcpSorguServisi.HekimleriListeleAsync(null, 1, SecenekSayfaBoyutu, iptalBelirteci);

        AsistanSayfaViewModel model = new AsistanSayfaViewModel
        {
            OturumEposta = oturum.Basarili && oturum.Veri != null ? oturum.Veri.Eposta : string.Empty,
            EvcilHayvanSecenekleri = hayvanYaniti.Basarili && hayvanYaniti.Veri != null
                ? hayvanYaniti.Veri.Ogeler
                : new List<EvcilHayvanDto>(),
            KlinikSecenekleri = klinikYaniti.Basarili && klinikYaniti.Veri != null
                ? klinikYaniti.Veri.Ogeler
                : new List<KlinikDto>(),
            HizmetSecenekleri = hizmetYaniti.Basarili && hizmetYaniti.Veri != null
                ? hizmetYaniti.Veri.Ogeler
                : new List<HizmetDto>(),
            HekimSecenekleri = hekimYaniti.Basarili && hekimYaniti.Veri != null
                ? hekimYaniti.Veri.Ogeler
                : new List<VeterinerHekimDto>()
        };

        model.RandevuOnayFormu = VarsayilanRandevuFormuOlustur(model);
        return model;
    }

    private static AsistanRandevuOnayViewModel VarsayilanRandevuFormuOlustur(AsistanSayfaViewModel model)
    {
        AsistanRandevuOnayViewModel form = new AsistanRandevuOnayViewModel
        {
            RandevuTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            RandevuSaati = new TimeOnly(10, 0)
        };

        if (model.EvcilHayvanSecenekleri.Count == 1)
        {
            form.EvcilHayvanId = model.EvcilHayvanSecenekleri[0].Id;
        }

        if (model.KlinikSecenekleri.Count == 1)
        {
            form.KlinikId = model.KlinikSecenekleri[0].Id;
        }

        return form;
    }

    private async Task<AsistanYanitViewModel> OzetYanitiOlusturAsync(CancellationToken iptalBelirteci)
    {
        McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>> hayvanYaniti =
            await _mcpSorguServisi.EvcilHayvanlariListeleAsync(1, SecenekSayfaBoyutu, iptalBelirteci);
        McpYanitDto<SayfaliSonucDto<AsiKaydiDto>> asiYaniti =
            await _mcpSorguServisi.AsiKayitlariniListeleAsync(null, 1, SecenekSayfaBoyutu, iptalBelirteci);
        McpYanitDto<SayfaliSonucDto<RandevuDto>> randevuYaniti =
            await _mcpSorguServisi.RandevulariListeleAsync(null, null, null, 1, SecenekSayfaBoyutu, iptalBelirteci);

        if (!hayvanYaniti.Basarili)
        {
            return HataYanitiOlustur("ozet", "Hesap Özeti Alınamadı", hayvanYaniti.Mesaj, hayvanYaniti.HataKodu);
        }

        List<EvcilHayvanDto> hayvanlar = hayvanYaniti.Veri?.Ogeler ?? new List<EvcilHayvanDto>();
        List<AsiKaydiDto> asilar = asiYaniti.Basarili && asiYaniti.Veri != null
            ? asiYaniti.Veri.Ogeler
            : new List<AsiKaydiDto>();
        List<RandevuDto> randevular = randevuYaniti.Basarili && randevuYaniti.Veri != null
            ? randevuYaniti.Veri.Ogeler
            : new List<RandevuDto>();

        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        DateOnly otuzGunSonra = bugun.AddDays(30);

        int yaklasanAsiSayisi = asilar.Count(a =>
            a.SonrakiDozTarihi.HasValue &&
            a.SonrakiDozTarihi.Value >= bugun &&
            a.SonrakiDozTarihi.Value <= otuzGunSonra);

        int gecikmisAsiSayisi = asilar.Count(a =>
            a.SonrakiDozTarihi.HasValue &&
            a.SonrakiDozTarihi.Value < bugun);

        int aktifRandevuSayisi = randevular.Count(r =>
            string.Equals(r.Durum, RandevuServisi.DurumBekliyor, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(r.Durum, RandevuServisi.DurumOnaylandi, StringComparison.OrdinalIgnoreCase));

        List<string> maddeler = new List<string>
        {
            $"Kayıtlı evcil hayvan sayısı: {hayvanlar.Count}",
            $"Aktif (bekleyen/onaylı) randevu sayısı: {aktifRandevuSayisi}",
            $"Toplam aşı kaydı: {asilar.Count} (30 gün içinde yaklaşan: {yaklasanAsiSayisi}, tarihi geçmiş doz: {gecikmisAsiSayisi})"
        };

        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "ozet",
            Baslik = "Üye Hesap Özeti",
            OzetMesaj = "Kendi evcil hayvan, aşı takvimi ve randevu kayıtlarınızın güncel özeti aşağıdadır.",
            BilgiMaddeleri = maddeler,
            EvcilHayvanlar = hayvanlar.Take(5).ToList(),
            Randevular = randevular
                .OrderByDescending(r => r.BaslangicZamani)
                .Take(5)
                .ToList(),
            AsiKayitlari = asilar
                .Where(a => a.SonrakiDozTarihi.HasValue)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Take(5)
                .ToList()
        };
    }

    private async Task<AsistanYanitViewModel> HayvanlarYanitiOlusturAsync(
        string? soru,
        List<EvcilHayvanDto> mevcutHayvanlar,
        CancellationToken iptalBelirteci)
    {
        EvcilHayvanDto? eslesenHayvan = MetindenEvcilHayvanBul(soru, mevcutHayvanlar);
        if (eslesenHayvan != null)
        {
            McpYanitDto<EvcilHayvanDto> detayYaniti =
                await _mcpSorguServisi.EvcilHayvanGetirAsync(eslesenHayvan.Id, iptalBelirteci);
            if (!detayYaniti.Basarili || detayYaniti.Veri == null)
            {
                return HataYanitiOlustur("hayvanlar", "Evcil Hayvan Bulunamadı", detayYaniti.Mesaj, detayYaniti.HataKodu);
            }

            return new AsistanYanitViewModel
            {
                Basarili = true,
                NiyetKodu = "hayvanlar",
                Baslik = $"{detayYaniti.Veri.Ad} Profil Özeti",
                OzetMesaj = "Sorgunuzda geçen evcil hayvanınızın kayıtlı profil bilgileri getirildi.",
                EvcilHayvanlar = new List<EvcilHayvanDto> { detayYaniti.Veri }
            };
        }

        McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>> yanit =
            await _mcpSorguServisi.EvcilHayvanlariListeleAsync(1, SecenekSayfaBoyutu, iptalBelirteci);

        if (!yanit.Basarili || yanit.Veri == null)
        {
            return HataYanitiOlustur("hayvanlar", "Evcil Hayvanlar Listelenemedi", yanit.Mesaj, yanit.HataKodu);
        }

        string ozetMesaj = yanit.Veri.Ogeler.Count == 0
            ? "Henüz kayıtlı bir evcil hayvanınız bulunmuyor."
            : $"Toplam {yanit.Veri.ToplamKayit} kayıtlı evcil hayvanınız listelendi.";

        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "hayvanlar",
            Baslik = "Evcil Hayvanlarım",
            OzetMesaj = ozetMesaj,
            EvcilHayvanlar = yanit.Veri.Ogeler
        };
    }

    private async Task<AsistanYanitViewModel> AsilarYanitiOlusturAsync(
        string? soru,
        List<EvcilHayvanDto> mevcutHayvanlar,
        CancellationToken iptalBelirteci)
    {
        EvcilHayvanDto? eslesenHayvan = MetindenEvcilHayvanBul(soru, mevcutHayvanlar);
        McpYanitDto<SayfaliSonucDto<AsiKaydiDto>> yanit = await _mcpSorguServisi.AsiKayitlariniListeleAsync(
            eslesenHayvan?.Id,
            1,
            SecenekSayfaBoyutu,
            iptalBelirteci);

        if (!yanit.Basarili || yanit.Veri == null)
        {
            return HataYanitiOlustur("asilar", "Aşı Kayıtları Alınamadı", yanit.Mesaj, yanit.HataKodu);
        }

        List<AsiKaydiDto> kayitlar = yanit.Veri.Ogeler;
        string normalizeSoru = TurkceNormalizeEt(soru);
        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);

        if (normalizeSoru.Contains("yaklasan", StringComparison.Ordinal) ||
            normalizeSoru.Contains("sonraki", StringComparison.Ordinal))
        {
            kayitlar = kayitlar
                .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToList();
        }
        else if (normalizeSoru.Contains("gecik", StringComparison.Ordinal) ||
                 normalizeSoru.Contains("gecmis", StringComparison.Ordinal))
        {
            kayitlar = kayitlar
                .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value < bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToList();
        }

        string baslik = eslesenHayvan != null
            ? $"{eslesenHayvan.Ad} — Aşı Takvimi"
            : "Aşı Takvimim";

        string ozetMesaj = kayitlar.Count == 0
            ? "Aradığınız kritere uygun aşı kaydı bulunamadı."
            : $"Toplam {kayitlar.Count} aşı kaydı listelendi.";

        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "asilar",
            Baslik = baslik,
            OzetMesaj = ozetMesaj,
            AsiKayitlari = kayitlar
        };
    }

    private async Task<AsistanYanitViewModel> RandevularYanitiOlusturAsync(
        string? soru,
        CancellationToken iptalBelirteci)
    {
        string normalizeSoru = TurkceNormalizeEt(soru);
        string? durumFiltresi = null;

        if (normalizeSoru.Contains("bekle", StringComparison.Ordinal))
        {
            durumFiltresi = RandevuServisi.DurumBekliyor;
        }
        else if (normalizeSoru.Contains("onay", StringComparison.Ordinal))
        {
            durumFiltresi = RandevuServisi.DurumOnaylandi;
        }
        else if (normalizeSoru.Contains("tamamla", StringComparison.Ordinal))
        {
            durumFiltresi = RandevuServisi.DurumTamamlandi;
        }
        else if (normalizeSoru.Contains("red", StringComparison.Ordinal))
        {
            durumFiltresi = RandevuServisi.DurumReddedildi;
        }
        else if (normalizeSoru.Contains("iptal", StringComparison.Ordinal))
        {
            durumFiltresi = RandevuServisi.DurumIptalEdildi;
        }

        string? baslangicTarihi = null;
        if (normalizeSoru.Contains("yaklasan", StringComparison.Ordinal) ||
            normalizeSoru.Contains("gelecek", StringComparison.Ordinal) ||
            normalizeSoru.Contains("bugun", StringComparison.Ordinal))
        {
            baslangicTarihi = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        McpYanitDto<SayfaliSonucDto<RandevuDto>> yanit = await _mcpSorguServisi.RandevulariListeleAsync(
            durumFiltresi,
            baslangicTarihi,
            null,
            1,
            SecenekSayfaBoyutu,
            iptalBelirteci);

        if (!yanit.Basarili || yanit.Veri == null)
        {
            return HataYanitiOlustur("randevular", "Randevular Listelenemedi", yanit.Mesaj, yanit.HataKodu);
        }

        string baslik = string.IsNullOrWhiteSpace(durumFiltresi)
            ? "Randevularım"
            : $"Randevularım ({durumFiltresi})";

        string ozetMesaj = yanit.Veri.Ogeler.Count == 0
            ? "Seçilen kritere uygun randevu kaydınız bulunamadı."
            : $"Toplam {yanit.Veri.ToplamKayit} randevu kaydınız listelendi.";

        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "randevular",
            Baslik = baslik,
            OzetMesaj = ozetMesaj,
            Randevular = yanit.Veri.Ogeler
        };
    }

    private async Task<AsistanYanitViewModel> KliniklerYanitiOlusturAsync(CancellationToken iptalBelirteci)
    {
        McpYanitDto<SayfaliSonucDto<KlinikDto>> yanit =
            await _mcpSorguServisi.KlinikleriListeleAsync(1, SecenekSayfaBoyutu, null, iptalBelirteci);

        if (!yanit.Basarili || yanit.Veri == null)
        {
            return HataYanitiOlustur("klinikler", "Klinikler Listelenemedi", yanit.Mesaj, yanit.HataKodu);
        }

        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "klinikler",
            Baslik = "Klinikler ve Çalışma Saatleri",
            OzetMesaj = yanit.Veri.Ogeler.Count == 0
                ? "Sistemde kayıtlı klinik bulunamadı."
                : $"Toplam {yanit.Veri.ToplamKayit} klinik listelendi.",
            Klinikler = yanit.Veri.Ogeler
        };
    }

    private async Task<AsistanYanitViewModel> HizmetlerYanitiOlusturAsync(CancellationToken iptalBelirteci)
    {
        McpYanitDto<SayfaliSonucDto<HizmetDto>> yanit =
            await _mcpSorguServisi.HizmetleriListeleAsync(1, SecenekSayfaBoyutu, null, iptalBelirteci);

        if (!yanit.Basarili || yanit.Veri == null)
        {
            return HataYanitiOlustur("hizmetler", "Hizmetler Listelenemedi", yanit.Mesaj, yanit.HataKodu);
        }

        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "hizmetler",
            Baslik = "Veterinerlik Hizmetleri",
            OzetMesaj = yanit.Veri.Ogeler.Count == 0
                ? "Sistemde kayıtlı hizmet bulunamadı."
                : $"Toplam {yanit.Veri.ToplamKayit} hizmet süre ve ücret bilgileriyle listelendi.",
            Hizmetler = yanit.Veri.Ogeler
        };
    }

    private async Task<AsistanYanitViewModel> HekimlerYanitiOlusturAsync(
        string? soru,
        List<KlinikDto> mevcutKlinikler,
        CancellationToken iptalBelirteci)
    {
        KlinikDto? eslesenKlinik = MetindenKlinikBul(soru, mevcutKlinikler);
        McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>> yanit =
            await _mcpSorguServisi.HekimleriListeleAsync(eslesenKlinik?.Id, 1, SecenekSayfaBoyutu, iptalBelirteci);

        if (!yanit.Basarili || yanit.Veri == null)
        {
            return HataYanitiOlustur("hekimler", "Veteriner Hekimler Listelenemedi", yanit.Mesaj, yanit.HataKodu);
        }

        string baslik = eslesenKlinik != null
            ? $"{eslesenKlinik.Ad} — Veteriner Hekimler"
            : "Veteriner Hekimler";

        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "hekimler",
            Baslik = baslik,
            OzetMesaj = yanit.Veri.Ogeler.Count == 0
                ? "Seçilen kritere uygun veteriner hekim bulunamadı."
                : $"Toplam {yanit.Veri.ToplamKayit} veteriner hekim çalışma saatleriyle listelendi.",
            Hekimler = yanit.Veri.Ogeler
        };
    }

    private async Task<AsistanYanitViewModel> CalismaSaatleriYanitiOlusturAsync(
        string? soru,
        List<KlinikDto> mevcutKlinikler,
        CancellationToken iptalBelirteci)
    {
        KlinikDto? eslesenKlinik = MetindenKlinikBul(soru, mevcutKlinikler);

        McpYanitDto<SayfaliSonucDto<KlinikDto>> klinikYaniti =
            await _mcpSorguServisi.KlinikleriListeleAsync(1, SecenekSayfaBoyutu, null, iptalBelirteci);
        McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>> hekimYaniti =
            await _mcpSorguServisi.HekimleriListeleAsync(eslesenKlinik?.Id, 1, SecenekSayfaBoyutu, iptalBelirteci);
        McpYanitDto<SayfaliSonucDto<HizmetDto>> hizmetYaniti =
            await _mcpSorguServisi.HizmetleriListeleAsync(1, SecenekSayfaBoyutu, null, iptalBelirteci);

        if (!hekimYaniti.Basarili || hekimYaniti.Veri == null)
        {
            return HataYanitiOlustur("calisma_saatleri", "Çalışma Saatleri Alınamadı", hekimYaniti.Mesaj, hekimYaniti.HataKodu);
        }

        List<KlinikDto> klinikler = klinikYaniti.Basarili && klinikYaniti.Veri != null
            ? (eslesenKlinik != null
                ? klinikYaniti.Veri.Ogeler.Where(k => k.Id == eslesenKlinik.Id).ToList()
                : klinikYaniti.Veri.Ogeler)
            : new List<KlinikDto>();

        List<HizmetDto> hizmetler = hizmetYaniti.Basarili && hizmetYaniti.Veri != null
            ? (eslesenKlinik != null
                ? hizmetYaniti.Veri.Ogeler.Where(h => h.KlinikId == eslesenKlinik.Id).ToList()
                : hizmetYaniti.Veri.Ogeler)
            : new List<HizmetDto>();

        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "calisma_saatleri",
            Baslik = "Klinik ve Hekim Uygun Çalışma Aralıkları",
            OzetMesaj = "Hekim çalışma saatlerini ve hizmet sürelerini aşağıdan inceleyip sağdaki randevu hazırlama alanından tarih/saat seçebilirsiniz. Çakışma ve uygunluk kontrolü onay sırasında sunucu iş kurallarıyla otomatik yapılır.",
            BilgiMaddeleri = new List<string>
            {
                "Randevu saati, seçilen kliniğin ve veteriner hekimin çalışma saatleri aralığında olmalıdır.",
                "Mevcut randevularla çakışma kontrolü onay aşamasında mevcut randevu servisi tarafından doğrulanır."
            },
            Klinikler = klinikler,
            Hekimler = hekimYaniti.Veri.Ogeler,
            Hizmetler = hizmetler
        };
    }

    private async Task<AsistanYanitViewModel> RandevuTaslakYanitiOlusturAsync(
        AsistanRandevuOnayViewModel taslak,
        AsistanSayfaViewModel model,
        CancellationToken iptalBelirteci)
    {
        if (model.EvcilHayvanSecenekleri.Count == 0)
        {
            return new AsistanYanitViewModel
            {
                Basarili = false,
                NiyetKodu = "randevu_hazirla",
                Baslik = "Önce Evcil Hayvan Kaydı Gereklidir",
                OzetMesaj = "Randevu oluşturabilmek için hesabınızda en az bir evcil hayvan kayıtlı olmalıdır.",
                HataKodu = McpHataKodu.IsKuraliIhlali
            };
        }

        string? eksikVeyaHata = await RandevuSecimleriniDogrulaVeZenginlestirAsync(taslak, model, iptalBelirteci);
        if (string.IsNullOrWhiteSpace(eksikVeyaHata))
        {
            taslak.OnayHazirMi = true;
            return new AsistanYanitViewModel
            {
                Basarili = true,
                NiyetKodu = "randevu_onizleme",
                Baslik = "Randevu Taslağı Onayınıza Hazır",
                OzetMesaj = "İsteğinizdeki bilgiler eşleştirildi. Özet kartını inceleyip onayladığınızda randevunuz oluşturulacaktır.",
                OnayBekleyenRandevu = taslak
            };
        }

        taslak.OnayHazirMi = false;
        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "randevu_hazirla",
            Baslik = "Randevu Hazırlama",
            OzetMesaj = "Randevu oluşturmadan önce aşağıdaki formda eksik alanları tamamlayıp \"Randevu Özetini Hazırla\" butonuna tıklayın.",
            BilgiMaddeleri = new List<string> { eksikVeyaHata }
        };
    }

    private async Task<string?> RandevuSecimleriniDogrulaVeZenginlestirAsync(
        AsistanRandevuOnayViewModel form,
        AsistanSayfaViewModel model,
        CancellationToken iptalBelirteci)
    {
        if (form.EvcilHayvanId <= 0)
        {
            return "Lütfen randevu için bir evcil hayvan seçiniz.";
        }

        if (form.KlinikId <= 0)
        {
            return "Lütfen bir klinik seçiniz.";
        }

        if (form.HizmetId <= 0)
        {
            return "Lütfen bir hizmet seçiniz.";
        }

        if (form.VeterinerHekimId <= 0)
        {
            return "Lütfen bir veteriner hekim seçiniz.";
        }

        if (!form.RandevuTarihi.HasValue)
        {
            return "Lütfen geçerli bir randevu tarihi seçiniz.";
        }

        if (!form.RandevuSaati.HasValue)
        {
            return "Lütfen geçerli bir randevu saati seçiniz.";
        }

        DateTime secilenZaman = form.RandevuTarihi.Value.ToDateTime(form.RandevuSaati.Value);
        if (secilenZaman <= DateTime.Now)
        {
            return "Geçmiş bir tarih veya saat için randevu oluşturulamaz.";
        }

        if (!string.IsNullOrWhiteSpace(form.Notlar))
        {
            string temizNot = form.Notlar.Trim();
            if (temizNot.Length > MaksimumNotUzunlugu)
            {
                return $"Not alanı en fazla {MaksimumNotUzunlugu} karakter olabilir.";
            }

            form.Notlar = temizNot;
        }
        else
        {
            form.Notlar = null;
        }

        McpYanitDto<EvcilHayvanDto> hayvanYaniti =
            await _mcpSorguServisi.EvcilHayvanGetirAsync(form.EvcilHayvanId, iptalBelirteci);
        if (!hayvanYaniti.Basarili || hayvanYaniti.Veri == null)
        {
            return hayvanYaniti.Mesaj;
        }

        KlinikDto? klinik = model.KlinikSecenekleri.FirstOrDefault(k => k.Id == form.KlinikId);
        if (klinik == null)
        {
            return "Seçilen klinik bulunamadı.";
        }

        HizmetDto? hizmet = model.HizmetSecenekleri.FirstOrDefault(h => h.Id == form.HizmetId);
        if (hizmet == null)
        {
            return "Seçilen hizmet bulunamadı.";
        }

        if (hizmet.KlinikId != klinik.Id)
        {
            return $"Seçilen '{hizmet.Ad}' hizmeti '{klinik.Ad}' kliniğine ait değildir.";
        }

        VeterinerHekimDto? hekim = model.HekimSecenekleri.FirstOrDefault(v => v.Id == form.VeterinerHekimId);
        if (hekim == null)
        {
            return "Seçilen veteriner hekim bulunamadı.";
        }

        if (hekim.KlinikId != klinik.Id)
        {
            return $"Seçilen '{hekim.AdSoyad}' hekimi '{klinik.Ad}' kliniğinde görev yapmamaktadır.";
        }

        form.EvcilHayvanAdi = hayvanYaniti.Veri.Ad;
        form.KlinikAdi = klinik.Ad;
        form.HizmetAdi = hizmet.Ad;
        form.HizmetSureDakika = hizmet.SureDakika;
        form.HizmetUcret = hizmet.Ucret;
        form.VeterinerHekimAdi = hekim.AdSoyad;

        return null;
    }

    private static AsistanRandevuOnayViewModel DogalDildenRandevuTaslagiCikar(
        string? soru,
        AsistanSayfaViewModel model)
    {
        AsistanRandevuOnayViewModel taslak = VarsayilanRandevuFormuOlustur(model);
        if (string.IsNullOrWhiteSpace(soru))
        {
            return taslak;
        }

        EvcilHayvanDto? hayvan = MetindenEvcilHayvanBul(soru, model.EvcilHayvanSecenekleri);
        if (hayvan != null)
        {
            taslak.EvcilHayvanId = hayvan.Id;
        }

        KlinikDto? klinik = MetindenKlinikBul(soru, model.KlinikSecenekleri);
        HizmetDto? hizmet = MetindenHizmetBul(soru, model.HizmetSecenekleri, klinik?.Id);
        if (hizmet != null)
        {
            taslak.HizmetId = hizmet.Id;
            if (klinik == null)
            {
                klinik = model.KlinikSecenekleri.FirstOrDefault(k => k.Id == hizmet.KlinikId);
            }
        }

        VeterinerHekimDto? hekim = MetindenHekimBul(soru, model.HekimSecenekleri, klinik?.Id);
        if (hekim != null)
        {
            taslak.VeterinerHekimId = hekim.Id;
            if (klinik == null)
            {
                klinik = model.KlinikSecenekleri.FirstOrDefault(k => k.Id == hekim.KlinikId);
            }
        }

        if (klinik != null)
        {
            taslak.KlinikId = klinik.Id;
        }

        DateOnly? tarih = MetindenTarihCikar(soru);
        if (tarih.HasValue)
        {
            taslak.RandevuTarihi = tarih.Value;
        }

        TimeOnly? saat = MetindenSaatCikar(soru);
        if (saat.HasValue)
        {
            taslak.RandevuSaati = saat.Value;
        }

        return taslak;
    }

    private static string NiyetBelirle(string? soru, string? hizliKomut)
    {
        if (!string.IsNullOrWhiteSpace(hizliKomut))
        {
            string temizKomut = hizliKomut.Trim().ToLowerInvariant();
            if (temizKomut is "ozet" or "hayvanlar" or "asilar" or "randevular" or "klinikler" or "hizmetler" or "hekimler" or "calisma_saatleri" or "randevu_hazirla")
            {
                return temizKomut;
            }
        }

        string metin = TurkceNormalizeEt(soru);
        if (string.IsNullOrWhiteSpace(metin))
        {
            return "ozet";
        }

        if (IceriyorMu(metin, "randevu al", "randevu olustur", "randevu ayarla", "randevu planla", "yeni randevu", "randevu talebi"))
        {
            return "randevu_hazirla";
        }

        if (IceriyorMu(metin, "uygun saat", "bos saat", "calisma saat", "saat kac", "acilis", "kapanis", "musait"))
        {
            return "calisma_saatleri";
        }

        if (IceriyorMu(metin, "asi", "doz", "takvim", "kuduz", "karma"))
        {
            return "asilar";
        }

        if (IceriyorMu(metin, "randevu", "muayene"))
        {
            return "randevular";
        }

        if (IceriyorMu(metin, "evcil", "hayvan", "kedi", "kopek", "kus", "dost", "pet"))
        {
            return "hayvanlar";
        }

        if (IceriyorMu(metin, "hekim", "veteriner", "doktor", "uzman"))
        {
            return "hekimler";
        }

        if (IceriyorMu(metin, "hizmet", "ucret", "fiyat", "tarife"))
        {
            return "hizmetler";
        }

        if (IceriyorMu(metin, "klinik", "sube", "adres", "telefon"))
        {
            return "klinikler";
        }

        if (IceriyorMu(metin, "ozet", "durum", "hesabim", "bilgilerim", "merhaba", "selam"))
        {
            return "ozet";
        }

        return "yardim";
    }

    private static AsistanYanitViewModel YardimYanitiOlustur(string? soru)
    {
        return new AsistanYanitViewModel
        {
            Basarili = true,
            NiyetKodu = "yardim",
            Baslik = "Size Nasıl Yardımcı Olabilirim?",
            OzetMesaj = string.IsNullOrWhiteSpace(soru)
                ? "Aşağıdaki örnek komutlardan birini yazabilir veya hızlı komut butonlarını kullanabilirsiniz."
                : $"\"{soru}\" ifadesi belirli bir işlemle eşleştirilemedi. Aşağıdaki örneklerden birini deneyebilirsiniz.",
            BilgiMaddeleri = new List<string>
            {
                "\"Evcil hayvanlarımı listele\"",
                "\"Yaklaşan aşılarımı göster\" veya \"Pamuk aşı takvimi\"",
                "\"Bekleyen randevularımı getir\"",
                "\"Klinik ve hekim çalışma saatleri neler?\"",
                "\"Yarın saat 14:00 için yeni randevu al\""
            }
        };
    }

    private static AsistanYanitViewModel HataYanitiOlustur(
        string niyetKodu,
        string baslik,
        string mesaj,
        string? hataKodu)
    {
        return new AsistanYanitViewModel
        {
            Basarili = false,
            NiyetKodu = niyetKodu,
            Baslik = baslik,
            OzetMesaj = string.IsNullOrWhiteSpace(mesaj) ? "İşlem sırasında bir hata oluştu." : mesaj,
            HataKodu = hataKodu
        };
    }

    private static EvcilHayvanDto? MetindenEvcilHayvanBul(string? soru, List<EvcilHayvanDto> hayvanlar)
    {
        string metin = TurkceNormalizeEt(soru);
        if (string.IsNullOrWhiteSpace(metin) || hayvanlar.Count == 0)
        {
            return null;
        }

        return hayvanlar.FirstOrDefault(h =>
        {
            string ad = TurkceNormalizeEt(h.Ad);
            return ad.Length >= 2 && metin.Contains(ad, StringComparison.Ordinal);
        });
    }

    private static KlinikDto? MetindenKlinikBul(string? soru, List<KlinikDto> klinikler)
    {
        string metin = TurkceNormalizeEt(soru);
        if (string.IsNullOrWhiteSpace(metin) || klinikler.Count == 0)
        {
            return null;
        }

        return klinikler.FirstOrDefault(k =>
        {
            string ad = TurkceNormalizeEt(k.Ad);
            return ad.Length >= 3 && metin.Contains(ad, StringComparison.Ordinal);
        });
    }

    private static HizmetDto? MetindenHizmetBul(string? soru, List<HizmetDto> hizmetler, int? klinikId)
    {
        string metin = TurkceNormalizeEt(soru);
        if (string.IsNullOrWhiteSpace(metin) || hizmetler.Count == 0)
        {
            return null;
        }

        IEnumerable<HizmetDto> adaylar = klinikId.HasValue
            ? hizmetler.Where(h => h.KlinikId == klinikId.Value)
            : hizmetler;

        return adaylar.FirstOrDefault(h =>
        {
            string ad = TurkceNormalizeEt(h.Ad);
            return ad.Length >= 3 && metin.Contains(ad, StringComparison.Ordinal);
        });
    }

    private static VeterinerHekimDto? MetindenHekimBul(string? soru, List<VeterinerHekimDto> hekimler, int? klinikId)
    {
        string metin = TurkceNormalizeEt(soru);
        if (string.IsNullOrWhiteSpace(metin) || hekimler.Count == 0)
        {
            return null;
        }

        IEnumerable<VeterinerHekimDto> adaylar = klinikId.HasValue
            ? hekimler.Where(v => v.KlinikId == klinikId.Value)
            : hekimler;

        return adaylar.FirstOrDefault(v =>
        {
            string adSoyad = TurkceNormalizeEt(v.AdSoyad);
            if (adSoyad.Length >= 3 && metin.Contains(adSoyad, StringComparison.Ordinal))
            {
                return true;
            }

            string[] parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parcalar.Any(p => p.Length >= 3 && p != "dr" && p != "dr." && metin.Contains(p, StringComparison.Ordinal));
        });
    }

    private static DateOnly? MetindenTarihCikar(string soru)
    {
        string metin = TurkceNormalizeEt(soru);
        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);

        if (metin.Contains("yarin", StringComparison.Ordinal))
        {
            return bugun.AddDays(1);
        }

        if (metin.Contains("bugun", StringComparison.Ordinal))
        {
            return bugun;
        }

        Match isoEslesme = IsoTarihDeseni.Match(soru);
        if (isoEslesme.Success &&
            DateOnly.TryParseExact(isoEslesme.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly isoTarih))
        {
            return isoTarih;
        }

        Match trEslesme = TrTarihDeseni.Match(soru);
        if (trEslesme.Success &&
            int.TryParse(trEslesme.Groups[1].Value, out int gun) &&
            int.TryParse(trEslesme.Groups[2].Value, out int ay) &&
            int.TryParse(trEslesme.Groups[3].Value, out int yil))
        {
            try
            {
                return new DateOnly(yil, ay, gun);
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        return null;
    }

    private static TimeOnly? MetindenSaatCikar(string soru)
    {
        // "15.12.2026" gibi tarih icindeki gun.ay kisminin saat olarak algilanmasini engelle.
        string tarihsizMetin = TrTarihDeseni.Replace(IsoTarihDeseni.Replace(soru, " "), " ");

        Match saatEslesme = SaatDeseni.Match(tarihsizMetin);
        if (saatEslesme.Success &&
            int.TryParse(saatEslesme.Groups[1].Value, out int saat) &&
            int.TryParse(saatEslesme.Groups[2].Value, out int dakika))
        {
            return new TimeOnly(saat, dakika);
        }

        string normalize = TurkceNormalizeEt(tarihsizMetin);
        Match kelimeEslesme = SaatKelimeDeseni.Match(normalize);
        if (kelimeEslesme.Success &&
            int.TryParse(kelimeEslesme.Groups[1].Value, out int tamSaat))
        {
            return new TimeOnly(tamSaat, 0);
        }

        return null;
    }

    private static bool IceriyorMu(string metin, params string[] anahtarKelimeler)
    {
        foreach (string kelime in anahtarKelimeler)
        {
            if (metin.Contains(kelime, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string TurkceNormalizeEt(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return string.Empty;
        }

        StringBuilder olusturucu = new StringBuilder(metin.Length);
        foreach (char karakter in metin.Trim())
        {
            char donusen = karakter switch
            {
                'Ç' or 'ç' => 'c',
                'Ğ' or 'ğ' => 'g',
                'İ' or 'I' or 'ı' => 'i',
                'Ö' or 'ö' => 'o',
                'Ş' or 'ş' => 's',
                'Ü' or 'ü' => 'u',
                _ => char.ToLowerInvariant(karakter)
            };
            olusturucu.Append(donusen);
        }

        return olusturucu.ToString();
    }
}
