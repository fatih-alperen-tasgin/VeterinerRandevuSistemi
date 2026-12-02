using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Data;

public static class VeriBaslatici
{
    public const string RolAdmin = "Admin";
    public const string RolVeteriner = "Veteriner";
    public const string RolUye = "Uye";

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
        await OrnekVerileriYukleAsync(baglam, gunlukleyici);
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

    private static async Task OrnekVerileriYukleAsync(VeritabaniBaglami baglam, ILogger gunlukleyici)
    {
        if (await baglam.Klinikler.AnyAsync())
        {
            return;
        }

        Klinik ornekKlinik = new Klinik
        {
            Ad = "Sakarya Pati Veteriner Klinigi",
            Adres = "Kemalpasa Mah. Universite Cad. No:12 Serdivan/Sakarya",
            Telefon = "0264 555 01 01",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(19, 0)
        };

        baglam.Klinikler.Add(ornekKlinik);
        await baglam.SaveChangesAsync();

        List<Hizmet> ornekHizmetler =
        [
            new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 600m, KlinikId = ornekKlinik.Id },
            new Hizmet { Ad = "Karma Asi Uygulamasi", SureDakika = 20, Ucret = 850m, KlinikId = ornekKlinik.Id },
            new Hizmet { Ad = "Dis Temizligi", SureDakika = 45, Ucret = 1500m, KlinikId = ornekKlinik.Id },
            new Hizmet { Ad = "Tiras ve Bakim", SureDakika = 60, Ucret = 950m, KlinikId = ornekKlinik.Id }
        ];

        baglam.Hizmetler.AddRange(ornekHizmetler);

        List<VeterinerHekim> ornekHekimler =
        [
            new VeterinerHekim
            {
                AdSoyad = "Dr. Ahmet Yilmaz",
                UzmanlikAlani = "Kucuk Hayvan ve Dahiliye",
                CalismaBaslangic = new TimeOnly(9, 0),
                CalismaBitis = new TimeOnly(17, 0),
                KlinikId = ornekKlinik.Id
            },
            new VeterinerHekim
            {
                AdSoyad = "Dr. Zeynep Kaya",
                UzmanlikAlani = "Cerrahi ve Dermatoloji",
                CalismaBaslangic = new TimeOnly(10, 0),
                CalismaBitis = new TimeOnly(19, 0),
                KlinikId = ornekKlinik.Id
            }
        ];

        baglam.VeterinerHekimler.AddRange(ornekHekimler);
        await baglam.SaveChangesAsync();

        gunlukleyici.LogInformation("Ornek klinik, hizmet ve veteriner hekim verileri basariyla yuklendi.");
    }
}
