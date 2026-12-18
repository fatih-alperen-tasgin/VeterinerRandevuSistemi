using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.ViewModels;

public class ProfilViewModel
{
    [Display(Name = "E-posta Adresi")]
    public string Eposta { get; set; } = string.Empty;

    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Ad soyad en az 2, en fazla 120 karakter olabilir.")]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "Telefon Numarası")]
    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
    public string? Telefon { get; set; }
}
