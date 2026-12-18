namespace VeterinerRandevuSistemi.DTO;

public class KlinikDto
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string? Adres { get; set; }

    public string? Telefon { get; set; }

    public string CalismaSaatiModu { get; set; } = Models.Klinik.ModStandart;

    public TimeOnly AcilisSaati { get; set; }

    public TimeOnly KapanisSaati { get; set; }
}

public class HizmetDto
{
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;

    public string Ad { get; set; } = string.Empty;

    public string? Aciklama { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }
}

public class VeterinerHekimDto
{
    public int Id { get; set; }

    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;

    public string AdSoyad { get; set; } = string.Empty;

    public string UzmanlikAlani { get; set; } = string.Empty;

    public TimeOnly CalismaBaslangic { get; set; }

    public TimeOnly CalismaBitis { get; set; }
}

public class EvcilHayvanDto
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Tur { get; set; } = string.Empty;

    public string? Irk { get; set; }

    public DateOnly? DogumTarihi { get; set; }

    public decimal? KiloKg { get; set; }

    public string? FotografYolu { get; set; }

    public string SahipKullaniciId { get; set; } = string.Empty;
}

public class AsiKaydiDto
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAdi { get; set; } = string.Empty;

    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapilmaTarihi { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }

    public string? Notlar { get; set; }
}

public class RandevuDto
{
    public int Id { get; set; }

    public DateTime BaslangicZamani { get; set; }

    public DateTime BitisZamani { get; set; }

    public string Durum { get; set; } = string.Empty;

    public decimal Ucret { get; set; }

    public string? MuayeneNotu { get; set; }

    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;

    public int VeterinerHekimId { get; set; }

    public string VeterinerHekimAdi { get; set; } = string.Empty;

    public int HizmetId { get; set; }

    public string HizmetAdi { get; set; } = string.Empty;

    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAdi { get; set; } = string.Empty;

    public string? DegisiklikTalepDurumu { get; set; }
}
