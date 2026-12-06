using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerRandevuSistemi.ViewModels;

public class EvcilHayvanFormViewModel : IValidatableObject
{
    public const long AzamiFotografBoyutuByte = 2 * 1024 * 1024;
    public static readonly string[] IzinliFotografUzantilari = [".jpg", ".jpeg", ".png", ".webp"];

    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Evcil hayvan adı en az 2, en fazla 80 karakter olmalıdır.")]
    [Display(Name = "Evcil Hayvan Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Tür bilgisi en az 2, en fazla 60 karakter olmalıdır.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Irk bilgisi en az 2, en fazla 80 karakter olmalıdır.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo değeri 0,01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? KiloKg { get; set; }

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? FotografDosyasi { get; set; }

    public string? MevcutFotografYolu { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool MevcutFotografiKaldir { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        if (DogumTarihi.HasValue)
        {
            DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
            DateOnly enEskiTarih = new DateOnly(1900, 1, 1);

            if (DogumTarihi.Value > bugun)
            {
                yield return new ValidationResult(
                    "Doğum tarihi bugünden ileri bir tarih olamaz.",
                    [nameof(DogumTarihi)]);
            }
            else if (DogumTarihi.Value < enEskiTarih)
            {
                yield return new ValidationResult(
                    "Doğum tarihi 01.01.1900 tarihinden önce olamaz.",
                    [nameof(DogumTarihi)]);
            }
        }

        if (KiloKg.HasValue && (KiloKg.Value <= 0 || KiloKg.Value > 500))
        {
            yield return new ValidationResult(
                "Kilo değeri 0'dan büyük ve en fazla 500 kg olmalıdır.",
                [nameof(KiloKg)]);
        }

        if (FotografDosyasi != null)
        {
            if (FotografDosyasi.Length <= 0)
            {
                yield return new ValidationResult(
                    "Seçilen fotoğraf dosyası boş olamaz.",
                    [nameof(FotografDosyasi)]);
            }
            else if (FotografDosyasi.Length > AzamiFotografBoyutuByte)
            {
                yield return new ValidationResult(
                    "Fotoğraf dosyası en fazla 2 MB boyutunda olabilir.",
                    [nameof(FotografDosyasi)]);
            }

            string uzanti = Path.GetExtension(FotografDosyasi.FileName).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(uzanti) || !IzinliFotografUzantilari.Contains(uzanti))
            {
                yield return new ValidationResult(
                    "Yalnızca .jpg, .jpeg, .png ve .webp uzantılı fotoğraflar yüklenebilir.",
                    [nameof(FotografDosyasi)]);
            }
        }
    }
}

public class EvcilHayvanListeElemaniViewModel
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Tur { get; set; } = string.Empty;

    public string Irk { get; set; } = string.Empty;

    public DateOnly? DogumTarihi { get; set; }

    public decimal? KiloKg { get; set; }

    public string? FotografYolu { get; set; }
}
