using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.ViewModels;

public class KlinikFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Klinik adı en az 2, en fazla 150 karakter olmalıdır.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik adresi zorunludur.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Adres en az 5, en fazla 300 karakter olmalıdır.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20, MinimumLength = 7, ErrorMessage = "Telefon numarası en az 7, en fazla 20 karakter olmalıdır.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        if (AcilisSaati >= KapanisSaati)
        {
            yield return new ValidationResult(
                "Açılış saati, kapanış saatinden önce olmalıdır.",
                [nameof(KapanisSaati)]);
        }
    }
}
