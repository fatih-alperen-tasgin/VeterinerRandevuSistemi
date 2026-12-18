using System.ComponentModel.DataAnnotations;

namespace VeterinerRandevuSistemi.DTO;

public class KlinikIstekDto
{
    [Required(ErrorMessage = "Klinik adi zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adi en fazla 150 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    public string? Adres { get; set; }

    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string? Telefon { get; set; }

    [StringLength(30, ErrorMessage = "Calisma saati modu en fazla 30 karakter olabilir.")]
    public string CalismaSaatiModu { get; set; } = Models.Klinik.ModStandart;

    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    public TimeOnly KapanisSaati { get; set; } = new(18, 0);
}

public class HizmetIstekDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Gecerli bir klinik secilmelidir.")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Hizmet adi zorunludur.")]
    [StringLength(120, ErrorMessage = "Hizmet adi en fazla 120 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Aciklama en fazla 500 karakter olabilir.")]
    public string? Aciklama { get; set; }

    [Range(1, 480, ErrorMessage = "Hizmet suresi 1 ile 480 dakika arasinda olmalidir.")]
    public int SureDakika { get; set; } = 30;

    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Ucret 0 ile 1000000 arasinda olmalidir.")]
    public decimal Ucret { get; set; }
}

public class VeterinerHekimIstekDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Gecerli bir klinik secilmelidir.")]
    public int KlinikId { get; set; }

    [StringLength(450, ErrorMessage = "Kullanici kimligi en fazla 450 karakter olabilir.")]
    public string? KullaniciId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlik alani zorunludur.")]
    [StringLength(120, ErrorMessage = "Uzmanlik alani en fazla 120 karakter olabilir.")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    public TimeOnly CalismaBaslangic { get; set; } = new(9, 0);

    public TimeOnly CalismaBitis { get; set; } = new(17, 0);
}

public class EvcilHayvanIstekDto
{
    [Required(ErrorMessage = "Evcil hayvan adi zorunludur.")]
    [StringLength(80, ErrorMessage = "Evcil hayvan adi en fazla 80 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tur bilgisi zorunludur.")]
    [StringLength(60, ErrorMessage = "Tur bilgisi en fazla 60 karakter olabilir.")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(80, ErrorMessage = "Irk bilgisi en fazla 80 karakter olabilir.")]
    public string? Irk { get; set; }

    public DateOnly? DogumTarihi { get; set; }

    [Range(typeof(decimal), "0.01", "500", ParseLimitsInInvariantCulture = true, ErrorMessage = "Kilo degeri 0.01 ile 500 kg arasinda olmalidir.")]
    public decimal? KiloKg { get; set; }
}

public class AsiKaydiIstekDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Gecerli bir evcil hayvan secilmelidir.")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Asi adi zorunludur.")]
    [StringLength(120, ErrorMessage = "Asi adi en fazla 120 karakter olabilir.")]
    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapilmaTarihi { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    public string? Notlar { get; set; }
}

public class RandevuOlusturIstekDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Gecerli bir evcil hayvan secilmelidir.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Gecerli bir hizmet secilmelidir.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Gecerli bir veteriner hekim secilmelidir.")]
    public int VeterinerHekimId { get; set; }

    public DateTime RandevuTarihi { get; set; }
}

public class RandevuDurumIstekDto
{
    [Required(ErrorMessage = "Yeni randevu durumu zorunludur.")]
    [StringLength(30, ErrorMessage = "Randevu durumu en fazla 30 karakter olabilir.")]
    public string Durum { get; set; } = string.Empty;
}
