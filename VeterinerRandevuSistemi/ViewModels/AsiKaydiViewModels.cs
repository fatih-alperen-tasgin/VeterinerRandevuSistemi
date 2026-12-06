using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerRandevuSistemi.ViewModels;

public class AsiKaydiFormViewModel : IValidatableObject
{
    public static readonly DateOnly EnEskiGecerliTarih = new(1900, 1, 1);

    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı en az 2, en fazla 120 karakter olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapılma tarihi zorunludur.")]
    [Display(Name = "Yapılma Tarihi")]
    public DateOnly YapilmaTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki Doz Tarihi (İsteğe Bağlı)")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar (İsteğe Bağlı)")]
    public string? Notlar { get; set; }

    public List<SelectListItem> EvcilHayvanlar { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        DateOnly enIleriSonrakiDoz = bugun.AddYears(20);

        string temizAsiAdi = AsiAdi?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(temizAsiAdi))
        {
            yield return new ValidationResult(
                "Aşı adı boş bırakılamaz.",
                [nameof(AsiAdi)]);
        }
        else if (temizAsiAdi.Length < 2 || temizAsiAdi.Length > 120)
        {
            yield return new ValidationResult(
                "Aşı adı boşluklar hariç en az 2, en fazla 120 karakter olmalıdır.",
                [nameof(AsiAdi)]);
        }

        string? temizNotlar = string.IsNullOrWhiteSpace(Notlar) ? null : Notlar.Trim();
        if (temizNotlar != null && temizNotlar.Length > 500)
        {
            yield return new ValidationResult(
                "Notlar en fazla 500 karakter olabilir.",
                [nameof(Notlar)]);
        }

        if (YapilmaTarihi < EnEskiGecerliTarih)
        {
            yield return new ValidationResult(
                "Yapılma tarihi 01.01.1900 tarihinden önce olamaz.",
                [nameof(YapilmaTarihi)]);
        }
        else if (YapilmaTarihi > bugun)
        {
            yield return new ValidationResult(
                "Yapılma tarihi bugünden ileri bir tarih olamaz.",
                [nameof(YapilmaTarihi)]);
        }

        if (SonrakiDozTarihi.HasValue)
        {
            if (SonrakiDozTarihi.Value < YapilmaTarihi)
            {
                yield return new ValidationResult(
                    "Sonraki doz tarihi, yapılma tarihinden önce olamaz.",
                    [nameof(SonrakiDozTarihi)]);
            }
            else if (SonrakiDozTarihi.Value > enIleriSonrakiDoz)
            {
                yield return new ValidationResult(
                    "Sonraki doz tarihi en fazla 20 yıl sonrası olabilir.",
                    [nameof(SonrakiDozTarihi)]);
            }
        }
    }
}

public class AsiKaydiListeSatiriViewModel
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string EvcilHayvanTurIrk { get; set; } = string.Empty;

    public string? SahipKisaKodu { get; set; }

    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapilmaTarihi { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }

    public string? Notlar { get; set; }

    public string DozDurumEtiketi { get; set; } = string.Empty;

    public string DozDurumRozetSinifi { get; set; } = string.Empty;
}

public class AsiKaydiListeViewModel
{
    public bool YoneticiMi { get; set; }

    public int? SeciliEvcilHayvanId { get; set; }

    public string? SeciliEvcilHayvanBaslik { get; set; }

    public bool EvcilHayvanVarMi { get; set; }

    public List<SelectListItem> EvcilHayvanlar { get; set; } = new();

    public List<AsiKaydiListeSatiriViewModel> AsiKayitlari { get; set; } = new();
}
