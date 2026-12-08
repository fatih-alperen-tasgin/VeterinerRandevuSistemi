namespace VeterinerRandevuSistemi.DTO;

public class ApiYanitDto<T>
{
    public bool BasariliMi { get; set; }

    public string Mesaj { get; set; } = string.Empty;

    public List<string> Hatalar { get; set; } = new();

    public T? Veri { get; set; }

    public static ApiYanitDto<T> Basarili(T veri, string mesaj = "Islem basariyla tamamlandi.")
    {
        return new ApiYanitDto<T>
        {
            BasariliMi = true,
            Mesaj = string.IsNullOrWhiteSpace(mesaj) ? "Islem basariyla tamamlandi." : mesaj.Trim(),
            Veri = veri,
            Hatalar = new List<string>()
        };
    }

    public static ApiYanitDto<T> Hatali(string mesaj, List<string>? hatalar = null)
    {
        List<string> temizHatalar = hatalar?
            .Where(h => !string.IsNullOrWhiteSpace(h))
            .Select(h => h.Trim())
            .ToList() ?? new List<string>();

        return new ApiYanitDto<T>
        {
            BasariliMi = false,
            Mesaj = string.IsNullOrWhiteSpace(mesaj) ? "Islem sirasinda bir hata olustu." : mesaj.Trim(),
            Veri = default,
            Hatalar = temizHatalar
        };
    }

    public static ApiYanitDto<T> Hatali(string mesaj, string hata)
    {
        List<string> hataListesi = string.IsNullOrWhiteSpace(hata)
            ? new List<string>()
            : new List<string> { hata.Trim() };

        return Hatali(mesaj, hataListesi);
    }
}
