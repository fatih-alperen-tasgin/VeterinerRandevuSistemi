using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.ViewModels;

public class KayitViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Ad soyad en az 3, en fazla 120 karakter olmalıdır.")]
    [RegularExpression(@"^[^\d]+$", ErrorMessage = "Ad soyad alanı rakam içeremez.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256, ErrorMessage = "E-posta adresi en fazla 256 karakter olabilir.")]
    [Display(Name = "E-posta Adresi")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az 6, en fazla 100 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Parola { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Parola), ErrorMessage = "Parolalar birbiriyle eşleşmiyor.")]
    [Display(Name = "Parola Tekrar")]
    public string ParolaTekrar { get; set; } = string.Empty;

    public string? DonusAdresi { get; set; }
}
