using System.ComponentModel;
using ModelContextProtocol.Server;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Mcp;

[McpServerToolType]
public class McpYazmaAraclari
{
    private readonly IMcpIslemServisi _mcpIslemServisi;

    public McpYazmaAraclari(IMcpIslemServisi mcpIslemServisi)
    {
        _mcpIslemServisi = mcpIslemServisi ?? throw new ArgumentNullException(nameof(mcpIslemServisi));
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Uye veya Admin rolu icin yeni bir randevu olusturur; sahiplik, klinik-hizmet-hekim uyumu, calisma saati ve cakisma kurallarini uygular.")]
    public Task<McpYanitDto<RandevuDto>> RandevuOlusturAsync(
        [Description("Randevu alinacak evcil hayvanin kimligi (0'dan buyuk).")] int evcilHayvanId,
        [Description("Secilen klinigin kimligi (0'dan buyuk).")] int klinikId,
        [Description("Secilen hizmetin kimligi (0'dan buyuk).")] int hizmetId,
        [Description("Secilen veteriner hekimin kimligi (0'dan buyuk).")] int veterinerHekimId,
        [Description("Gelecekteki randevu tarih ve saati (ISO-8601 ornek: 2026-12-20T14:30:00).")] string randevuTarihi,
        [Description("Istege bagli not alani (mevcut Randevu modelinde uye notu sutunu olmadigindan MuayeneNotu alanina yazilmaz).")] string? notlar = null,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpIslemServisi.RandevuOlusturAsync(
            evcilHayvanId,
            klinikId,
            hizmetId,
            veterinerHekimId,
            randevuTarihi,
            notlar,
            iptalBelirteci);
    }

    [McpServerTool(Name = "randevu_guncelle")]
    [Description("Bekliyor durumundaki bir randevunun klinik, hizmet, veteriner hekim veya tarih bilgilerini Uye veya Admin rolu icin gunceller.")]
    public Task<McpYanitDto<RandevuDto>> RandevuGuncelleAsync(
        [Description("Guncellenecek randevunun kimligi (0'dan buyuk).")] int randevuId,
        [Description("Istege bagli yeni klinik kimligi (0'dan buyuk).")] int? klinikId = null,
        [Description("Istege bagli yeni hizmet kimligi (0'dan buyuk).")] int? hizmetId = null,
        [Description("Istege bagli yeni veteriner hekim kimligi (0'dan buyuk).")] int? veterinerHekimId = null,
        [Description("Istege bagli yeni randevu tarih ve saati (ISO-8601 ornek: 2026-12-21T10:00:00).")] string? yeniTarih = null,
        [Description("Istege bagli not alani (mevcut Randevu modelinde uye notu sutunu olmadigindan MuayeneNotu alanina yazilmaz).")] string? notlar = null,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpIslemServisi.RandevuGuncelleAsync(
            randevuId,
            klinikId,
            hizmetId,
            veterinerHekimId,
            yeniTarih,
            notlar,
            iptalBelirteci);
    }

    [McpServerTool(Name = "randevu_sil")]
    [Description("Randevuyu Uye veya Admin rolu icin siler; Uye tamamlanmis veya muayene notu iceren randevulari silemez.")]
    public Task<McpYanitDto<bool>> RandevuSilAsync(
        [Description("Silinecek randevunun kimligi (0'dan buyuk).")] int randevuId,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpIslemServisi.RandevuSilAsync(randevuId, iptalBelirteci);
    }

    [McpServerTool(Name = "randevu_durum_ve_not_guncelle")]
    [Description("Admin veya randevuya atanmis Veteriner rolu icin randevu durumunu ve istege bagli muayene notunu gunceller.")]
    public Task<McpYanitDto<RandevuDto>> RandevuDurumVeNotGuncelleAsync(
        [Description("Guncellenecek randevunun kimligi (0'dan buyuk).")] int randevuId,
        [Description("Yeni randevu durumu (Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi).")] string yeniDurum,
        [Description("Istege bagli muayene notu (en fazla 1000 karakter).")] string? muayeneNotu = null,
        CancellationToken iptalBelirteci = default)
    {
        return _mcpIslemServisi.RandevuDurumVeNotGuncelleAsync(
            randevuId,
            yeniDurum,
            muayeneNotu,
            iptalBelirteci);
    }
}
