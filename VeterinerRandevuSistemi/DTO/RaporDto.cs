namespace VeterinerRandevuSistemi.DTO;

public class RaporFiltreDto
{
    public DateTime? BaslangicTarihi { get; set; }

    public DateTime? BitisTarihi { get; set; }

    public int? KlinikId { get; set; }

    public int? VeterinerHekimId { get; set; }

    public int YaklasanGunSayisi { get; set; } = 30;
}

public class KlinikRandevuYogunlukDto
{
    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;

    public int ToplamRandevu { get; set; }

    public int BekleyenRandevu { get; set; }

    public int OnaylananRandevu { get; set; }

    public int TamamlananRandevu { get; set; }

    public int ReddedilenRandevu { get; set; }

    public int IptalEdilenRandevu { get; set; }

    public decimal TamamlanmaOraniYuzde { get; set; }
}

public class HekimPerformansDto
{
    public int VeterinerHekimId { get; set; }

    public string VeterinerHekimAdi { get; set; } = string.Empty;

    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;

    public int ToplamRandevu { get; set; }

    public int TamamlananRandevu { get; set; }

    public int ReddedilenRandevu { get; set; }

    public int IptalEdilenRandevu { get; set; }

    public decimal TamamlanmaOraniYuzde { get; set; }
}

public class HizmetDagilimDto
{
    public int HizmetId { get; set; }

    public string HizmetAdi { get; set; } = string.Empty;

    public int KlinikId { get; set; }

    public string KlinikAdi { get; set; } = string.Empty;

    public int RandevuSayisi { get; set; }

    public decimal BirimUcret { get; set; }

    public decimal TahminiToplamGelir { get; set; }

    public decimal PayYuzde { get; set; }
}

public class RandevuDurumDagilimDto
{
    public string Durum { get; set; } = string.Empty;

    public int RandevuSayisi { get; set; }

    public decimal OranYuzde { get; set; }
}

public class AsiDurumRaporDto
{
    public int AsiKaydiId { get; set; }

    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAdi { get; set; } = string.Empty;

    public string HayvanTuru { get; set; } = string.Empty;

    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapilmaTarihi { get; set; }

    public DateOnly SonrakiDozTarihi { get; set; }

    public string Durum { get; set; } = string.Empty;

    public int KalanGun { get; set; }
}

public class RaporOzetiDto
{
    public DateTime? BaslangicTarihi { get; set; }

    public DateTime? BitisTarihi { get; set; }

    public List<KlinikRandevuYogunlukDto> KlinikYogunluklari { get; set; } = new();

    public List<HekimPerformansDto> HekimPerformanslari { get; set; } = new();

    public List<RandevuDurumDagilimDto> RandevuDurumDagilimlari { get; set; } = new();

    public List<HizmetDagilimDto> HizmetDagilimlari { get; set; } = new();

    public List<AsiDurumRaporDto> AsiDurumlari { get; set; } = new();
}
