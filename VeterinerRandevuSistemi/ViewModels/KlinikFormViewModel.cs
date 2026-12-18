using System.ComponentModel.DataAnnotations;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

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
    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olmalıdır.")]
    [RegularExpression(
        @"^[0-9\s\+\-\(\)]+$",
        ErrorMessage = "Telefon numarası harf veya geçersiz karakter içeremez. Yalnızca rakam, boşluk, +, -, ( ve ) karakterlerini kullanın.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "Çalışma saati modu zorunludur.")]
    [StringLength(30, ErrorMessage = "Çalışma saati modu en fazla 30 karakter olmalıdır.")]
    [Display(Name = "Çalışma Saati Modu")]
    public string CalismaSaatiModu { get; set; } = Klinik.ModStandart;

    [Display(Name = "Açılış Saati")]
    public TimeOnly? AcilisSaati { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly? KapanisSaati { get; set; } = new(18, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        ServisSonucu telefonSonucu = KlinikServisi.TelefonDogrula(Telefon);
        if (!telefonSonucu.Basarili)
        {
            yield return new ValidationResult(telefonSonucu.Mesaj, [nameof(Telefon)]);
        }

        string temizMod = string.IsNullOrWhiteSpace(CalismaSaatiModu)
            ? string.Empty
            : CalismaSaatiModu.Trim();

        if (!Klinik.CalismaModuGecerliMi(temizMod))
        {
            yield return new ValidationResult(
                "Geçerli bir çalışma saati modu seçiniz.",
                [nameof(CalismaSaatiModu)]);
            yield break;
        }

        if (temizMod == Klinik.ModYediYirmiDort)
        {
            yield break;
        }

        if (!AcilisSaati.HasValue)
        {
            yield return new ValidationResult("Açılış saati zorunludur.", [nameof(AcilisSaati)]);
        }

        if (!KapanisSaati.HasValue)
        {
            yield return new ValidationResult("Kapanış saati zorunludur.", [nameof(KapanisSaati)]);
        }

        if (AcilisSaati.HasValue && KapanisSaati.HasValue && AcilisSaati.Value >= KapanisSaati.Value)
        {
            yield return new ValidationResult(
                "Açılış saati, kapanış saatinden önce olmalıdır.",
                [nameof(KapanisSaati)]);
        }
    }
}
