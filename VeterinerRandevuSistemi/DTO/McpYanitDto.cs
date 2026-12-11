namespace VeterinerRandevuSistemi.DTO;

public static class McpHataKodu
{
    public const string KimlikEksik = "KIMLIK_EKSIK";
    public const string YetkisizErisim = "YETKISIZ_ERISIM";
    public const string IdorIhlali = "IDOR_IHLALI";
    public const string GecersizGirdi = "GECERSIZ_GIRDI";
    public const string IsKuraliIhlali = "IS_KURALI_IHLALI";
    public const string KayitBulunamadi = "KAYIT_BULUNAMADI";
    public const string BeklenmeyenHata = "BEKLENMEYEN_HATA";
}

public class McpYanitDto<T>
{
    public bool Basarili { get; set; }

    public string? HataKodu { get; set; }

    public string Mesaj { get; set; } = string.Empty;

    public T? Veri { get; set; }

    public static McpYanitDto<T> Basari(T veri, string mesaj = "Islem basarili.")
    {
        return new McpYanitDto<T>
        {
            Basarili = true,
            HataKodu = null,
            Mesaj = string.IsNullOrWhiteSpace(mesaj) ? "Islem basarili." : mesaj.Trim(),
            Veri = veri
        };
    }

    public static McpYanitDto<T> Hata(string hataKodu, string mesaj)
    {
        return new McpYanitDto<T>
        {
            Basarili = false,
            HataKodu = string.IsNullOrWhiteSpace(hataKodu) ? McpHataKodu.BeklenmeyenHata : hataKodu.Trim(),
            Mesaj = string.IsNullOrWhiteSpace(mesaj) ? "Islem sirasinda bir hata olustu." : mesaj.Trim(),
            Veri = default
        };
    }
}

public class McpKullaniciOzetDto
{
    public string KullaniciId { get; set; } = string.Empty;

    public string Eposta { get; set; } = string.Empty;

    public IReadOnlyList<string> Roller { get; set; } = Array.Empty<string>();
}
