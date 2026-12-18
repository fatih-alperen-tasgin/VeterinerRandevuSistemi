using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.Models;

public class Klinik
{
    public const string ModStandart = "Standart";
    public const string ModYediYirmiDort = "YediYirmiDort";
    public const string ModHaftaIci = "HaftaIci";
    public const string ModPazarKapali = "PazarKapali";

    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adi zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adi en fazla 150 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    public string? Adres { get; set; }

    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Calisma saati modu zorunludur.")]
    [StringLength(30, ErrorMessage = "Calisma saati modu en fazla 30 karakter olabilir.")]
    public string CalismaSaatiModu { get; set; } = ModStandart;

    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public ICollection<VeterinerHekim> Hekimler { get; set; } = new List<VeterinerHekim>();

    public static bool CalismaModuGecerliMi(string? mod)
    {
        if (string.IsNullOrWhiteSpace(mod))
        {
            return false;
        }

        string temizMod = mod.Trim();
        return string.Equals(temizMod, ModStandart, StringComparison.Ordinal) ||
               string.Equals(temizMod, ModYediYirmiDort, StringComparison.Ordinal) ||
               string.Equals(temizMod, ModHaftaIci, StringComparison.Ordinal) ||
               string.Equals(temizMod, ModPazarKapali, StringComparison.Ordinal);
    }

    public static string CalismaModuEtiketiGetir(string? mod)
    {
        if (string.IsNullOrWhiteSpace(mod))
        {
            return "Standart (Başlangıç - Bitiş Saati)";
        }

        return mod.Trim() switch
        {
            ModYediYirmiDort => "7/24 Açık",
            ModHaftaIci => "Hafta İçi Açık (Hafta Sonu Kapalı)",
            ModPazarKapali => "Pazar Kapalı",
            _ => "Standart (Başlangıç - Bitiş Saati)"
        };
    }

    public string CalismaSaatiOzetiGetir()
    {
        string temizMod = string.IsNullOrWhiteSpace(CalismaSaatiModu)
            ? ModStandart
            : CalismaSaatiModu.Trim();

        return temizMod switch
        {
            ModYediYirmiDort => "7/24 Açık",
            ModHaftaIci => $"{AcilisSaati:HH:mm} - {KapanisSaati:HH:mm} (Hafta İçi)",
            ModPazarKapali => $"{AcilisSaati:HH:mm} - {KapanisSaati:HH:mm} (Pazar Kapalı)",
            _ => $"{AcilisSaati:HH:mm} - {KapanisSaati:HH:mm}"
        };
    }
}
