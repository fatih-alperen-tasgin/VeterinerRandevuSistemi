using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

namespace VeterinerRandevuSistemi.Data;

public static class VeriBaslatici
{
    public const string RolAdmin = "Admin";
    public const string RolVeteriner = "Veteriner";
    public const string RolUye = "Uye";

    private const int KlinikAdEnCokUzunluk = 150;
    private const int KlinikAdresEnCokUzunluk = 300;
    private const int KlinikTelefonEnCokUzunluk = 20;
    private const int HizmetAdEnCokUzunluk = 120;
    private const int HizmetAciklamaEnCokUzunluk = 500;
    private const int HizmetSureEnAzDakika = 1;
    private const int HizmetSureEnCokDakika = 480;
    private const decimal UcretEnCokDeger = 1000000m;
    private const int HekimAdSoyadEnCokUzunluk = 120;
    private const int HekimUzmanlikEnCokUzunluk = 120;
    private const int HayvanAdEnCokUzunluk = 80;
    private const int HayvanTurEnCokUzunluk = 60;
    private const int HayvanIrkEnCokUzunluk = 80;
    private const decimal HayvanKiloEnAzKg = 0.01m;
    private const decimal HayvanKiloEnCokKg = 500m;
    private const int AsiAdEnCokUzunluk = 120;
    private const int AsiNotEnCokUzunluk = 500;
    private const int RandevuMuayeneNotuEnCokUzunluk = 1000;
    private const int RandevuTalepAciklamaEnCokUzunluk = 500;

    public static async Task BaslatAsync(
        IServiceProvider hizmetSaglayici,
        IConfiguration yapilandirma,
        ILogger gunlukleyici)
    {
        ArgumentNullException.ThrowIfNull(hizmetSaglayici);
        ArgumentNullException.ThrowIfNull(yapilandirma);
        ArgumentNullException.ThrowIfNull(gunlukleyici);

        using IServiceScope kapsam = hizmetSaglayici.CreateScope();
        IServiceProvider hizmetler = kapsam.ServiceProvider;

        VeritabaniBaglami baglam = hizmetler.GetRequiredService<VeritabaniBaglami>();
        RoleManager<IdentityRole> rolYoneticisi = hizmetler.GetRequiredService<RoleManager<IdentityRole>>();
        UserManager<IdentityUser> kullaniciYoneticisi = hizmetler.GetRequiredService<UserManager<IdentityUser>>();

        await baglam.Database.MigrateAsync();
        await RolleriOlusturAsync(rolYoneticisi, gunlukleyici);
        await YoneticiHesabiOlusturAsync(kullaniciYoneticisi, yapilandirma, gunlukleyici);
        await OrnekVerileriYukleAsync(baglam, kullaniciYoneticisi, yapilandirma, gunlukleyici);
    }

    private static async Task RolleriOlusturAsync(RoleManager<IdentityRole> rolYoneticisi, ILogger gunlukleyici)
    {
        string[] roller = [RolAdmin, RolVeteriner, RolUye];

        foreach (string rolAdi in roller)
        {
            if (await rolYoneticisi.RoleExistsAsync(rolAdi))
            {
                continue;
            }

            IdentityResult sonuc = await rolYoneticisi.CreateAsync(new IdentityRole(rolAdi));
            if (!sonuc.Succeeded)
            {
                string hatalar = string.Join("; ", sonuc.Errors.Select(h => h.Description));
                gunlukleyici.LogError("'{RolAdi}' rolu olusturulamadi: {Hatalar}", rolAdi, hatalar);
            }
        }
    }

    private static async Task YoneticiHesabiOlusturAsync(
        UserManager<IdentityUser> kullaniciYoneticisi,
        IConfiguration yapilandirma,
        ILogger gunlukleyici)
    {
        string? yoneticiEposta = yapilandirma["BaslangicYonetici:Eposta"]?.Trim();
        string? yoneticiSifre = yapilandirma["BaslangicYonetici:Sifre"];

        if (string.IsNullOrWhiteSpace(yoneticiEposta) || string.IsNullOrWhiteSpace(yoneticiSifre))
        {
            gunlukleyici.LogWarning(
                "Baslangic yonetici bilgileri bulunamadi. " +
                "'BaslangicYonetici:Eposta' ve 'BaslangicYonetici:Sifre' degerlerini " +
                "appsettings.Development.json veya dotnet user-secrets uzerinden tanimlayin.");
            return;
        }

        IdentityUser? mevcutYonetici = await kullaniciYoneticisi.FindByEmailAsync(yoneticiEposta);
        if (mevcutYonetici == null)
        {
            IdentityUser yeniYonetici = new IdentityUser
            {
                UserName = yoneticiEposta,
                Email = yoneticiEposta,
                EmailConfirmed = true
            };

            IdentityResult olusturmaSonucu = await kullaniciYoneticisi.CreateAsync(yeniYonetici, yoneticiSifre);
            if (!olusturmaSonucu.Succeeded)
            {
                string hatalar = string.Join("; ", olusturmaSonucu.Errors.Select(h => h.Description));
                gunlukleyici.LogError("Baslangic yonetici hesabi olusturulamadi: {Hatalar}", hatalar);
                return;
            }

            mevcutYonetici = yeniYonetici;
        }

        if (!await kullaniciYoneticisi.IsInRoleAsync(mevcutYonetici, RolAdmin))
        {
            IdentityResult rolAtamaSonucu = await kullaniciYoneticisi.AddToRoleAsync(mevcutYonetici, RolAdmin);
            if (!rolAtamaSonucu.Succeeded)
            {
                string hatalar = string.Join("; ", rolAtamaSonucu.Errors.Select(h => h.Description));
                gunlukleyici.LogError("Yonetici hesabina Admin rolu atanamadi: {Hatalar}", hatalar);
            }
        }
    }

    private static async Task OrnekVerileriYukleAsync(
        VeritabaniBaglami baglam,
        UserManager<IdentityUser> kullaniciYoneticisi,
        IConfiguration yapilandirma,
        ILogger gunlukleyici)
    {
        // Her katman kendi dogal anahtariyla kontrol edildigi icin kismi veya bos DB'de guvenle tekrar calisir.
        Dictionary<string, string> kullaniciKimlikleri = await OrnekKullanicilariOlusturAsync(
            kullaniciYoneticisi,
            yapilandirma,
            gunlukleyici);

        Dictionary<string, Klinik> klinikler = await OrnekKlinikleriYukleAsync(baglam, gunlukleyici);
        if (klinikler.Count == 0)
        {
            return;
        }

        Dictionary<(int KlinikId, string HizmetAdi), Hizmet> hizmetler = await OrnekHizmetleriYukleAsync(
            baglam,
            klinikler,
            gunlukleyici);

        Dictionary<(int KlinikId, string AdSoyad), VeterinerHekim> hekimler = await OrnekHekimleriYukleAsync(
            baglam,
            klinikler,
            kullaniciKimlikleri,
            gunlukleyici);

        Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan> hayvanlar = await OrnekEvcilHayvanlariYukleAsync(
            baglam,
            kullaniciKimlikleri,
            gunlukleyici);

        if (hayvanlar.Count == 0)
        {
            return;
        }

        await OrnekAsiKayitlariniYukleAsync(baglam, hayvanlar, gunlukleyici);

        if (hizmetler.Count == 0 || hekimler.Count == 0)
        {
            return;
        }

        await OrnekRandevulariYukleAsync(baglam, klinikler, hizmetler, hekimler, hayvanlar, gunlukleyici);
    }

    private static async Task<Dictionary<string, string>> OrnekKullanicilariOlusturAsync(
        UserManager<IdentityUser> kullaniciYoneticisi,
        IConfiguration yapilandirma,
        ILogger gunlukleyici)
    {
        Dictionary<string, string> kullaniciKimlikleri = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Kaynak kodda parola bulundurmamak icin ornek sifre yalnizca harici yapilandirmadan okunur.
        string? ornekSifre = yapilandirma["OrnekKullanicilar:Sifre"];

        OrnekKullaniciTanimi[] tanimlar =
        [
            new("dr.ahmet.yilmaz@ornek.test", RolVeteriner),
            new("dr.zeynep.kaya@ornek.test", RolVeteriner),
            new("dr.mehmet.demir@ornek.test", RolVeteriner),
            new("dr.elif.arslan@ornek.test", RolVeteriner),
            new("dr.can.ozturk@ornek.test", RolVeteriner),
            new("dr.selin.celik@ornek.test", RolVeteriner),
            new("ayse.yilmaz@ornek.test", RolUye),
            new("burak.karahan@ornek.test", RolUye),
            new("merve.aksoy@ornek.test", RolUye)
        ];

        foreach (OrnekKullaniciTanimi tanim in tanimlar)
        {
            string eposta = tanim.Eposta.Trim();
            if (string.IsNullOrWhiteSpace(eposta) || string.IsNullOrWhiteSpace(tanim.Rol))
            {
                continue;
            }

            IdentityUser? kullanici = await kullaniciYoneticisi.FindByEmailAsync(eposta);
            if (kullanici == null)
            {
                kullanici = new IdentityUser
                {
                    UserName = eposta,
                    Email = eposta,
                    EmailConfirmed = true
                };

                IdentityResult olusturmaSonucu = !string.IsNullOrWhiteSpace(ornekSifre)
                    ? await kullaniciYoneticisi.CreateAsync(kullanici, ornekSifre)
                    : await kullaniciYoneticisi.CreateAsync(kullanici);

                if (!olusturmaSonucu.Succeeded)
                {
                    string hatalar = string.Join("; ", olusturmaSonucu.Errors.Select(h => h.Description));
                    gunlukleyici.LogError("Ornek kullanici '{Eposta}' olusturulamadi: {Hatalar}", eposta, hatalar);
                    continue;
                }
            }
            else if (!string.IsNullOrWhiteSpace(ornekSifre) && !await kullaniciYoneticisi.HasPasswordAsync(kullanici))
            {
                // Parolasiz acilmis ornek hesaba sonradan yapilandirma ile sifre saglanirsa mevcut sifreyi ezmeden eklenir.
                IdentityResult sifreSonucu = await kullaniciYoneticisi.AddPasswordAsync(kullanici, ornekSifre);
                if (!sifreSonucu.Succeeded)
                {
                    string hatalar = string.Join("; ", sifreSonucu.Errors.Select(h => h.Description));
                    gunlukleyici.LogWarning("Ornek kullanici '{Eposta}' icin sifre tanimlanamadi: {Hatalar}", eposta, hatalar);
                }
            }

            if (!await kullaniciYoneticisi.IsInRoleAsync(kullanici, tanim.Rol))
            {
                IdentityResult rolSonucu = await kullaniciYoneticisi.AddToRoleAsync(kullanici, tanim.Rol);
                if (!rolSonucu.Succeeded)
                {
                    string hatalar = string.Join("; ", rolSonucu.Errors.Select(h => h.Description));
                    gunlukleyici.LogError(
                        "Ornek kullanici '{Eposta}' icin '{Rol}' rolu atanamadi: {Hatalar}",
                        eposta,
                        tanim.Rol,
                        hatalar);
                }
            }

            kullaniciKimlikleri[eposta] = kullanici.Id;
        }

        return kullaniciKimlikleri;
    }

    private static async Task<Dictionary<string, Klinik>> OrnekKlinikleriYukleAsync(
        VeritabaniBaglami baglam,
        ILogger gunlukleyici)
    {
        List<Klinik> mevcutKlinikler = await baglam.Klinikler.ToListAsync();
        Dictionary<string, Klinik> klinikSozlugu = new Dictionary<string, Klinik>(StringComparer.OrdinalIgnoreCase);

        foreach (Klinik mevcut in mevcutKlinikler)
        {
            string temizAd = mevcut.Ad.Trim();
            if (!string.IsNullOrWhiteSpace(temizAd))
            {
                klinikSozlugu.TryAdd(temizAd, mevcut);
            }
        }

        OrnekKlinikTanimi[] tanimlar =
        [
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Kemalpasa Mah. Universite Cad. No:12 Serdivan/Sakarya",
                "0264 555 01 01",
                new TimeOnly(9, 0),
                new TimeOnly(19, 0)),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Cumhuriyet Mah. Cark Cad. No:48 Adapazari/Sakarya",
                "0264 555 01 02",
                new TimeOnly(8, 30),
                new TimeOnly(18, 30)),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Baglar Mah. Sakarya Cad. No:75 Erenler/Sakarya",
                "0264 555 01 03",
                new TimeOnly(9, 0),
                new TimeOnly(20, 0))
        ];

        List<Klinik> eklenecekler = new List<Klinik>();

        foreach (OrnekKlinikTanimi tanim in tanimlar)
        {
            string ad = tanim.Ad.Trim();
            string adres = tanim.Adres.Trim();
            string telefon = tanim.Telefon.Trim();

            if (string.IsNullOrWhiteSpace(ad) ||
                ad.Length > KlinikAdEnCokUzunluk ||
                adres.Length > KlinikAdresEnCokUzunluk ||
                telefon.Length > KlinikTelefonEnCokUzunluk ||
                tanim.AcilisSaati >= tanim.KapanisSaati)
            {
                gunlukleyici.LogWarning("Gecersiz ornek klinik tanimi atlandi: {KlinikAdi}", tanim.Ad);
                continue;
            }

            if (klinikSozlugu.ContainsKey(ad))
            {
                continue;
            }

            Klinik yeniKlinik = new Klinik
            {
                Ad = ad,
                Adres = adres,
                Telefon = telefon,
                AcilisSaati = tanim.AcilisSaati,
                KapanisSaati = tanim.KapanisSaati
            };

            eklenecekler.Add(yeniKlinik);
            klinikSozlugu[ad] = yeniKlinik;
        }

        if (eklenecekler.Count > 0)
        {
            baglam.Klinikler.AddRange(eklenecekler);
            await baglam.SaveChangesAsync();
            gunlukleyici.LogInformation("{Adet} ornek klinik kaydi yuklendi.", eklenecekler.Count);
        }

        return klinikSozlugu;
    }

    private static async Task<Dictionary<(int KlinikId, string HizmetAdi), Hizmet>> OrnekHizmetleriYukleAsync(
        VeritabaniBaglami baglam,
        Dictionary<string, Klinik> klinikler,
        ILogger gunlukleyici)
    {
        List<Hizmet> mevcutHizmetler = await baglam.Hizmetler.ToListAsync();
        Dictionary<(int KlinikId, string HizmetAdi), Hizmet> hizmetSozlugu =
            new Dictionary<(int KlinikId, string HizmetAdi), Hizmet>(new KlinikAnahtarKarsilastirici());

        foreach (Hizmet mevcut in mevcutHizmetler)
        {
            string temizAd = mevcut.Ad.Trim();
            if (mevcut.KlinikId > 0 && !string.IsNullOrWhiteSpace(temizAd))
            {
                hizmetSozlugu.TryAdd((mevcut.KlinikId, temizAd), mevcut);
            }
        }

        OrnekHizmetTanimi[] tanimlar =
        [
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Genel Muayene",
                "Genel fiziksel muayene, ates olcumu ve kalp-akciger dinleme kontrolu.",
                30,
                600m),
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Karma Asi Uygulamasi",
                "Kedi ve kopekler icin yillik karma asi uygulamasi ve asi karnesi kaydi.",
                20,
                850m),
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Dis Temizligi",
                "Ultrasonik dis tasi temizligi, dis eti kontrolu ve agiz bakimi.",
                45,
                1500m),
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Tiras ve Bakim",
                "Hijyenik tuy bakimi, tirnak kesimi ve kulak temizligi.",
                60,
                950m),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Kuduz Asisi Uygulamasi",
                "Yasal zorunlu kuduz asisi uygulamasi ve sonraki doz takibi.",
                20,
                700m),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Kisirlastirma Danismanligi",
                "Operasyon oncesi klinik degerlendirme, kan tahlili ve surec bilgilendirmesi.",
                30,
                500m),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Dis Tasi Temizligi",
                "Anestezi degerlendirmeli dis tasi temizligi ve periodontal kontrol.",
                45,
                1600m),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Detayli Kontrol Muayenesi",
                "Ic-dis parazit kontrolu, kilo takibi ve genel saglik degerlendirmesi.",
                30,
                650m),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Tirnak ve Tuy Bakimi",
                "Tirnak kesimi, tarama, banyo ve cilt bariyeri bakimi.",
                45,
                800m),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Yavru Karma ve Kuduz Asi Paketi",
                "Yavru evcil hayvanlar icin on muayeneli karma ve kuduz asisi uygulamasi.",
                30,
                1350m)
        ];

        List<Hizmet> eklenecekler = new List<Hizmet>();
        bool guncellemeVar = false;

        foreach (OrnekHizmetTanimi tanim in tanimlar)
        {
            if (!klinikler.TryGetValue(tanim.KlinikAdi, out Klinik? klinik) || klinik.Id <= 0)
            {
                continue;
            }

            string ad = tanim.Ad.Trim();
            string aciklama = tanim.Aciklama.Trim();

            if (string.IsNullOrWhiteSpace(ad) ||
                ad.Length > HizmetAdEnCokUzunluk ||
                aciklama.Length > HizmetAciklamaEnCokUzunluk ||
                tanim.SureDakika < HizmetSureEnAzDakika ||
                tanim.SureDakika > HizmetSureEnCokDakika ||
                tanim.Ucret < 0m ||
                tanim.Ucret > UcretEnCokDeger)
            {
                gunlukleyici.LogWarning("Gecersiz ornek hizmet tanimi atlandi: {HizmetAdi}", tanim.Ad);
                continue;
            }

            (int, string) anahtar = (klinik.Id, ad);
            if (hizmetSozlugu.TryGetValue(anahtar, out Hizmet? mevcutHizmet))
            {
                // Ilk surumde aciklamasiz yuklenen varsayilan hizmetlerin yalnizca bos aciklama alani tamamlanir.
                if (string.IsNullOrWhiteSpace(mevcutHizmet.Aciklama) && !string.IsNullOrWhiteSpace(aciklama))
                {
                    mevcutHizmet.Aciklama = aciklama;
                    guncellemeVar = true;
                }

                continue;
            }

            Hizmet yeniHizmet = new Hizmet
            {
                KlinikId = klinik.Id,
                Ad = ad,
                Aciklama = aciklama,
                SureDakika = tanim.SureDakika,
                Ucret = tanim.Ucret
            };

            eklenecekler.Add(yeniHizmet);
            hizmetSozlugu[anahtar] = yeniHizmet;
        }

        if (eklenecekler.Count > 0)
        {
            baglam.Hizmetler.AddRange(eklenecekler);
        }

        if (eklenecekler.Count > 0 || guncellemeVar)
        {
            await baglam.SaveChangesAsync();
            gunlukleyici.LogInformation("{Adet} ornek hizmet kaydi eklendi.", eklenecekler.Count);
        }

        return hizmetSozlugu;
    }

    private static async Task<Dictionary<(int KlinikId, string AdSoyad), VeterinerHekim>> OrnekHekimleriYukleAsync(
        VeritabaniBaglami baglam,
        Dictionary<string, Klinik> klinikler,
        Dictionary<string, string> kullaniciKimlikleri,
        ILogger gunlukleyici)
    {
        List<VeterinerHekim> mevcutHekimler = await baglam.VeterinerHekimler.ToListAsync();
        Dictionary<(int KlinikId, string AdSoyad), VeterinerHekim> hekimSozlugu =
            new Dictionary<(int KlinikId, string AdSoyad), VeterinerHekim>(new KlinikAnahtarKarsilastirici());

        HashSet<string> atanmisKullaniciIdleri = new HashSet<string>(StringComparer.Ordinal);

        foreach (VeterinerHekim mevcut in mevcutHekimler)
        {
            string temizAd = mevcut.AdSoyad.Trim();
            if (mevcut.KlinikId > 0 && !string.IsNullOrWhiteSpace(temizAd))
            {
                hekimSozlugu.TryAdd((mevcut.KlinikId, temizAd), mevcut);
            }

            if (!string.IsNullOrWhiteSpace(mevcut.KullaniciId))
            {
                atanmisKullaniciIdleri.Add(mevcut.KullaniciId.Trim());
            }
        }

        OrnekHekimTanimi[] tanimlar =
        [
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Dr. Ahmet Yilmaz",
                "dr.ahmet.yilmaz@ornek.test",
                "Kucuk Hayvan ve Dahiliye",
                new TimeOnly(9, 0),
                new TimeOnly(17, 0)),
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Dr. Zeynep Kaya",
                "dr.zeynep.kaya@ornek.test",
                "Cerrahi ve Dermatoloji",
                new TimeOnly(10, 0),
                new TimeOnly(19, 0)),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Dr. Mehmet Demir",
                "dr.mehmet.demir@ornek.test",
                "Agiz, Dis Sagligi ve Cerrahi",
                new TimeOnly(8, 30),
                new TimeOnly(16, 30)),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Dr. Elif Arslan",
                "dr.elif.arslan@ornek.test",
                "Koruyucu Hekimlik ve Asilama",
                new TimeOnly(10, 30),
                new TimeOnly(18, 30)),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Dr. Can Ozturk",
                "dr.can.ozturk@ornek.test",
                "Ic Hastaliklari ve Beslenme",
                new TimeOnly(9, 0),
                new TimeOnly(17, 0)),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Dr. Selin Celik",
                "dr.selin.celik@ornek.test",
                "Dermatoloji ve Bakim Danismanligi",
                new TimeOnly(11, 0),
                new TimeOnly(20, 0))
        ];

        List<VeterinerHekim> eklenecekler = new List<VeterinerHekim>();
        bool guncellemeVar = false;

        foreach (OrnekHekimTanimi tanim in tanimlar)
        {
            if (!klinikler.TryGetValue(tanim.KlinikAdi, out Klinik? klinik) || klinik.Id <= 0)
            {
                continue;
            }

            string adSoyad = tanim.AdSoyad.Trim();
            string uzmanlik = tanim.UzmanlikAlani.Trim();

            // Hekim calisma saatleri bagli oldugu klinigin acilis-kapanis sinirlari disina cikamaz.
            if (string.IsNullOrWhiteSpace(adSoyad) ||
                adSoyad.Length > HekimAdSoyadEnCokUzunluk ||
                string.IsNullOrWhiteSpace(uzmanlik) ||
                uzmanlik.Length > HekimUzmanlikEnCokUzunluk ||
                tanim.CalismaBaslangic >= tanim.CalismaBitis ||
                tanim.CalismaBaslangic < klinik.AcilisSaati ||
                tanim.CalismaBitis > klinik.KapanisSaati)
            {
                gunlukleyici.LogWarning("Gecersiz ornek veteriner hekim tanimi atlandi: {AdSoyad}", tanim.AdSoyad);
                continue;
            }

            kullaniciKimlikleri.TryGetValue(tanim.Eposta, out string? kullaniciId);
            (int, string) anahtar = (klinik.Id, adSoyad);

            if (hekimSozlugu.TryGetValue(anahtar, out VeterinerHekim? mevcutHekim))
            {
                // Tekil hekim-kullanici kuralini bozmadan onceki surumden kalan bos KullaniciId alani tamamlanir.
                if (string.IsNullOrWhiteSpace(mevcutHekim.KullaniciId) &&
                    !string.IsNullOrWhiteSpace(kullaniciId) &&
                    !atanmisKullaniciIdleri.Contains(kullaniciId))
                {
                    mevcutHekim.KullaniciId = kullaniciId;
                    atanmisKullaniciIdleri.Add(kullaniciId);
                    guncellemeVar = true;
                }

                continue;
            }

            string? atanacakKullaniciId = null;
            if (!string.IsNullOrWhiteSpace(kullaniciId) && !atanmisKullaniciIdleri.Contains(kullaniciId))
            {
                atanacakKullaniciId = kullaniciId;
                atanmisKullaniciIdleri.Add(kullaniciId);
            }

            VeterinerHekim yeniHekim = new VeterinerHekim
            {
                KlinikId = klinik.Id,
                KullaniciId = atanacakKullaniciId,
                AdSoyad = adSoyad,
                UzmanlikAlani = uzmanlik,
                CalismaBaslangic = tanim.CalismaBaslangic,
                CalismaBitis = tanim.CalismaBitis
            };

            eklenecekler.Add(yeniHekim);
            hekimSozlugu[anahtar] = yeniHekim;
        }

        if (eklenecekler.Count > 0)
        {
            baglam.VeterinerHekimler.AddRange(eklenecekler);
        }

        if (eklenecekler.Count > 0 || guncellemeVar)
        {
            await baglam.SaveChangesAsync();
            gunlukleyici.LogInformation("{Adet} ornek veteriner hekim kaydi eklendi.", eklenecekler.Count);
        }

        return hekimSozlugu;
    }

    private static async Task<Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan>> OrnekEvcilHayvanlariYukleAsync(
        VeritabaniBaglami baglam,
        Dictionary<string, string> kullaniciKimlikleri,
        ILogger gunlukleyici)
    {
        Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan> hayvanSozlugu =
            new Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan>(new SahipHayvanKarsilastirici());

        if (kullaniciKimlikleri.Count == 0)
        {
            return hayvanSozlugu;
        }

        List<EvcilHayvan> mevcutHayvanlar = await baglam.EvcilHayvanlar.ToListAsync();
        Dictionary<(string SahipId, string HayvanAdi), EvcilHayvan> sahipIdSozlugu =
            new Dictionary<(string SahipId, string HayvanAdi), EvcilHayvan>(new SahipHayvanKarsilastirici());

        foreach (EvcilHayvan mevcut in mevcutHayvanlar)
        {
            string temizAd = mevcut.Ad.Trim();
            if (!string.IsNullOrWhiteSpace(mevcut.SahipKullaniciId) && !string.IsNullOrWhiteSpace(temizAd))
            {
                sahipIdSozlugu.TryAdd((mevcut.SahipKullaniciId.Trim(), temizAd), mevcut);
            }
        }

        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);

        OrnekHayvanTanimi[] tanimlar =
        [
            new("ayse.yilmaz@ornek.test", "Pamuk", "Kedi", "British Shorthair", new DateOnly(2022, 5, 14), 4.20m),
            new("ayse.yilmaz@ornek.test", "Karabas", "Kopek", "Golden Retriever", new DateOnly(2021, 3, 10), 28.50m),
            new("ayse.yilmaz@ornek.test", "Boncuk", "Kus", "Muhabbet Kusu", new DateOnly(2024, 2, 20), 0.04m),
            new("burak.karahan@ornek.test", "Zeytin", "Kedi", "Tekir", new DateOnly(2023, 8, 5), 3.80m),
            new("burak.karahan@ornek.test", "Pasa", "Kopek", "Alman Kurdu", new DateOnly(2020, 11, 18), 32.40m),
            new("merve.aksoy@ornek.test", "Limon", "Kedi", "Scottish Fold", new DateOnly(2024, 6, 12), 3.10m),
            new("merve.aksoy@ornek.test", "Tarcin", "Kopek", "Cocker Spaniel", new DateOnly(2022, 9, 25), 12.60m)
        ];

        List<EvcilHayvan> eklenecekler = new List<EvcilHayvan>();

        foreach (OrnekHayvanTanimi tanim in tanimlar)
        {
            if (!kullaniciKimlikleri.TryGetValue(tanim.SahipEposta, out string? sahipKullaniciId) ||
                string.IsNullOrWhiteSpace(sahipKullaniciId))
            {
                continue;
            }

            string ad = tanim.Ad.Trim();
            string tur = tanim.Tur.Trim();
            string irk = tanim.Irk.Trim();

            if (string.IsNullOrWhiteSpace(ad) ||
                ad.Length > HayvanAdEnCokUzunluk ||
                string.IsNullOrWhiteSpace(tur) ||
                tur.Length > HayvanTurEnCokUzunluk ||
                string.IsNullOrWhiteSpace(irk) ||
                irk.Length > HayvanIrkEnCokUzunluk ||
                tanim.DogumTarihi > bugun ||
                tanim.KiloKg < HayvanKiloEnAzKg ||
                tanim.KiloKg > HayvanKiloEnCokKg)
            {
                gunlukleyici.LogWarning("Gecersiz ornek evcil hayvan tanimi atlandi: {HayvanAdi}", tanim.Ad);
                continue;
            }

            if (sahipIdSozlugu.TryGetValue((sahipKullaniciId, ad), out EvcilHayvan? mevcut))
            {
                hayvanSozlugu[(tanim.SahipEposta, ad)] = mevcut;
                continue;
            }

            EvcilHayvan yeniHayvan = new EvcilHayvan
            {
                SahipKullaniciId = sahipKullaniciId,
                Ad = ad,
                Tur = tur,
                Irk = irk,
                DogumTarihi = tanim.DogumTarihi,
                KiloKg = tanim.KiloKg
            };

            eklenecekler.Add(yeniHayvan);
            sahipIdSozlugu[(sahipKullaniciId, ad)] = yeniHayvan;
            hayvanSozlugu[(tanim.SahipEposta, ad)] = yeniHayvan;
        }

        if (eklenecekler.Count > 0)
        {
            baglam.EvcilHayvanlar.AddRange(eklenecekler);
            await baglam.SaveChangesAsync();
            gunlukleyici.LogInformation("{Adet} ornek evcil hayvan kaydi yuklendi.", eklenecekler.Count);
        }

        return hayvanSozlugu;
    }

    private static async Task OrnekAsiKayitlariniYukleAsync(
        VeritabaniBaglami baglam,
        Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan> hayvanlar,
        ILogger gunlukleyici)
    {
        List<AsiKaydi> mevcutAsilar = await baglam.AsiKayitlari.AsNoTracking().ToListAsync();

        // Tarihler bugune gore goreli uretildiginden sonraki gunlerde kopya olusmamasi icin anahtar (HayvanId, AsiAdi) secilir.
        HashSet<(int EvcilHayvanId, string AsiAdi)> mevcutAnahtarlar =
            new HashSet<(int EvcilHayvanId, string AsiAdi)>(new KlinikAnahtarKarsilastirici());

        foreach (AsiKaydi mevcut in mevcutAsilar)
        {
            string temizAd = mevcut.AsiAdi.Trim();
            if (mevcut.EvcilHayvanId > 0 && !string.IsNullOrWhiteSpace(temizAd))
            {
                mevcutAnahtarlar.Add((mevcut.EvcilHayvanId, temizAd));
            }
        }

        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);

        OrnekAsiTanimi[] tanimlar =
        [
            new(
                "ayse.yilmaz@ornek.test",
                "Karabas",
                "Kuduz Asisi",
                bugun.AddDays(-380),
                bugun.AddDays(-15),
                "Yillik hatirlatma dozu gecikti; en kisa surede uygulanmali."),
            new(
                "burak.karahan@ornek.test",
                "Pasa",
                "Karma Asi (DHPPi)",
                bugun.AddDays(-372),
                bugun.AddDays(-7),
                "Yillik pekistirme dozu suresi gecti."),
            new(
                "ayse.yilmaz@ornek.test",
                "Pamuk",
                "Karma Asi (FVRCP)",
                bugun.AddDays(-355),
                bugun.AddDays(10),
                "Yillik karma asi tekrar zamani yaklasiyor."),
            new(
                "burak.karahan@ornek.test",
                "Zeytin",
                "Kuduz Asisi",
                bugun.AddDays(-345),
                bugun.AddDays(20),
                "Kuduz asisi yillik pekistirme randevusu planlanabilir."),
            new(
                "merve.aksoy@ornek.test",
                "Tarcin",
                "Bronchine Asisi",
                bugun.AddDays(-175),
                bugun.AddDays(5),
                "Altinci ay solunum yolu koruyucu asisi yaklasiyor."),
            new(
                "ayse.yilmaz@ornek.test",
                "Pamuk",
                "Kuduz Asisi",
                bugun.AddDays(-60),
                bugun.AddDays(305),
                "Sorunsuz uygulandi, gozlemde yan etki gorulmedi."),
            new(
                "merve.aksoy@ornek.test",
                "Limon",
                "Yavru Karma Asi (1. Doz)",
                bugun.AddDays(-90),
                bugun.AddDays(275),
                "Yavru asi takvimi normal seyrinde ilerliyor."),
            new(
                "ayse.yilmaz@ornek.test",
                "Karabas",
                "Ic-Dis Parazit Uygulamasi",
                bugun.AddDays(-12),
                null,
                "Mevsimsel parazit uygulamasi tamamlandi.")
        ];

        List<AsiKaydi> eklenecekler = new List<AsiKaydi>();

        foreach (OrnekAsiTanimi tanim in tanimlar)
        {
            if (!hayvanlar.TryGetValue((tanim.SahipEposta, tanim.HayvanAdi), out EvcilHayvan? hayvan) || hayvan.Id <= 0)
            {
                continue;
            }

            string asiAdi = tanim.AsiAdi.Trim();
            string? notlar = string.IsNullOrWhiteSpace(tanim.Notlar) ? null : tanim.Notlar.Trim();

            if (string.IsNullOrWhiteSpace(asiAdi) ||
                asiAdi.Length > AsiAdEnCokUzunluk ||
                (notlar != null && notlar.Length > AsiNotEnCokUzunluk) ||
                tanim.YapilmaTarihi > bugun ||
                (tanim.SonrakiDozTarihi.HasValue && tanim.SonrakiDozTarihi.Value < tanim.YapilmaTarihi))
            {
                gunlukleyici.LogWarning("Gecersiz ornek asi tanimi atlandi: {AsiAdi}", tanim.AsiAdi);
                continue;
            }

            (int, string) anahtar = (hayvan.Id, asiAdi);
            if (mevcutAnahtarlar.Contains(anahtar))
            {
                continue;
            }

            eklenecekler.Add(new AsiKaydi
            {
                EvcilHayvanId = hayvan.Id,
                AsiAdi = asiAdi,
                YapilmaTarihi = tanim.YapilmaTarihi,
                SonrakiDozTarihi = tanim.SonrakiDozTarihi,
                Notlar = notlar
            });

            mevcutAnahtarlar.Add(anahtar);
        }

        if (eklenecekler.Count > 0)
        {
            baglam.AsiKayitlari.AddRange(eklenecekler);
            await baglam.SaveChangesAsync();
            gunlukleyici.LogInformation("{Adet} ornek asi kaydi yuklendi.", eklenecekler.Count);
        }
    }

    private static async Task OrnekRandevulariYukleAsync(
        VeritabaniBaglami baglam,
        Dictionary<string, Klinik> klinikler,
        Dictionary<(int KlinikId, string HizmetAdi), Hizmet> hizmetler,
        Dictionary<(int KlinikId, string AdSoyad), VeterinerHekim> hekimler,
        Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan> hayvanlar,
        ILogger gunlukleyici)
    {
        List<Randevu> mevcutRandevular = await baglam.Randevular.AsNoTracking().ToListAsync();

        // Tarih bugune gore kaydigindan sonraki gunlerde tekrar seed edilirken kopya uretilmez.
        HashSet<RandevuAnahtari> mevcutAnahtarlar = new HashSet<RandevuAnahtari>();
        List<Randevu> aktifRandevular = new List<Randevu>();

        foreach (Randevu mevcut in mevcutRandevular)
        {
            mevcutAnahtarlar.Add(new RandevuAnahtari(
                mevcut.EvcilHayvanId,
                mevcut.HizmetId,
                mevcut.VeterinerHekimId,
                mevcut.Durum));

            if (RandevuAktifMi(mevcut.Durum))
            {
                aktifRandevular.Add(mevcut);
            }
        }

        DateTime bugun = DateTime.Today;

        OrnekRandevuTanimi[] tanimlar =
        [
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Genel Muayene",
                "Dr. Ahmet Yilmaz",
                "ayse.yilmaz@ornek.test",
                "Pamuk",
                bugun.AddDays(-14).AddHours(10),
                RandevuServisi.DurumTamamlandi,
                "Genel durum iyi, ates 38.4 C, kalp ve akciger sesleri normal. 6 ay sonra rutin kontrol onerildi.",
                null,
                null,
                null,
                null,
                null),
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Dis Temizligi",
                "Dr. Zeynep Kaya",
                "ayse.yilmaz@ornek.test",
                "Karabas",
                bugun.AddDays(-10).AddHours(11),
                RandevuServisi.DurumTamamlandi,
                "Ultrasonik dis tasi temizligi tamamlandi, dis eti iltihabi gorulmedi. 48 saat yumusak mama onerildi.",
                null,
                null,
                null,
                null,
                null),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Kuduz Asisi Uygulamasi",
                "Dr. Mehmet Demir",
                "burak.karahan@ornek.test",
                "Pasa",
                bugun.AddDays(-6).AddHours(9).AddMinutes(30),
                RandevuServisi.DurumTamamlandi,
                "Asi oncesi muayene normal. Kuduz asisi uygulandi, gozlem suresinde reaksiyon gelismedi.",
                null,
                null,
                null,
                null,
                null),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Detayli Kontrol Muayenesi",
                "Dr. Can Ozturk",
                "merve.aksoy@ornek.test",
                "Limon",
                bugun.AddDays(-3).AddHours(14),
                RandevuServisi.DurumTamamlandi,
                "Kilo gelisimi yasina uygun, tuy yapisi saglikli. Mevsimsel ic parazit korumasi yenilendi.",
                null,
                null,
                null,
                null,
                null),
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Karma Asi Uygulamasi",
                "Dr. Ahmet Yilmaz",
                "ayse.yilmaz@ornek.test",
                "Karabas",
                bugun.AddHours(10).AddMinutes(30),
                RandevuServisi.DurumOnaylandi,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Kisirlastirma Danismanligi",
                "Dr. Elif Arslan",
                "burak.karahan@ornek.test",
                "Zeytin",
                bugun.AddHours(13).AddMinutes(30),
                RandevuServisi.DurumBekliyor,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Tirnak ve Tuy Bakimi",
                "Dr. Selin Celik",
                "merve.aksoy@ornek.test",
                "Tarcin",
                bugun.AddHours(15),
                RandevuServisi.DurumOnaylandi,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Sakarya Pati Veteriner Klinigi",
                "Tiras ve Bakim",
                "Dr. Zeynep Kaya",
                "ayse.yilmaz@ornek.test",
                "Pamuk",
                bugun.AddDays(2).AddHours(11),
                RandevuServisi.DurumOnaylandi,
                null,
                "Tiras ve Bakim",
                "Dr. Zeynep Kaya",
                bugun.AddDays(3).AddHours(14),
                "Is toplantisi nedeniyle randevunun ertesi gun 14:00 saatine alinmasini rica ediyorum.",
                RandevuServisi.TalepDurumBekliyor),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Dis Tasi Temizligi",
                "Dr. Mehmet Demir",
                "burak.karahan@ornek.test",
                "Pasa",
                bugun.AddDays(3).AddHours(10),
                RandevuServisi.DurumBekliyor,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Yavru Karma ve Kuduz Asi Paketi",
                "Dr. Can Ozturk",
                "merve.aksoy@ornek.test",
                "Limon",
                bugun.AddDays(4).AddHours(11),
                RandevuServisi.DurumBekliyor,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Erenler Yesil Pati Veteriner Klinigi",
                "Detayli Kontrol Muayenesi",
                "Dr. Selin Celik",
                "ayse.yilmaz@ornek.test",
                "Boncuk",
                bugun.AddDays(5).AddHours(15),
                RandevuServisi.DurumIptalEdildi,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Adapazari Dostlar Veteriner Klinigi",
                "Kuduz Asisi Uygulamasi",
                "Dr. Elif Arslan",
                "burak.karahan@ornek.test",
                "Zeytin",
                bugun.AddDays(4).AddHours(14).AddMinutes(30),
                RandevuServisi.DurumReddedildi,
                null,
                null,
                null,
                null,
                null,
                null)
        ];

        List<Randevu> eklenecekler = new List<Randevu>();

        foreach (OrnekRandevuTanimi tanim in tanimlar)
        {
            if (!klinikler.TryGetValue(tanim.KlinikAdi, out Klinik? klinik) || klinik.Id <= 0)
            {
                continue;
            }

            if (!hizmetler.TryGetValue((klinik.Id, tanim.HizmetAdi), out Hizmet? hizmet) ||
                hizmet.Id <= 0 ||
                hizmet.KlinikId != klinik.Id)
            {
                continue;
            }

            if (!hekimler.TryGetValue((klinik.Id, tanim.HekimAdSoyad), out VeterinerHekim? hekim) ||
                hekim.Id <= 0 ||
                hekim.KlinikId != klinik.Id)
            {
                continue;
            }

            if (!hayvanlar.TryGetValue((tanim.SahipEposta, tanim.HayvanAdi), out EvcilHayvan? hayvan) || hayvan.Id <= 0)
            {
                continue;
            }

            RandevuAnahtari anahtar = new RandevuAnahtari(hayvan.Id, hizmet.Id, hekim.Id, tanim.Durum);
            if (mevcutAnahtarlar.Contains(anahtar))
            {
                continue;
            }

            DateTime bitisZamani = tanim.BaslangicZamani.AddMinutes(hizmet.SureDakika);
            if (!SaatAraligiGecerliMi(tanim.BaslangicZamani, bitisZamani, klinik, hekim))
            {
                gunlukleyici.LogWarning(
                    "Calisma saatleri disinda kalan ornek randevu atlandi: {HayvanAdi} / {Baslangic}",
                    hayvan.Ad,
                    tanim.BaslangicZamani);
                continue;
            }

            string? muayeneNotu = string.IsNullOrWhiteSpace(tanim.MuayeneNotu) ? null : tanim.MuayeneNotu.Trim();
            if (muayeneNotu != null && muayeneNotu.Length > RandevuMuayeneNotuEnCokUzunluk)
            {
                gunlukleyici.LogWarning("Muayene notu sinirini asan ornek randevu atlandi: {HayvanAdi}", hayvan.Ad);
                continue;
            }

            // Aktif randevularda hekim bazli saat cakismasi uretmemek icin mevcut ve eklenecek aktif slotlar kontrol edilir.
            if (RandevuServisi.DurumOnaylandi == tanim.Durum ||
                RandevuServisi.DurumBekliyor == tanim.Durum ||
                RandevuServisi.DurumTamamlandi == tanim.Durum)
            {
                bool cakismaVar = aktifRandevular.Any(r =>
                    r.VeterinerHekimId == hekim.Id &&
                    tanim.BaslangicZamani < r.BitisZamani &&
                    bitisZamani > r.BaslangicZamani);

                if (cakismaVar)
                {
                    gunlukleyici.LogWarning(
                        "Hekim takvimiyle cakisan ornek randevu atlandi: {Hekim} / {Baslangic}",
                        hekim.AdSoyad,
                        tanim.BaslangicZamani);
                    continue;
                }
            }

            int? talepHizmetId = null;
            int? talepHekimId = null;
            DateTime? talepBaslangic = null;
            string? talepAciklama = null;
            string? talepDurum = null;

            if (!string.IsNullOrWhiteSpace(tanim.DegisiklikTalepDurumu))
            {
                if (!DegisiklikTalebiGecerliMi(
                        tanim,
                        klinik,
                        hizmetler,
                        hekimler,
                        out talepHizmetId,
                        out talepHekimId,
                        out talepBaslangic,
                        out talepAciklama,
                        out talepDurum))
                {
                    gunlukleyici.LogWarning("Gecersiz degisiklik talebi iceren ornek randevu atlandi: {HayvanAdi}", hayvan.Ad);
                    continue;
                }
            }

            Randevu yeniRandevu = new Randevu
            {
                KlinikId = klinik.Id,
                HizmetId = hizmet.Id,
                VeterinerHekimId = hekim.Id,
                EvcilHayvanId = hayvan.Id,
                BaslangicZamani = tanim.BaslangicZamani,
                BitisZamani = bitisZamani,
                Ucret = hizmet.Ucret,
                Durum = tanim.Durum,
                MuayeneNotu = muayeneNotu,
                TalepEdilenHizmetId = talepHizmetId,
                TalepEdilenVeterinerHekimId = talepHekimId,
                TalepEdilenBaslangicZamani = talepBaslangic,
                DegisiklikTalepAciklamasi = talepAciklama,
                DegisiklikTalepDurumu = talepDurum
            };

            eklenecekler.Add(yeniRandevu);
            mevcutAnahtarlar.Add(anahtar);

            if (RandevuAktifMi(yeniRandevu.Durum))
            {
                aktifRandevular.Add(yeniRandevu);
            }
        }

        if (eklenecekler.Count > 0)
        {
            baglam.Randevular.AddRange(eklenecekler);
            await baglam.SaveChangesAsync();
            gunlukleyici.LogInformation("{Adet} ornek randevu kaydi yuklendi.", eklenecekler.Count);
        }
    }

    private static bool SaatAraligiGecerliMi(
        DateTime baslangicZamani,
        DateTime bitisZamani,
        Klinik klinik,
        VeterinerHekim hekim)
    {
        if (baslangicZamani >= bitisZamani || baslangicZamani.Date != bitisZamani.Date)
        {
            return false;
        }

        TimeOnly baslangicSaati = TimeOnly.FromDateTime(baslangicZamani);
        TimeOnly bitisSaati = TimeOnly.FromDateTime(bitisZamani);

        return baslangicSaati >= klinik.AcilisSaati &&
               bitisSaati <= klinik.KapanisSaati &&
               baslangicSaati >= hekim.CalismaBaslangic &&
               bitisSaati <= hekim.CalismaBitis;
    }

    private static bool DegisiklikTalebiGecerliMi(
        OrnekRandevuTanimi tanim,
        Klinik klinik,
        Dictionary<(int KlinikId, string HizmetAdi), Hizmet> hizmetler,
        Dictionary<(int KlinikId, string AdSoyad), VeterinerHekim> hekimler,
        out int? talepHizmetId,
        out int? talepHekimId,
        out DateTime? talepBaslangic,
        out string? talepAciklama,
        out string? talepDurum)
    {
        talepHizmetId = null;
        talepHekimId = null;
        talepBaslangic = null;
        talepAciklama = null;
        talepDurum = null;

        if (string.IsNullOrWhiteSpace(tanim.TalepHizmetAdi) ||
            string.IsNullOrWhiteSpace(tanim.TalepHekimAdSoyad) ||
            !tanim.TalepBaslangicZamani.HasValue ||
            string.IsNullOrWhiteSpace(tanim.DegisiklikTalepAciklamasi))
        {
            return false;
        }

        string temizAciklama = tanim.DegisiklikTalepAciklamasi.Trim();
        if (temizAciklama.Length < RandevuServisi.TalepAciklamaEnAzUzunluk ||
            temizAciklama.Length > RandevuTalepAciklamaEnCokUzunluk)
        {
            return false;
        }

        if (!hizmetler.TryGetValue((klinik.Id, tanim.TalepHizmetAdi), out Hizmet? talepHizmet) ||
            !hekimler.TryGetValue((klinik.Id, tanim.TalepHekimAdSoyad), out VeterinerHekim? talepHekim))
        {
            return false;
        }

        DateTime talepBitis = tanim.TalepBaslangicZamani.Value.AddMinutes(talepHizmet.SureDakika);
        if (!SaatAraligiGecerliMi(tanim.TalepBaslangicZamani.Value, talepBitis, klinik, talepHekim))
        {
            return false;
        }

        talepHizmetId = talepHizmet.Id;
        talepHekimId = talepHekim.Id;
        talepBaslangic = tanim.TalepBaslangicZamani.Value;
        talepAciklama = temizAciklama;
        talepDurum = tanim.DegisiklikTalepDurumu!.Trim();
        return true;
    }

    private static bool RandevuAktifMi(string durum)
    {
        return !string.Equals(durum, RandevuServisi.DurumReddedildi, StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(durum, RandevuServisi.DurumIptalEdildi, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record OrnekKullaniciTanimi(string Eposta, string Rol);

    private sealed record OrnekKlinikTanimi(
        string Ad,
        string Adres,
        string Telefon,
        TimeOnly AcilisSaati,
        TimeOnly KapanisSaati);

    private sealed record OrnekHizmetTanimi(
        string KlinikAdi,
        string Ad,
        string Aciklama,
        int SureDakika,
        decimal Ucret);

    private sealed record OrnekHekimTanimi(
        string KlinikAdi,
        string AdSoyad,
        string Eposta,
        string UzmanlikAlani,
        TimeOnly CalismaBaslangic,
        TimeOnly CalismaBitis);

    private sealed record OrnekHayvanTanimi(
        string SahipEposta,
        string Ad,
        string Tur,
        string Irk,
        DateOnly DogumTarihi,
        decimal KiloKg);

    private sealed record OrnekAsiTanimi(
        string SahipEposta,
        string HayvanAdi,
        string AsiAdi,
        DateOnly YapilmaTarihi,
        DateOnly? SonrakiDozTarihi,
        string? Notlar);

    private sealed record OrnekRandevuTanimi(
        string KlinikAdi,
        string HizmetAdi,
        string HekimAdSoyad,
        string SahipEposta,
        string HayvanAdi,
        DateTime BaslangicZamani,
        string Durum,
        string? MuayeneNotu,
        string? TalepHizmetAdi,
        string? TalepHekimAdSoyad,
        DateTime? TalepBaslangicZamani,
        string? DegisiklikTalepAciklamasi,
        string? DegisiklikTalepDurumu);

    private readonly record struct RandevuAnahtari(
        int EvcilHayvanId,
        int HizmetId,
        int VeterinerHekimId,
        string Durum);

    private sealed class KlinikAnahtarKarsilastirici : IEqualityComparer<(int Id, string Ad)>
    {
        public bool Equals((int Id, string Ad) x, (int Id, string Ad) y)
        {
            return x.Id == y.Id && string.Equals(x.Ad, y.Ad, StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode((int Id, string Ad) obj)
        {
            return HashCode.Combine(obj.Id, StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Ad));
        }
    }

    private sealed class SahipHayvanKarsilastirici : IEqualityComparer<(string Sahip, string Ad)>
    {
        public bool Equals((string Sahip, string Ad) x, (string Sahip, string Ad) y)
        {
            return string.Equals(x.Sahip, y.Sahip, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(x.Ad, y.Ad, StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode((string Sahip, string Ad) obj)
        {
            return HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Sahip),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Ad));
        }
    }
}
