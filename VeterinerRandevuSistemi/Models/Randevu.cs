using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.Models;

public class Randevu
{
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public Klinik? Klinik { get; set; }

    public int HizmetId { get; set; }

    public Hizmet? Hizmet { get; set; }

    public int VeterinerHekimId { get; set; }

    public VeterinerHekim? VeterinerHekim { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan? EvcilHayvan { get; set; }

    public DateTime BaslangicZamani { get; set; }

    public DateTime BitisZamani { get; set; }

    [Range(0, 1000000, ErrorMessage = "Ucret sifirdan kucuk olamaz.")]
    public decimal Ucret { get; set; }

    [Required(ErrorMessage = "Randevu durumu zorunludur.")]
    [StringLength(30, ErrorMessage = "Randevu durumu en fazla 30 karakter olabilir.")]
    public string Durum { get; set; } = "Bekliyor";

    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    public string? MuayeneNotu { get; set; }

    public int? TalepEdilenHizmetId { get; set; }

    public Hizmet? TalepEdilenHizmet { get; set; }

    public int? TalepEdilenVeterinerHekimId { get; set; }

    public VeterinerHekim? TalepEdilenVeterinerHekim { get; set; }

    public DateTime? TalepEdilenBaslangicZamani { get; set; }

    [StringLength(500, ErrorMessage = "Degisiklik talebi aciklamasi en fazla 500 karakter olabilir.")]
    public string? DegisiklikTalepAciklamasi { get; set; }

    [StringLength(30, ErrorMessage = "Degisiklik talep durumu en fazla 30 karakter olabilir.")]
    public string? DegisiklikTalepDurumu { get; set; }
}
