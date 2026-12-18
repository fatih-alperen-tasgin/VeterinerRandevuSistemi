using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerRandevuSistemi.Models;

public class UygulamaKullanicisi : IdentityUser
{
    [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
    public string? AdSoyad { get; set; }
}
