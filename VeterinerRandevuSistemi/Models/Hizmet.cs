using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.Models;

public class Hizmet
{
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Hizmet adi zorunludur.")]
    [StringLength(120, ErrorMessage = "Hizmet adi en fazla 120 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Aciklama en fazla 500 karakter olabilir.")]
    public string? Aciklama { get; set; }

    [Range(1, 480, ErrorMessage = "Hizmet suresi 1 ile 480 dakika arasinda olmalidir.")]
    public int SureDakika { get; set; } = 30;

    [Range(0, 1000000, ErrorMessage = "Ucret sifirdan kucuk olamaz.")]
    public decimal Ucret { get; set; }

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
