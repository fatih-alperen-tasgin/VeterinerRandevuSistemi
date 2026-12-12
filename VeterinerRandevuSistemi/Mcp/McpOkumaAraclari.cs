using System.ComponentModel;
using ModelContextProtocol.Server;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Mcp;

[McpServerToolType]
public class McpOkumaAraclari
{
    private readonly IMcpSorguServisi _mcpSorguServisi;

    public McpOkumaAraclari(IMcpSorguServisi mcpSorguServisi)
    {
        _mcpSorguServisi = mcpSorguServisi ?? throw new ArgumentNullException(nameof(mcpSorguServisi));
    }

    [McpServerTool(Name = "oturum_bilgisi_getir")]
    [Description("Aktif oturum acmis kullanicinin kimlik, e-posta ve rol bilgilerini getirir.")]
    public McpYanitDto<McpKullaniciOzetDto> OturumBilgisiGetir()
    {
        return _mcpSorguServisi.OturumBilgisiGetir();
    }

    [McpServerTool(Name = "klinikleri_listele")]
    [Description("Sistemdeki veteriner kliniklerini sayfalanmis olarak listeler.")]
    public Task<McpYanitDto<SayfaliSonucDto<KlinikDto>>> KlinikleriListeleAsync(
        [Description("Sayfa numarasi (en az 1).")] int sayfa = 1,
        [Description("Sayfa basina kayit sayisi (1 ile 100 arasi).")] int sayfaBoyutu = 20,
        [Description("Klinik adi veya adresine gore istege bagli arama metni.")] string? arama = null,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.KlinikleriListeleAsync(sayfa, sayfaBoyutu, arama, iptalBelirteci);
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniklerde sunulan veteriner hizmetlerini sayfalanmis olarak listeler.")]
    public Task<McpYanitDto<SayfaliSonucDto<HizmetDto>>> HizmetleriListeleAsync(
        [Description("Sayfa numarasi (en az 1).")] int sayfa = 1,
        [Description("Sayfa basina kayit sayisi (1 ile 100 arasi).")] int sayfaBoyutu = 20,
        [Description("Hizmet adi veya aciklamasina gore istege bagli arama metni.")] string? arama = null,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.HizmetleriListeleAsync(sayfa, sayfaBoyutu, arama, iptalBelirteci);
    }

    [McpServerTool(Name = "hekimleri_listele")]
    [Description("Veteriner hekimleri istege bagli klinik filtresiyle sayfalanmis olarak listeler.")]
    public Task<McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>>> HekimleriListeleAsync(
        [Description("Istege bagli klinik kimligi filtresi (0'dan buyuk).")] int? klinikId = null,
        [Description("Sayfa numarasi (en az 1).")] int sayfa = 1,
        [Description("Sayfa basina kayit sayisi (1 ile 100 arasi).")] int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.HekimleriListeleAsync(klinikId, sayfa, sayfaBoyutu, iptalBelirteci);
    }

    [McpServerTool(Name = "evcil_hayvanlari_listele")]
    [Description("Kullanicinin yetkisi kapsamindaki evcil hayvanlari sayfalanmis olarak listeler.")]
    public Task<McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>>> EvcilHayvanlariListeleAsync(
        [Description("Sayfa numarasi (en az 1).")] int sayfa = 1,
        [Description("Sayfa basina kayit sayisi (1 ile 100 arasi).")] int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.EvcilHayvanlariListeleAsync(sayfa, sayfaBoyutu, iptalBelirteci);
    }

    [McpServerTool(Name = "evcil_hayvan_getir")]
    [Description("Belirtilen evcil hayvanin ayrintili bilgilerini yetki ve sahiplik kontrolu ile getirir.")]
    public Task<McpYanitDto<EvcilHayvanDto>> EvcilHayvanGetirAsync(
        [Description("Evcil hayvan kayit kimligi (0'dan buyuk).")] int evcilHayvanId,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.EvcilHayvanGetirAsync(evcilHayvanId, iptalBelirteci);
    }

    [McpServerTool(Name = "asi_kayitlarini_listele")]
    [Description("Yetki kapsamindaki asi kayitlarini istege bagli evcil hayvan filtresiyle sayfalanmis olarak listeler.")]
    public Task<McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>> AsiKayitlariniListeleAsync(
        [Description("Istege bagli evcil hayvan kimligi filtresi (0'dan buyuk).")] int? evcilHayvanId = null,
        [Description("Sayfa numarasi (en az 1).")] int sayfa = 1,
        [Description("Sayfa basina kayit sayisi (1 ile 100 arasi).")] int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.AsiKayitlariniListeleAsync(evcilHayvanId, sayfa, sayfaBoyutu, iptalBelirteci);
    }

    [McpServerTool(Name = "randevulari_listele")]
    [Description("Yetki kapsamindaki randevulari durum ve tarih araligi filtreleriyle sayfalanmis olarak listeler.")]
    public Task<McpYanitDto<SayfaliSonucDto<RandevuDto>>> RandevulariListeleAsync(
        [Description("Istege bagli randevu durumu (Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi).")] string? durum = null,
        [Description("Istege bagli baslangic tarihi (ornek: yyyy-AA-gg).")] string? baslangicTarihi = null,
        [Description("Istege bagli bitis tarihi (ornek: yyyy-AA-gg).")] string? bitisTarihi = null,
        [Description("Sayfa numarasi (en az 1).")] int sayfa = 1,
        [Description("Sayfa basina kayit sayisi (1 ile 100 arasi).")] int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.RandevulariListeleAsync(
            durum,
            baslangicTarihi,
            bitisTarihi,
            sayfa,
            sayfaBoyutu,
            iptalBelirteci);
    }

    [McpServerTool(Name = "randevu_getir")]
    [Description("Belirtilen randevunun ayrintili bilgilerini rol ve sahiplik kontrolu ile getirir.")]
    public Task<McpYanitDto<RandevuDto>> RandevuGetirAsync(
        [Description("Randevu kayit kimligi (0'dan buyuk).")] int randevuId,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.RandevuGetirAsync(randevuId, iptalBelirteci);
    }

    [McpServerTool(Name = "rapor_ozeti_getir")]
    [Description("Admin ve Veteriner rolleri icin klinik yogunlugu, hekim performansi, randevu durum dagilimi, hizmet dagilimi ve asi durumlarini iceren rapor ozetini getirir.")]
    public Task<McpYanitDto<RaporOzetiDto>> RaporOzetiGetirAsync(
        [Description("Istege bagli baslangic tarihi (ornek: yyyy-AA-gg).")] string? baslangicTarihi = null,
        [Description("Istege bagli bitis tarihi (ornek: yyyy-AA-gg).")] string? bitisTarihi = null,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpSorguServisi.RaporOzetiGetirAsync(baslangicTarihi, bitisTarihi, iptalBelirteci);
    }
}
