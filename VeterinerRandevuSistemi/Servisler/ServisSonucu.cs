namespace VeterinerRandevuSistemi.Servisler;

public class ServisSonucu
{
    public bool Basarili { get; protected set; }

    public string Mesaj { get; protected set; } = string.Empty;

    public static ServisSonucu Basari(string mesaj = "")
    {
        return new ServisSonucu
        {
            Basarili = true,
            Mesaj = mesaj
        };
    }

    public static ServisSonucu Hata(string mesaj)
    {
        return new ServisSonucu
        {
            Basarili = false,
            Mesaj = string.IsNullOrWhiteSpace(mesaj) ? "Islem sirasinda bir hata olustu." : mesaj
        };
    }
}

public class ServisSonucu<T> : ServisSonucu
{
    public T? Veri { get; private set; }

    public static ServisSonucu<T> Basari(T veri, string mesaj = "")
    {
        return new ServisSonucu<T>
        {
            Basarili = true,
            Mesaj = mesaj,
            Veri = veri
        };
    }

    public new static ServisSonucu<T> Hata(string mesaj)
    {
        return new ServisSonucu<T>
        {
            Basarili = false,
            Mesaj = string.IsNullOrWhiteSpace(mesaj) ? "Islem sirasinda bir hata olustu." : mesaj
        };
    }
}

public class UygunSaatBilgisi
{
    public int VeterinerHekimId { get; set; }

    public string HekimAdSoyad { get; set; } = string.Empty;

    public string UzmanlikAlani { get; set; } = string.Empty;

    public DateOnly Tarih { get; set; }

    public TimeOnly BaslangicSaati { get; set; }

    public TimeOnly BitisSaati { get; set; }
}
