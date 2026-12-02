using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.Models;

public class VeterinerHekim
{
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }

    [StringLength(450)]
    public string? KullaniciId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlik alani zorunludur.")]
    [StringLength(120, ErrorMessage = "Uzmanlik alani en fazla 120 karakter olabilir.")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    public TimeOnly CalismaBaslangic { get; set; } = new(9, 0);

    public TimeOnly CalismaBitis { get; set; } = new(17, 0);

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
