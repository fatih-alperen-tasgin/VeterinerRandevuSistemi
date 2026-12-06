using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerRandevuSistemi.ViewModels;

public class RandevuOlusturViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerHekimId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly RandevuTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    [Display(Name = "Randevu Saati")]
    public TimeOnly RandevuSaati { get; set; } = new(9, 0);

    public List<SelectListItem> EvcilHayvanlar { get; set; } = new();

    public List<SelectListItem> Klinikler { get; set; } = new();

    public List<SelectListItem> Hizmetler { get; set; } = new();

    public List<SelectListItem> VeterinerHekimler { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
        DateOnly enIleriTarih = bugun.AddYears(1);

        if (RandevuTarihi < bugun)
        {
            yield return new ValidationResult(
                "Geçmiş bir tarihe randevu oluşturulamaz.",
                [nameof(RandevuTarihi)]);
            yield break;
        }

        if (RandevuTarihi > enIleriTarih)
        {
            yield return new ValidationResult(
                "En fazla 1 yıl sonrası için randevu oluşturulabilir.",
                [nameof(RandevuTarihi)]);
            yield break;
        }

        DateTime secilenZaman = RandevuTarihi.ToDateTime(RandevuSaati);
        if (secilenZaman <= DateTime.Now)
        {
            yield return new ValidationResult(
                "Geçmiş bir tarih veya saate randevu oluşturulamaz.",
                [nameof(RandevuSaati)]);
        }
    }
}

public class RandevuMuayeneNotuViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçersiz randevu kimliği.")]
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000, MinimumLength = 3, ErrorMessage = "Muayene notu en az 3, en fazla 1000 karakter olmalıdır.")]
    [Display(Name = "Muayene Notu")]
    public string MuayeneNotu { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        string temizNot = MuayeneNotu?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(temizNot))
        {
            yield return new ValidationResult(
                "Muayene notu boş bırakılamaz.",
                [nameof(MuayeneNotu)]);
        }
        else if (temizNot.Length < 3 || temizNot.Length > 1000)
        {
            yield return new ValidationResult(
                "Muayene notu boşluklar hariç en az 3, en fazla 1000 karakter olmalıdır.",
                [nameof(MuayeneNotu)]);
        }
    }
}

public class RandevuDurumGuncelleViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçersiz randevu kimliği.")]
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Yeni durum bilgisi zorunludur.")]
    [StringLength(30, ErrorMessage = "Durum bilgisi en fazla 30 karakter olabilir.")]
    public string YeniDurum { get; set; } = string.Empty;
}

public class RandevuListeSatiriViewModel
{
    public int Id { get; set; }

    public string KlinikAd { get; set; } = string.Empty;

    public string HizmetAd { get; set; } = string.Empty;

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public string VeterinerHekimAd { get; set; } = string.Empty;

    public string VeterinerUzmanlik { get; set; } = string.Empty;

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string EvcilHayvanTurIrk { get; set; } = string.Empty;

    public string? SahipKisaKodu { get; set; }

    public DateTime BaslangicZamani { get; set; }

    public DateTime BitisZamani { get; set; }

    public string Durum { get; set; } = string.Empty;

    public string DurumEtiketi { get; set; } = string.Empty;

    public string DurumRozetSinifi { get; set; } = string.Empty;

    public string? MuayeneNotu { get; set; }

    public bool OnaylanabilirMi { get; set; }

    public bool ReddedilebilirMi { get; set; }

    public bool TamamlanabilirMi { get; set; }

    public bool SilinebilirMi { get; set; }
}

public class RandevuListeViewModel
{
    public bool YoneticiMi { get; set; }

    public bool VeterinerMi { get; set; }

    public bool UyeMi { get; set; }

    public bool VeterinerProfiliBagliMi { get; set; } = true;

    public string? SeciliDurum { get; set; }

    public List<SelectListItem> DurumSecenekleri { get; set; } = new();

    public List<RandevuListeSatiriViewModel> Randevular { get; set; } = new();
}

public class RandevuDetayViewModel
{
    public RandevuListeSatiriViewModel Randevu { get; set; } = null!;

    public bool YoneticiMi { get; set; }

    public bool VeterinerMi { get; set; }

    public bool UyeMi { get; set; }

    public bool DurumGuncellenebilirMi { get; set; }

    public bool MuayeneNotuGirilebilirMi { get; set; }

    public bool SilinebilirMi { get; set; }

    public RandevuMuayeneNotuViewModel MuayeneNotuFormu { get; set; } = new();
}
