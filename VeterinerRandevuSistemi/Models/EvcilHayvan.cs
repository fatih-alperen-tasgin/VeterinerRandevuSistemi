using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Sahip kullanici bilgisi zorunludur.")]
    [StringLength(450)]
    public string SahipKullaniciId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Evcil hayvan adi zorunludur.")]
    [StringLength(80, ErrorMessage = "Evcil hayvan adi en fazla 80 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tur bilgisi zorunludur.")]
    [StringLength(60, ErrorMessage = "Tur bilgisi en fazla 60 karakter olabilir.")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(80, ErrorMessage = "Irk bilgisi en fazla 80 karakter olabilir.")]
    public string? Irk { get; set; }

    public DateOnly? DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo degeri 0.01 ile 500 kg arasinda olmalidir.")]
    public decimal? KiloKg { get; set; }

    [StringLength(300, ErrorMessage = "Fotograf yolu en fazla 300 karakter olabilir.")]
    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
