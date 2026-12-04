using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.ViewModels;

public class VeterinerHekimFormViewModel : IValidatableObject
{
    public const string ModYok = "Yok";
    public const string ModMevcut = "Mevcut";
    public const string ModYeni = "Yeni";

    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir klinik seçiniz.")]
    [Display(Name = "Bağlı Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Ad soyad en az 3, en fazla 120 karakter olmalıdır.")]
    [RegularExpression(@"^[^\d]+$", ErrorMessage = "Ad soyad alanı rakam içeremez.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Uzmanlık alanı en az 2, en fazla 120 karakter olmalıdır.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Required(ErrorMessage = "Çalışma başlangıç saati zorunludur.")]
    [Display(Name = "Çalışma Başlangıç Saati")]
    public TimeOnly CalismaBaslangic { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Çalışma bitiş saati zorunludur.")]
    [Display(Name = "Çalışma Bitiş Saati")]
    public TimeOnly CalismaBitis { get; set; } = new(17, 0);

    [Display(Name = "Veteriner Kullanıcı Hesabı")]
    public string HesapSecimModu { get; set; } = ModYok;

    [Display(Name = "Mevcut Veteriner Hesabı")]
    public string? KullaniciId { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256, ErrorMessage = "E-posta adresi en fazla 256 karakter olabilir.")]
    [Display(Name = "Yeni Veteriner E-posta")]
    public string? YeniVeterinerEposta { get; set; }

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az 6, en fazla 100 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Veteriner Parola")]
    public string? YeniVeterinerParola { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Yeni Veteriner Parola Tekrar")]
    public string? YeniVeterinerParolaTekrar { get; set; }

    public string? BagliKullaniciEposta { get; set; }

    public List<SelectListItem> Klinikler { get; set; } = new();

    public List<SelectListItem> MevcutVeterinerKullanicilar { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        if (CalismaBaslangic >= CalismaBitis)
        {
            yield return new ValidationResult(
                "Çalışma başlangıç saati, bitiş saatinden önce olmalıdır.",
                [nameof(CalismaBitis)]);
        }

        string temizMod = HesapSecimModu?.Trim() ?? ModYok;
        if (temizMod != ModYok && temizMod != ModMevcut && temizMod != ModYeni)
        {
            yield return new ValidationResult(
                "Geçersiz hesap eşleştirme seçeneği.",
                [nameof(HesapSecimModu)]);
            yield break;
        }

        if (temizMod == ModMevcut && string.IsNullOrWhiteSpace(KullaniciId))
        {
            yield return new ValidationResult(
                "Lütfen mevcut bir veteriner kullanıcısı seçiniz.",
                [nameof(KullaniciId)]);
        }

        if (temizMod == ModYeni)
        {
            if (string.IsNullOrWhiteSpace(YeniVeterinerEposta))
            {
                yield return new ValidationResult(
                    "Yeni veteriner hesabı için e-posta adresi zorunludur.",
                    [nameof(YeniVeterinerEposta)]);
            }

            if (string.IsNullOrEmpty(YeniVeterinerParola) || YeniVeterinerParola.Length < 6)
            {
                yield return new ValidationResult(
                    "Yeni veteriner hesabı için parola en az 6 karakter olmalıdır.",
                    [nameof(YeniVeterinerParola)]);
            }

            if (string.IsNullOrEmpty(YeniVeterinerParolaTekrar))
            {
                yield return new ValidationResult(
                    "Parola tekrarı zorunludur.",
                    [nameof(YeniVeterinerParolaTekrar)]);
            }
            else if (!string.Equals(YeniVeterinerParola, YeniVeterinerParolaTekrar, StringComparison.Ordinal))
            {
                yield return new ValidationResult(
                    "Parolalar birbiriyle eşleşmiyor.",
                    [nameof(YeniVeterinerParolaTekrar)]);
            }
        }
    }
}

public class VeterinerHekimListeSatiriViewModel
{
    public VeterinerHekim Hekim { get; set; } = null!;

    public string? BagliKullaniciEposta { get; set; }
}

public class VeterinerHekimListeViewModel
{
    public int? SeciliKlinikId { get; set; }

    public string? UzmanlikFiltresi { get; set; }

    public List<SelectListItem> Klinikler { get; set; } = new();

    public List<VeterinerHekimListeSatiriViewModel> Hekimler { get; set; } = new();
}
