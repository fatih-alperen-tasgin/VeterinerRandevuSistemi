namespace VeterinerRandevuSistemi.DTO;

public class SayfalamaParametreDto
{
    private const int VarsayilanSayfaBoyutu = 20;
    private const int MaksimumSayfaBoyutu = 100;

    private int _sayfaNo = 1;
    private int _sayfaBoyutu = VarsayilanSayfaBoyutu;

    public int SayfaNo
    {
        get => _sayfaNo;
        set => _sayfaNo = value < 1 ? 1 : value;
    }

    public int SayfaBoyutu
    {
        get => _sayfaBoyutu;
        set => _sayfaBoyutu = value < 1
            ? VarsayilanSayfaBoyutu
            : (value > MaksimumSayfaBoyutu ? MaksimumSayfaBoyutu : value);
    }

    public int AtlanacakKayit => (SayfaNo - 1) * SayfaBoyutu;
}

public class SayfaliSonucDto<T>
{
    public int SayfaNo { get; set; }

    public int SayfaBoyutu { get; set; }

    public int ToplamKayit { get; set; }

    public int ToplamSayfa => SayfaBoyutu <= 0
        ? 0
        : (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu);

    public bool OncekiSayfaVarMi => SayfaNo > 1;

    public bool SonrakiSayfaVarMi => SayfaNo < ToplamSayfa;

    public List<T> Ogeler { get; set; } = new();

    public static SayfaliSonucDto<T> Olustur(
        List<T> ogeler,
        int toplamKayit,
        int sayfaNo,
        int sayfaBoyutu)
    {
        return new SayfaliSonucDto<T>
        {
            Ogeler = ogeler ?? new List<T>(),
            ToplamKayit = toplamKayit < 0 ? 0 : toplamKayit,
            SayfaNo = sayfaNo < 1 ? 1 : sayfaNo,
            SayfaBoyutu = sayfaBoyutu < 1 ? 20 : sayfaBoyutu
        };
    }
}
