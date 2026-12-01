using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adi zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adi en fazla 150 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    public string? Adres { get; set; }

    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string? Telefon { get; set; }

    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public ICollection<VeterinerHekim> Hekimler { get; set; } = new List<VeterinerHekim>();
}
