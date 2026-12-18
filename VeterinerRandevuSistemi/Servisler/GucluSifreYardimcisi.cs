using System.Security.Cryptography;

namespace VeterinerRandevuSistemi.Servisler;

public static class GucluSifreYardimcisi
{
    public const int EnAzUzunluk = 8;
    public const int EnCokUzunluk = 100;
    public const int VarsayilanUretilenUzunluk = 12;

    private const string BuyukHarfler = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string KucukHarfler = "abcdefghijkmnopqrstuvwxyz";
    private const string Rakamlar = "23456789";
    private const string OzelKarakterler = "!@#$%&*_-+=?";
    private const string TumKarakterler = BuyukHarfler + KucukHarfler + Rakamlar + OzelKarakterler;

    public static ServisSonucu Dogrula(string? sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre))
        {
            return ServisSonucu.Hata("Şifre boş bırakılamaz.");
        }

        if (sifre.Length != sifre.Trim().Length)
        {
            return ServisSonucu.Hata("Şifre başında veya sonunda boşluk bulunamaz.");
        }

        if (sifre.Length < EnAzUzunluk || sifre.Length > EnCokUzunluk)
        {
            return ServisSonucu.Hata(
                $"Şifre en az {EnAzUzunluk}, en fazla {EnCokUzunluk} karakter olmalıdır.");
        }

        bool buyukVar = false;
        bool kucukVar = false;
        bool rakamVar = false;
        bool ozelVar = false;

        foreach (char karakter in sifre)
        {
            if (char.IsControl(karakter))
            {
                return ServisSonucu.Hata("Şifre geçersiz kontrol karakteri içeremez.");
            }

            if (char.IsUpper(karakter))
            {
                buyukVar = true;
            }
            else if (char.IsLower(karakter))
            {
                kucukVar = true;
            }
            else if (char.IsDigit(karakter))
            {
                rakamVar = true;
            }
            else if (!char.IsWhiteSpace(karakter))
            {
                ozelVar = true;
            }
        }

        if (!buyukVar)
        {
            return ServisSonucu.Hata("Şifre en az 1 büyük harf içermelidir.");
        }

        if (!kucukVar)
        {
            return ServisSonucu.Hata("Şifre en az 1 küçük harf içermelidir.");
        }

        if (!rakamVar)
        {
            return ServisSonucu.Hata("Şifre en az 1 rakam içermelidir.");
        }

        if (!ozelVar)
        {
            return ServisSonucu.Hata("Şifre en az 1 özel karakter (!@#$%&*_-+=?) içermelidir.");
        }

        return ServisSonucu.Basari();
    }

    public static string RastgeleGucluSifreUret(int uzunluk = VarsayilanUretilenUzunluk)
    {
        int hedefUzunluk = uzunluk < EnAzUzunluk
            ? EnAzUzunluk
            : (uzunluk > EnCokUzunluk ? EnCokUzunluk : uzunluk);

        char[] karakterler = new char[hedefUzunluk];

        // Her karakter grubundan en az birer karakter garanti edilerek Identity ve guclu sifre kurallari karsilanir.
        karakterler[0] = RastgeleKarakterSec(BuyukHarfler);
        karakterler[1] = RastgeleKarakterSec(KucukHarfler);
        karakterler[2] = RastgeleKarakterSec(Rakamlar);
        karakterler[3] = RastgeleKarakterSec(OzelKarakterler);

        for (int i = 4; i < hedefUzunluk; i++)
        {
            karakterler[i] = RastgeleKarakterSec(TumKarakterler);
        }

        // Ilk dort karakterin sirasi tahmin edilebilir kalmasin diye kriptografik karistirma uygulanir.
        for (int i = hedefUzunluk - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (karakterler[i], karakterler[j]) = (karakterler[j], karakterler[i]);
        }

        return new string(karakterler);
    }

    private static char RastgeleKarakterSec(string kaynak)
    {
        int indeks = RandomNumberGenerator.GetInt32(kaynak.Length);
        return kaynak[indeks];
    }
}
