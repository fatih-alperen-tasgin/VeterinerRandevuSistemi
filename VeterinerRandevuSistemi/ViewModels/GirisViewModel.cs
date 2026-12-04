using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.ViewModels;

public class GirisViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256, ErrorMessage = "E-posta adresi en fazla 256 karakter olabilir.")]
    [Display(Name = "E-posta Adresi")]
    public string Eposta { get; set; } = string.Empty;

    // Odev gereksinimi olan baslangic yonetici parolasi ("sau") icin alt sinir 3 olarak tanimlanmistir.
    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az 3, en fazla 100 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Parola { get; set; } = string.Empty;

    [Display(Name = "Beni Hatırla")]
    public bool BeniHatirla { get; set; }

    public string? DonusAdresi { get; set; }
}
