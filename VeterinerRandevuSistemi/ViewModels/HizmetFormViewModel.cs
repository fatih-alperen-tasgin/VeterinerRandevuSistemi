using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.ViewModels;

public class HizmetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir klinik seçiniz.")]
    [Display(Name = "Bağlı Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Hizmet adı en az 2, en fazla 120 karakter olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
    [Range(1, 480, ErrorMessage = "Hizmet süresi 1 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; } = 30;

    [Required(ErrorMessage = "Hizmet ücreti zorunludur.")]
    [Range(0.01, 1000000, ErrorMessage = "Hizmet ücreti 0'dan büyük olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    public List<SelectListItem> Klinikler { get; set; } = new();
}

public class HizmetListeViewModel
{
    public int? SeciliKlinikId { get; set; }

    public List<SelectListItem> Klinikler { get; set; } = new();

    public List<Hizmet> Hizmetler { get; set; } = new();
}
