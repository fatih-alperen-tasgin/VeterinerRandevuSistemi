using System.ComponentModel.DataAnnotations;
using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.ViewModels;

public class AsistanSayfaViewModel
{
    public bool YoneticiMi { get; set; }
    public bool UyeMi { get; set; }
    public string OturumEposta { get; set; } = string.Empty;
    public string? Soru { get; set; }
    public string? SeciliKomut { get; set; }
    public AsistanYanitViewModel? Yanit { get; set; }
    public AsistanRandevuOnayViewModel RandevuOnayFormu { get; set; } = new();
    public AsistanRandevuDurumOnayViewModel RandevuDurumFormu { get; set; } = new();
    public List<EvcilHayvanDto> EvcilHayvanSecenekleri { get; set; } = new();
    public List<KlinikDto> KlinikSecenekleri { get; set; } = new();
    public List<HizmetDto> HizmetSecenekleri { get; set; } = new();
    public List<VeterinerHekimDto> HekimSecenekleri { get; set; } = new();
    public List<RandevuDto> YoneticiRandevuSecenekleri { get; set; } = new();
}

public class AsistanYanitViewModel
{
    public bool Basarili { get; set; } = true;
    public string NiyetKodu { get; set; } = "ozet";
    public string Baslik { get; set; } = string.Empty;
    public string OzetMesaj { get; set; } = string.Empty;
    public string? HataKodu { get; set; }
    public List<string> BilgiMaddeleri { get; set; } = new();
    public List<EvcilHayvanDto> EvcilHayvanlar { get; set; } = new();
    public List<AsiKaydiDto> AsiKayitlari { get; set; } = new();
    public List<RandevuDto> Randevular { get; set; } = new();
    public List<KlinikDto> Klinikler { get; set; } = new();
    public List<HizmetDto> Hizmetler { get; set; } = new();
    public List<VeterinerHekimDto> Hekimler { get; set; } = new();
    public RaporOzetiDto? RaporOzeti { get; set; }
    public RandevuDto? OlusturulanRandevu { get; set; }
    public AsistanRandevuOnayViewModel? OnayBekleyenRandevu { get; set; }
    public RandevuDto? GuncellenenRandevu { get; set; }
    public AsistanRandevuDurumOnayViewModel? OnayBekleyenDurumGuncelleme { get; set; }
}

public class AsistanRandevuOnayViewModel
{
    [Display(Name = "Evcil Hayvan")]
    [Range(1, int.MaxValue, ErrorMessage = "Lutfen bir evcil hayvan seciniz.")]
    public int EvcilHayvanId { get; set; }

    [Display(Name = "Klinik")]
    [Range(1, int.MaxValue, ErrorMessage = "Lutfen bir klinik seciniz.")]
    public int KlinikId { get; set; }

    [Display(Name = "Hizmet")]
    [Range(1, int.MaxValue, ErrorMessage = "Lutfen bir hizmet seciniz.")]
    public int HizmetId { get; set; }

    [Display(Name = "Veteriner Hekim")]
    [Range(1, int.MaxValue, ErrorMessage = "Lutfen bir veteriner hekim seciniz.")]
    public int VeterinerHekimId { get; set; }

    [Display(Name = "Randevu Tarihi")]
    [Required(ErrorMessage = "Lutfen randevu tarihi seciniz.")]
    public DateOnly? RandevuTarihi { get; set; }

    [Display(Name = "Randevu Saati")]
    [Required(ErrorMessage = "Lutfen randevu saati seciniz.")]
    public TimeOnly? RandevuSaati { get; set; }

    [Display(Name = "Notlar (Istege Bagli)")]
    [StringLength(500, ErrorMessage = "Not alani en fazla 500 karakter olabilir.")]
    public string? Notlar { get; set; }

    public bool OnayHazirMi { get; set; }
    public string? EvcilHayvanAdi { get; set; }
    public string? KlinikAdi { get; set; }
    public string? HizmetAdi { get; set; }
    public int HizmetSureDakika { get; set; }
    public decimal HizmetUcret { get; set; }
    public string? VeterinerHekimAdi { get; set; }
}

public class AsistanRandevuDurumOnayViewModel
{
    [Display(Name = "Randevu")]
    [Range(1, int.MaxValue, ErrorMessage = "Lutfen bir randevu seciniz.")]
    public int RandevuId { get; set; }

    [Display(Name = "Yeni Durum")]
    [Required(ErrorMessage = "Lutfen yeni randevu durumunu seciniz.")]
    [StringLength(30, ErrorMessage = "Durum degeri en fazla 30 karakter olabilir.")]
    public string YeniDurum { get; set; } = string.Empty;

    [Display(Name = "Muayene Notu (Istege Bagli)")]
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    public string? MuayeneNotu { get; set; }

    public bool OnayHazirMi { get; set; }
    public string? MevcutDurum { get; set; }
    public DateTime? BaslangicZamani { get; set; }
    public DateTime? BitisZamani { get; set; }
    public string? EvcilHayvanAdi { get; set; }
    public string? KlinikAdi { get; set; }
    public string? HizmetAdi { get; set; }
    public string? VeterinerHekimAdi { get; set; }
    public string? MevcutMuayeneNotu { get; set; }
}
