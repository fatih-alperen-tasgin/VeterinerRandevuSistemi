using System.ComponentModel.DataAnnotations;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.ViewModels;

public class SifremiUnuttumViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256, ErrorMessage = "E-posta adresi en fazla 256 karakter olabilir.")]
    [Display(Name = "E-posta Adresi")]
    public string Eposta { get; set; } = string.Empty;

    public bool TalepGonderildiMi { get; set; }

    public string? BilgiMesaji { get; set; }

    public string? GelistiriciTestBaglantisi { get; set; }
}

public class SifreSifirlaViewModel : IValidatableObject
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256, ErrorMessage = "E-posta adresi en fazla 256 karakter olabilir.")]
    [Display(Name = "E-posta Adresi")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Sıfırlama bağlantısı geçersiz.")]
    public string Jeton { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [StringLength(100, ErrorMessage = "Şifre en fazla 100 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Şifre")]
    public string YeniParola { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Şifre Tekrar")]
    public string YeniParolaTekrar { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        ServisSonucu sifreKontrol = GucluSifreYardimcisi.Dogrula(YeniParola);
        if (!sifreKontrol.Basarili)
        {
            yield return new ValidationResult(sifreKontrol.Mesaj, [nameof(YeniParola)]);
        }

        if (!string.Equals(YeniParola, YeniParolaTekrar, StringComparison.Ordinal))
        {
            yield return new ValidationResult("Şifreler birbiriyle eşleşmiyor.", [nameof(YeniParolaTekrar)]);
        }
    }
}
