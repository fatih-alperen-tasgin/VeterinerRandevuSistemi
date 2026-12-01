using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Asi adi zorunludur.")]
    [StringLength(120, ErrorMessage = "Asi adi en fazla 120 karakter olabilir.")]
    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapilmaTarihi { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    public string? Notlar { get; set; }
}
