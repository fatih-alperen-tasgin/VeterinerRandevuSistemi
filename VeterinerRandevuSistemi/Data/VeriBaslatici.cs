using System.Text;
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

    private static readonly NormalizeMetinKarsilastirici MetinKarsilastirici = new();
    private static readonly NormalizeIdAdKarsilastirici IdAdKarsilastirici = new();
    private static readonly NormalizeCiftMetinKarsilastirici CiftMetinKarsilastirici = new();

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
        UserManager<UygulamaKullanicisi> kullaniciYoneticisi = hizmetler.GetRequiredService<UserManager<UygulamaKullanicisi>>();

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
        UserManager<UygulamaKullanicisi> kullaniciYoneticisi,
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

        UygulamaKullanicisi? mevcutYonetici = await kullaniciYoneticisi.FindByEmailAsync(yoneticiEposta);
        if (mevcutYonetici == null)
        {
            UygulamaKullanicisi yeniYonetici = new UygulamaKullanicisi
            {
                UserName = yoneticiEposta,
                Email = yoneticiEposta,
                AdSoyad = "Sistem Yöneticisi",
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
        UserManager<UygulamaKullanicisi> kullaniciYoneticisi,
        IConfiguration yapilandirma,
        ILogger gunlukleyici)
    {
        // Yabanci anahtar baglarini korumak icin once mevcut mukerrer kayitlar ustten alta tekillestirilir.
        await MukerrerKayitlariTekillestirAsync(baglam, gunlukleyici);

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

    private static async Task MukerrerKayitlariTekillestirAsync(
        VeritabaniBaglami baglam,
        ILogger gunlukleyici)
    {
        await KlinikleriTekillestirAsync(baglam, gunlukleyici);
        await HizmetleriTekillestirAsync(baglam, gunlukleyici);
        await VeterinerHekimleriTekillestirAsync(baglam, gunlukleyici);
        await EvcilHayvanlariTekillestirAsync(baglam, gunlukleyici);
        await AsiKayitlariniTekillestirAsync(baglam, gunlukleyici);
        await RandevulariTekillestirAsync(baglam, gunlukleyici);
    }

    private static async Task KlinikleriTekillestirAsync(VeritabaniBaglami baglam, ILogger gunlukleyici)
    {
        List<Klinik> klinikler = await baglam.Klinikler.OrderBy(k => k.Id).ToListAsync();
        if (klinikler.Count < 2)
        {
            return;
        }

        List<IGrouping<string, Klinik>> gruplar = klinikler
            .Where(k => !string.IsNullOrWhiteSpace(k.Ad))
            .GroupBy(k => AnahtarNormalizeEt(k.Ad))
            .Where(g => g.Count() > 1)
            .ToList();

        if (gruplar.Count == 0)
        {
            return;
        }

        Dictionary<int, int> klinikYonlendirmeHaritasi = new Dictionary<int, int>();
        List<Klinik> silinecekler = new List<Klinik>();

        foreach (IGrouping<string, Klinik> grup in gruplar)
        {
            Klinik anaKlinik = grup.First();
            foreach (Klinik kopya in grup.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(anaKlinik.Adres) && !string.IsNullOrWhiteSpace(kopya.Adres))
                {
                    anaKlinik.Adres = kopya.Adres;
                }

                if (string.IsNullOrWhiteSpace(anaKlinik.Telefon) && !string.IsNullOrWhiteSpace(kopya.Telefon))
                {
                    anaKlinik.Telefon = kopya.Telefon;
                }

                klinikYonlendirmeHaritasi[kopya.Id] = anaKlinik.Id;
                silinecekler.Add(kopya);
            }
        }

        if (silinecekler.Count == 0)
        {
            return;
        }

        HashSet<int> kopyaKlinikIdleri = klinikYonlendirmeHaritasi.Keys.ToHashSet();

        // Restrict yabanci anahtar hatasini onlemek icin once tum alt kayitlar ana klinige tasinir.
        List<Hizmet> tasinacakHizmetler = await baglam.Hizmetler
            .Where(h => kopyaKlinikIdleri.Contains(h.KlinikId))
            .ToListAsync();
        foreach (Hizmet hizmet in tasinacakHizmetler)
        {
            hizmet.KlinikId = klinikYonlendirmeHaritasi[hizmet.KlinikId];
        }

        List<VeterinerHekim> tasinacakHekimler = await baglam.VeterinerHekimler
            .Where(v => kopyaKlinikIdleri.Contains(v.KlinikId))
            .ToListAsync();
        foreach (VeterinerHekim hekim in tasinacakHekimler)
        {
            hekim.KlinikId = klinikYonlendirmeHaritasi[hekim.KlinikId];
        }

        List<Randevu> tasinacakRandevular = await baglam.Randevular
            .Where(r => kopyaKlinikIdleri.Contains(r.KlinikId))
            .ToListAsync();
        foreach (Randevu randevu in tasinacakRandevular)
        {
            randevu.KlinikId = klinikYonlendirmeHaritasi[randevu.KlinikId];
        }

        await baglam.SaveChangesAsync();

        baglam.Klinikler.RemoveRange(silinecekler);
        await baglam.SaveChangesAsync();

        gunlukleyici.LogInformation("{Adet} mukerrer klinik kaydi tekillestirildi.", silinecekler.Count);
    }

    private static async Task HizmetleriTekillestirAsync(VeritabaniBaglami baglam, ILogger gunlukleyici)
    {
        List<Hizmet> hizmetler = await baglam.Hizmetler.OrderBy(h => h.Id).ToListAsync();
        if (hizmetler.Count < 2)
        {
            return;
        }

        List<IGrouping<(int KlinikId, string AdAnahtari), Hizmet>> gruplar = hizmetler
            .Where(h => h.KlinikId > 0 && !string.IsNullOrWhiteSpace(h.Ad))
            .GroupBy(h => (h.KlinikId, AnahtarNormalizeEt(h.Ad)))
            .Where(g => g.Count() > 1)
            .ToList();

        if (gruplar.Count == 0)
        {
            return;
        }

        Dictionary<int, int> hizmetYonlendirmeHaritasi = new Dictionary<int, int>();
        List<Hizmet> silinecekler = new List<Hizmet>();

        foreach (IGrouping<(int KlinikId, string AdAnahtari), Hizmet> grup in gruplar)
        {
            Hizmet anaHizmet = grup.First();
            foreach (Hizmet kopya in grup.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(anaHizmet.Aciklama) && !string.IsNullOrWhiteSpace(kopya.Aciklama))
                {
                    anaHizmet.Aciklama = kopya.Aciklama;
                }

                hizmetYonlendirmeHaritasi[kopya.Id] = anaHizmet.Id;
                silinecekler.Add(kopya);
            }
        }

        if (silinecekler.Count == 0)
        {
            return;
        }

        HashSet<int> kopyaHizmetIdleri = hizmetYonlendirmeHaritasi.Keys.ToHashSet();

        List<Randevu> tasinacakRandevular = await baglam.Randevular
            .Where(r =>
                kopyaHizmetIdleri.Contains(r.HizmetId) ||
                (r.TalepEdilenHizmetId.HasValue && kopyaHizmetIdleri.Contains(r.TalepEdilenHizmetId.Value)))
            .ToListAsync();

        foreach (Randevu randevu in tasinacakRandevular)
        {
            if (hizmetYonlendirmeHaritasi.TryGetValue(randevu.HizmetId, out int yeniHizmetId))
            {
                randevu.HizmetId = yeniHizmetId;
            }

            if (randevu.TalepEdilenHizmetId.HasValue &&
                hizmetYonlendirmeHaritasi.TryGetValue(randevu.TalepEdilenHizmetId.Value, out int yeniTalepHizmetId))
            {
                randevu.TalepEdilenHizmetId = yeniTalepHizmetId;
            }
        }

        await baglam.SaveChangesAsync();

        baglam.Hizmetler.RemoveRange(silinecekler);
        await baglam.SaveChangesAsync();

        gunlukleyici.LogInformation("{Adet} mukerrer hizmet kaydi tekillestirildi.", silinecekler.Count);
    }

    private static async Task VeterinerHekimleriTekillestirAsync(VeritabaniBaglami baglam, ILogger gunlukleyici)
    {
        List<VeterinerHekim> hekimler = await baglam.VeterinerHekimler.OrderBy(v => v.Id).ToListAsync();
        if (hekimler.Count < 2)
        {
            return;
        }

        List<IGrouping<(int KlinikId, string AdAnahtari), VeterinerHekim>> gruplar = hekimler
            .Where(v => v.KlinikId > 0 && !string.IsNullOrWhiteSpace(v.AdSoyad))
            .GroupBy(v => (v.KlinikId, AnahtarNormalizeEt(v.AdSoyad)))
            .Where(g => g.Count() > 1)
            .ToList();

        if (gruplar.Count == 0)
        {
            return;
        }

        Dictionary<int, int> hekimYonlendirmeHaritasi = new Dictionary<int, int>();
        List<VeterinerHekim> silinecekler = new List<VeterinerHekim>();

        foreach (IGrouping<(int KlinikId, string AdAnahtari), VeterinerHekim> grup in gruplar)
        {
            // Kullanici hesabi bagli kayit korunarak oturum/rol iliskisinin kopmasi engellenir.
            List<VeterinerHekim> sirali = grup
                .OrderByDescending(v => !string.IsNullOrWhiteSpace(v.KullaniciId))
                .ThenBy(v => v.Id)
                .ToList();

            VeterinerHekim anaHekim = sirali[0];
            foreach (VeterinerHekim kopya in sirali.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(anaHekim.KullaniciId) && !string.IsNullOrWhiteSpace(kopya.KullaniciId))
                {
                    anaHekim.KullaniciId = kopya.KullaniciId;
                    kopya.KullaniciId = null;
                }

                hekimYonlendirmeHaritasi[kopya.Id] = anaHekim.Id;
                silinecekler.Add(kopya);
            }
        }

        if (silinecekler.Count == 0)
        {
            return;
        }

        HashSet<int> kopyaHekimIdleri = hekimYonlendirmeHaritasi.Keys.ToHashSet();

        List<Randevu> tasinacakRandevular = await baglam.Randevular
            .Where(r =>
                kopyaHekimIdleri.Contains(r.VeterinerHekimId) ||
                (r.TalepEdilenVeterinerHekimId.HasValue && kopyaHekimIdleri.Contains(r.TalepEdilenVeterinerHekimId.Value)))
            .ToListAsync();

        foreach (Randevu randevu in tasinacakRandevular)
        {
            if (hekimYonlendirmeHaritasi.TryGetValue(randevu.VeterinerHekimId, out int yeniHekimId))
            {
                randevu.VeterinerHekimId = yeniHekimId;
            }

            if (randevu.TalepEdilenVeterinerHekimId.HasValue &&
                hekimYonlendirmeHaritasi.TryGetValue(randevu.TalepEdilenVeterinerHekimId.Value, out int yeniTalepHekimId))
            {
                randevu.TalepEdilenVeterinerHekimId = yeniTalepHekimId;
            }
        }

        await baglam.SaveChangesAsync();

        baglam.VeterinerHekimler.RemoveRange(silinecekler);
        await baglam.SaveChangesAsync();

        gunlukleyici.LogInformation("{Adet} mukerrer veteriner hekim kaydi tekillestirildi.", silinecekler.Count);
    }

    private static async Task EvcilHayvanlariTekillestirAsync(VeritabaniBaglami baglam, ILogger gunlukleyici)
    {
        List<EvcilHayvan> hayvanlar = await baglam.EvcilHayvanlar.OrderBy(e => e.Id).ToListAsync();
        if (hayvanlar.Count < 2)
        {
            return;
        }

        List<IGrouping<(string SahipId, string AdAnahtari), EvcilHayvan>> gruplar = hayvanlar
            .Where(e => !string.IsNullOrWhiteSpace(e.SahipKullaniciId) && !string.IsNullOrWhiteSpace(e.Ad))
            .GroupBy(e => (e.SahipKullaniciId.Trim(), AnahtarNormalizeEt(e.Ad)))
            .Where(g => g.Count() > 1)
            .ToList();

        if (gruplar.Count == 0)
        {
            return;
        }

        Dictionary<int, int> hayvanYonlendirmeHaritasi = new Dictionary<int, int>();
        List<EvcilHayvan> silinecekler = new List<EvcilHayvan>();

        foreach (IGrouping<(string SahipId, string AdAnahtari), EvcilHayvan> grup in gruplar)
        {
            EvcilHayvan anaHayvan = grup.First();
            foreach (EvcilHayvan kopya in grup.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(anaHayvan.Irk) && !string.IsNullOrWhiteSpace(kopya.Irk))
                {
                    anaHayvan.Irk = kopya.Irk;
                }

                if (!anaHayvan.DogumTarihi.HasValue && kopya.DogumTarihi.HasValue)
                {
                    anaHayvan.DogumTarihi = kopya.DogumTarihi;
                }

                if (!anaHayvan.KiloKg.HasValue && kopya.KiloKg.HasValue)
                {
                    anaHayvan.KiloKg = kopya.KiloKg;
                }

                if (string.IsNullOrWhiteSpace(anaHayvan.FotografYolu) && !string.IsNullOrWhiteSpace(kopya.FotografYolu))
                {
                    anaHayvan.FotografYolu = kopya.FotografYolu;
                }

                hayvanYonlendirmeHaritasi[kopya.Id] = anaHayvan.Id;
                silinecekler.Add(kopya);
            }
        }

        if (silinecekler.Count == 0)
        {
            return;
        }

        HashSet<int> kopyaHayvanIdleri = hayvanYonlendirmeHaritasi.Keys.ToHashSet();

        // Cascade silme ile alt asi ve randevu verilerinin kaybolmamasi icin once ana hayvana tasinir.
        List<AsiKaydi> tasinacakAsilar = await baglam.AsiKayitlari
            .Where(a => kopyaHayvanIdleri.Contains(a.EvcilHayvanId))
            .ToListAsync();
        foreach (AsiKaydi asi in tasinacakAsilar)
        {
            asi.EvcilHayvanId = hayvanYonlendirmeHaritasi[asi.EvcilHayvanId];
        }

        List<Randevu> tasinacakRandevular = await baglam.Randevular
            .Where(r => kopyaHayvanIdleri.Contains(r.EvcilHayvanId))
            .ToListAsync();
        foreach (Randevu randevu in tasinacakRandevular)
        {
            randevu.EvcilHayvanId = hayvanYonlendirmeHaritasi[randevu.EvcilHayvanId];
        }

        await baglam.SaveChangesAsync();

        baglam.EvcilHayvanlar.RemoveRange(silinecekler);
        await baglam.SaveChangesAsync();

        gunlukleyici.LogInformation("{Adet} mukerrer evcil hayvan kaydi tekillestirildi.", silinecekler.Count);
    }

    private static async Task AsiKayitlariniTekillestirAsync(VeritabaniBaglami baglam, ILogger gunlukleyici)
    {
        List<AsiKaydi> asilar = await baglam.AsiKayitlari.OrderBy(a => a.Id).ToListAsync();
        if (asilar.Count < 2)
        {
            return;
        }

        List<IGrouping<(int EvcilHayvanId, string AsiAnahtari, DateOnly YapilmaTarihi), AsiKaydi>> gruplar = asilar
            .Where(a => a.EvcilHayvanId > 0 && !string.IsNullOrWhiteSpace(a.AsiAdi))
            .GroupBy(a => (a.EvcilHayvanId, AnahtarNormalizeEt(a.AsiAdi), a.YapilmaTarihi))
            .Where(g => g.Count() > 1)
            .ToList();

        if (gruplar.Count == 0)
        {
            return;
        }

        List<AsiKaydi> silinecekler = new List<AsiKaydi>();

        foreach (IGrouping<(int EvcilHayvanId, string AsiAnahtari, DateOnly YapilmaTarihi), AsiKaydi> grup in gruplar)
        {
            List<AsiKaydi> sirali = grup
                .OrderByDescending(a => !string.IsNullOrWhiteSpace(a.Notlar))
                .ThenBy(a => a.Id)
                .ToList();

            AsiKaydi anaAsi = sirali[0];
            foreach (AsiKaydi kopya in sirali.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(anaAsi.Notlar) && !string.IsNullOrWhiteSpace(kopya.Notlar))
                {
                    anaAsi.Notlar = kopya.Notlar;
                }

                if (!anaAsi.SonrakiDozTarihi.HasValue && kopya.SonrakiDozTarihi.HasValue)
                {
                    anaAsi.SonrakiDozTarihi = kopya.SonrakiDozTarihi;
                }

                silinecekler.Add(kopya);
            }
        }

        if (silinecekler.Count == 0)
        {
            return;
        }

        baglam.AsiKayitlari.RemoveRange(silinecekler);
        await baglam.SaveChangesAsync();

        gunlukleyici.LogInformation("{Adet} mukerrer asi kaydi tekillestirildi.", silinecekler.Count);
    }

    private static async Task RandevulariTekillestirAsync(VeritabaniBaglami baglam, ILogger gunlukleyici)
    {
        List<Randevu> randevular = await baglam.Randevular.OrderBy(r => r.Id).ToListAsync();
        if (randevular.Count < 2)
        {
            return;
        }

        List<IGrouping<RandevuTekillestirmeAnahtari, Randevu>> gruplar = randevular
            .GroupBy(r => new RandevuTekillestirmeAnahtari(
                r.EvcilHayvanId,
                r.HizmetId,
                r.VeterinerHekimId,
                r.BaslangicZamani,
                AnahtarNormalizeEt(r.Durum)))
            .Where(g => g.Count() > 1)
            .ToList();

        if (gruplar.Count == 0)
        {
            return;
        }

        List<Randevu> silinecekler = new List<Randevu>();

        foreach (IGrouping<RandevuTekillestirmeAnahtari, Randevu> grup in gruplar)
        {
            // Muayene notu veya degisiklik talebi iceren kayit korunarak tibbi gecmisin kaybolmasi engellenir.
            List<Randevu> sirali = grup
                .OrderByDescending(r =>
                    !string.IsNullOrWhiteSpace(r.MuayeneNotu) ||
                    !string.IsNullOrWhiteSpace(r.DegisiklikTalepDurumu))
                .ThenBy(r => r.Id)
                .ToList();

            Randevu anaRandevu = sirali[0];
            foreach (Randevu kopya in sirali.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(anaRandevu.MuayeneNotu) && !string.IsNullOrWhiteSpace(kopya.MuayeneNotu))
                {
                    anaRandevu.MuayeneNotu = kopya.MuayeneNotu;
                }

                silinecekler.Add(kopya);
            }
        }

        if (silinecekler.Count == 0)
        {
            return;
        }

        baglam.Randevular.RemoveRange(silinecekler);
        await baglam.SaveChangesAsync();

        gunlukleyici.LogInformation("{Adet} mukerrer randevu kaydi tekillestirildi.", silinecekler.Count);
    }

    private static async Task<Dictionary<string, string>> OrnekKullanicilariOlusturAsync(
        UserManager<UygulamaKullanicisi> kullaniciYoneticisi,
        IConfiguration yapilandirma,
        ILogger gunlukleyici)
    {
        Dictionary<string, string> kullaniciKimlikleri = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Kaynak kodda parola bulundurmamak icin ornek sifre yalnizca harici yapilandirmadan okunur.
        string? hamOrnekSifre = yapilandirma["OrnekKullanicilar:Sifre"];
        string? gecerliOrnekHekimSifresi = null;

        if (!string.IsNullOrWhiteSpace(hamOrnekSifre))
        {
            ServisSonucu sifreKontrol = GucluSifreYardimcisi.Dogrula(hamOrnekSifre);
            if (sifreKontrol.Basarili)
            {
                gecerliOrnekHekimSifresi = hamOrnekSifre;
            }
            else
            {
                // Guclu sifre kuralini saglamayan yapilandirma degeri sessizce reddedilir ve loga sifre yazilmaz.
                gunlukleyici.LogWarning(
                    "OrnekKullanicilar:Sifre yapilandirmasi guclu sifre kuralini karsilamadigi icin uygulanmadi.");
            }
        }

        OrnekKullaniciTanimi[] tanimlar =
        [
            new("dr.ahmet.yilmaz@ornek.test", RolVeteriner, "Dr. Ahmet Yılmaz"),
            new("dr.zeynep.kaya@ornek.test", RolVeteriner, "Dr. Zeynep Kaya"),
            new("dr.mehmet.demir@ornek.test", RolVeteriner, "Dr. Mehmet Demir"),
            new("dr.elif.arslan@ornek.test", RolVeteriner, "Dr. Elif Arslan"),
            new("dr.can.ozturk@ornek.test", RolVeteriner, "Dr. Can Öztürk"),
            new("dr.selin.celik@ornek.test", RolVeteriner, "Dr. Selin Çelik"),
            new("ayse.yilmaz@ornek.test", RolUye, "Ayşe Yılmaz"),
            new("burak.karahan@ornek.test", RolUye, "Burak Karahan"),
            new("merve.aksoy@ornek.test", RolUye, "Merve Aksoy")
        ];

        foreach (OrnekKullaniciTanimi tanim in tanimlar)
        {
            string eposta = tanim.Eposta.Trim();
            if (string.IsNullOrWhiteSpace(eposta) || string.IsNullOrWhiteSpace(tanim.Rol))
            {
                continue;
            }

            bool ornekEpostaMi = eposta.EndsWith("@ornek.test", StringComparison.OrdinalIgnoreCase);
            bool ornekHekimMi = string.Equals(tanim.Rol, RolVeteriner, StringComparison.Ordinal) && ornekEpostaMi;

            UygulamaKullanicisi? kullanici = await kullaniciYoneticisi.FindByEmailAsync(eposta);
            if (kullanici == null)
            {
                kullanici = new UygulamaKullanicisi
                {
                    UserName = eposta,
                    Email = eposta,
                    AdSoyad = tanim.AdSoyad,
                    EmailConfirmed = true
                };

                IdentityResult olusturmaSonucu = ornekHekimMi && !string.IsNullOrWhiteSpace(gecerliOrnekHekimSifresi)
                    ? await kullaniciYoneticisi.CreateAsync(kullanici, gecerliOrnekHekimSifresi)
                    : await kullaniciYoneticisi.CreateAsync(kullanici);

                if (!olusturmaSonucu.Succeeded)
                {
                    string hatalar = string.Join("; ", olusturmaSonucu.Errors.Select(h => h.Description));
                    gunlukleyici.LogError("Ornek kullanici '{Eposta}' olusturulamadi: {Hatalar}", eposta, hatalar);
                    continue;
                }
            }
            else
            {
                // Yalnizca AdSoyad alani bos olan bilinen @ornek.test hesaplari doldurulur; kullanici hesaplarina dokunulmaz.
                if (ornekEpostaMi &&
                    string.IsNullOrWhiteSpace(kullanici.AdSoyad) &&
                    !string.IsNullOrWhiteSpace(tanim.AdSoyad))
                {
                    kullanici.AdSoyad = tanim.AdSoyad;
                    IdentityResult guncellemeSonucu = await kullaniciYoneticisi.UpdateAsync(kullanici);
                    if (!guncellemeSonucu.Succeeded)
                    {
                        string hatalar = string.Join("; ", guncellemeSonucu.Errors.Select(h => h.Description));
                        gunlukleyici.LogWarning("Ornek kullanici '{Eposta}' icin AdSoyad guncellenemedi: {Hatalar}", eposta, hatalar);
                    }
                }

                if (ornekHekimMi &&
                    !string.IsNullOrWhiteSpace(gecerliOrnekHekimSifresi) &&
                    string.IsNullOrWhiteSpace(kullanici.PasswordHash) &&
                    !await kullaniciYoneticisi.HasPasswordAsync(kullanici))
                {
                    // Yalnizca PasswordHash alani bos olan @ornek.test hekim hesaplarina atanir; mevcut sifreler korunur.
                    IdentityResult sifreSonucu = await kullaniciYoneticisi.AddPasswordAsync(kullanici, gecerliOrnekHekimSifresi);
                    if (!sifreSonucu.Succeeded)
                    {
                        string hatalar = string.Join("; ", sifreSonucu.Errors.Select(h => h.Description));
                        gunlukleyici.LogWarning("Ornek hekim '{Eposta}' icin sifre tanimlanamadi: {Hatalar}", eposta, hatalar);
                    }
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
        Dictionary<string, Klinik> klinikSozlugu = new Dictionary<string, Klinik>(MetinKarsilastirici);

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
                "Sakarya Pati Veteriner Kliniği",
                "Kemalpaşa Mah. Üniversite Cad. No:12 Serdivan/Sakarya",
                "0264 555 01 01",
                new TimeOnly(9, 0),
                new TimeOnly(19, 0)),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Cumhuriyet Mah. Çark Cad. No:48 Adapazarı/Sakarya",
                "0264 555 01 02",
                new TimeOnly(8, 30),
                new TimeOnly(18, 30)),
            new(
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Bağlar Mah. Sakarya Cad. No:75 Erenler/Sakarya",
                "0264 555 01 03",
                new TimeOnly(9, 0),
                new TimeOnly(20, 0))
        ];

        List<Klinik> eklenecekler = new List<Klinik>();
        bool guncellemeVar = false;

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

            if (klinikSozlugu.TryGetValue(ad, out Klinik? mevcutKlinik))
            {
                // Onceki surumden kalan ASCII yazimli klinik bilgileri yeni kayit acmadan dogal Turkceye hizalanir.
                if (!string.Equals(mevcutKlinik.Ad, ad, StringComparison.Ordinal) ||
                    !string.Equals(mevcutKlinik.Adres, adres, StringComparison.Ordinal))
                {
                    mevcutKlinik.Ad = ad;
                    mevcutKlinik.Adres = adres;
                    guncellemeVar = true;
                }

                continue;
            }

            Klinik yeniKlinik = new Klinik
            {
                Ad = ad,
                Adres = adres,
                Telefon = telefon,
                CalismaSaatiModu = Klinik.ModStandart,
                AcilisSaati = tanim.AcilisSaati,
                KapanisSaati = tanim.KapanisSaati
            };

            eklenecekler.Add(yeniKlinik);
            klinikSozlugu[ad] = yeniKlinik;
        }

        if (eklenecekler.Count > 0)
        {
            baglam.Klinikler.AddRange(eklenecekler);
        }

        if (eklenecekler.Count > 0 || guncellemeVar)
        {
            await baglam.SaveChangesAsync();
            if (eklenecekler.Count > 0)
            {
                gunlukleyici.LogInformation("{Adet} ornek klinik kaydi yuklendi.", eklenecekler.Count);
            }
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
            new Dictionary<(int KlinikId, string HizmetAdi), Hizmet>(IdAdKarsilastirici);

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
                "Sakarya Pati Veteriner Kliniği",
                "Genel Muayene",
                "Genel fiziksel muayene, ateş ölçümü ve kalp-akciğer dinleme kontrolü.",
                30,
                600m),
            new(
                "Sakarya Pati Veteriner Kliniği",
                "Karma Aşı Uygulaması",
                "Kedi ve köpekler için yıllık karma aşı uygulaması ve aşı karnesi kaydı.",
                20,
                850m),
            new(
                "Sakarya Pati Veteriner Kliniği",
                "Diş Temizliği",
                "Ultrasonik diş taşı temizliği, diş eti kontrolü ve ağız bakımı.",
                45,
                1500m),
            new(
                "Sakarya Pati Veteriner Kliniği",
                "Tıraş ve Bakım",
                "Hijyenik tüy bakımı, tırnak kesimi ve kulak temizliği.",
                60,
                950m),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Kuduz Aşısı Uygulaması",
                "Yasal zorunlu kuduz aşısı uygulaması ve sonraki doz takibi.",
                20,
                700m),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Kısırlaştırma Danışmanlığı",
                "Operasyon öncesi klinik değerlendirme, kan tahlili ve süreç bilgilendirmesi.",
                30,
                500m),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Diş Taşı Temizliği",
                "Anestezi değerlendirmeli diş taşı temizliği ve periodontal kontrol.",
                45,
                1600m),
            new(
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Detaylı Kontrol Muayenesi",
                "İç-dış parazit kontrolü, kilo takibi ve genel sağlık değerlendirmesi.",
                30,
                650m),
            new(
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Tırnak ve Tüy Bakımı",
                "Tırnak kesimi, tarama, banyo ve cilt bariyeri bakımı.",
                45,
                800m),
            new(
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Yavru Karma ve Kuduz Aşı Paketi",
                "Yavru evcil hayvanlar için ön muayeneli karma ve kuduz aşısı uygulaması.",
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
                if (!string.Equals(mevcutHizmet.Ad, ad, StringComparison.Ordinal) ||
                    !string.Equals(mevcutHizmet.Aciklama, aciklama, StringComparison.Ordinal))
                {
                    mevcutHizmet.Ad = ad;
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
            if (eklenecekler.Count > 0)
            {
                gunlukleyici.LogInformation("{Adet} ornek hizmet kaydi eklendi.", eklenecekler.Count);
            }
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
            new Dictionary<(int KlinikId, string AdSoyad), VeterinerHekim>(IdAdKarsilastirici);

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
                "Sakarya Pati Veteriner Kliniği",
                "Dr. Ahmet Yılmaz",
                "dr.ahmet.yilmaz@ornek.test",
                "Küçük Hayvan ve Dahiliye",
                new TimeOnly(9, 0),
                new TimeOnly(17, 0)),
            new(
                "Sakarya Pati Veteriner Kliniği",
                "Dr. Zeynep Kaya",
                "dr.zeynep.kaya@ornek.test",
                "Cerrahi ve Dermatoloji",
                new TimeOnly(10, 0),
                new TimeOnly(19, 0)),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Dr. Mehmet Demir",
                "dr.mehmet.demir@ornek.test",
                "Ağız, Diş Sağlığı ve Cerrahi",
                new TimeOnly(8, 30),
                new TimeOnly(16, 30)),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Dr. Elif Arslan",
                "dr.elif.arslan@ornek.test",
                "Koruyucu Hekimlik ve Aşılama",
                new TimeOnly(10, 30),
                new TimeOnly(18, 30)),
            new(
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Dr. Can Öztürk",
                "dr.can.ozturk@ornek.test",
                "İç Hastalıkları ve Beslenme",
                new TimeOnly(9, 0),
                new TimeOnly(17, 0)),
            new(
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Dr. Selin Çelik",
                "dr.selin.celik@ornek.test",
                "Dermatoloji ve Bakım Danışmanlığı",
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
                // Tekil hekim-kullanici kuralini bozmadan bos KullaniciId tamamlanir ve ad/uzmanlik dogal Turkceye hizalanir.
                if (string.IsNullOrWhiteSpace(mevcutHekim.KullaniciId) &&
                    !string.IsNullOrWhiteSpace(kullaniciId) &&
                    !atanmisKullaniciIdleri.Contains(kullaniciId))
                {
                    mevcutHekim.KullaniciId = kullaniciId;
                    atanmisKullaniciIdleri.Add(kullaniciId);
                    guncellemeVar = true;
                }

                if (!string.Equals(mevcutHekim.AdSoyad, adSoyad, StringComparison.Ordinal) ||
                    !string.Equals(mevcutHekim.UzmanlikAlani, uzmanlik, StringComparison.Ordinal))
                {
                    mevcutHekim.AdSoyad = adSoyad;
                    mevcutHekim.UzmanlikAlani = uzmanlik;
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
            if (eklenecekler.Count > 0)
            {
                gunlukleyici.LogInformation("{Adet} ornek veteriner hekim kaydi eklendi.", eklenecekler.Count);
            }
        }

        return hekimSozlugu;
    }

    private static async Task<Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan>> OrnekEvcilHayvanlariYukleAsync(
        VeritabaniBaglami baglam,
        Dictionary<string, string> kullaniciKimlikleri,
        ILogger gunlukleyici)
    {
        Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan> hayvanSozlugu =
            new Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan>(CiftMetinKarsilastirici);

        if (kullaniciKimlikleri.Count == 0)
        {
            return hayvanSozlugu;
        }

        List<EvcilHayvan> mevcutHayvanlar = await baglam.EvcilHayvanlar.ToListAsync();
        Dictionary<(string SahipId, string HayvanAdi), EvcilHayvan> sahipIdSozlugu =
            new Dictionary<(string SahipId, string HayvanAdi), EvcilHayvan>(CiftMetinKarsilastirici);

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
            new("ayse.yilmaz@ornek.test", "Karabaş", "Köpek", "Golden Retriever", new DateOnly(2021, 3, 10), 28.50m),
            new("ayse.yilmaz@ornek.test", "Boncuk", "Kuş", "Muhabbet Kuşu", new DateOnly(2024, 2, 20), 0.04m),
            new("burak.karahan@ornek.test", "Zeytin", "Kedi", "Tekir", new DateOnly(2023, 8, 5), 3.80m),
            new("burak.karahan@ornek.test", "Paşa", "Köpek", "Alman Kurdu", new DateOnly(2020, 11, 18), 32.40m),
            new("merve.aksoy@ornek.test", "Limon", "Kedi", "Scottish Fold", new DateOnly(2024, 6, 12), 3.10m),
            new("merve.aksoy@ornek.test", "Tarçın", "Köpek", "Cocker Spaniel", new DateOnly(2022, 9, 25), 12.60m)
        ];

        List<EvcilHayvan> eklenecekler = new List<EvcilHayvan>();
        bool guncellemeVar = false;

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
                if (!string.Equals(mevcut.Ad, ad, StringComparison.Ordinal) ||
                    !string.Equals(mevcut.Tur, tur, StringComparison.Ordinal) ||
                    !string.Equals(mevcut.Irk, irk, StringComparison.Ordinal))
                {
                    mevcut.Ad = ad;
                    mevcut.Tur = tur;
                    mevcut.Irk = irk;
                    guncellemeVar = true;
                }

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
        }

        if (eklenecekler.Count > 0 || guncellemeVar)
        {
            await baglam.SaveChangesAsync();
            if (eklenecekler.Count > 0)
            {
                gunlukleyici.LogInformation("{Adet} ornek evcil hayvan kaydi yuklendi.", eklenecekler.Count);
            }
        }

        return hayvanSozlugu;
    }

    private static async Task OrnekAsiKayitlariniYukleAsync(
        VeritabaniBaglami baglam,
        Dictionary<(string SahipEposta, string HayvanAdi), EvcilHayvan> hayvanlar,
        ILogger gunlukleyici)
    {
        List<AsiKaydi> mevcutAsilar = await baglam.AsiKayitlari.ToListAsync();

        // Tarihler bugune gore goreli uretildiginden sonraki gunlerde kopya olusmamasi icin anahtar (HayvanId, NormalizeAsiAdi) secilir.
        Dictionary<(int EvcilHayvanId, string AsiAdi), AsiKaydi> mevcutSozluk =
            new Dictionary<(int EvcilHayvanId, string AsiAdi), AsiKaydi>(IdAdKarsilastirici);

        foreach (AsiKaydi mevcut in mevcutAsilar)
        {
            string temizAd = mevcut.AsiAdi.Trim();
            if (mevcut.EvcilHayvanId > 0 && !string.IsNullOrWhiteSpace(temizAd))
            {
                mevcutSozluk.TryAdd((mevcut.EvcilHayvanId, temizAd), mevcut);
            }
        }

        DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);

        OrnekAsiTanimi[] tanimlar =
        [
            new(
                "ayse.yilmaz@ornek.test",
                "Karabaş",
                "Kuduz Aşısı",
                bugun.AddDays(-380),
                bugun.AddDays(-15),
                "Yıllık hatırlatma dozu gecikti; en kısa sürede uygulanmalı."),
            new(
                "burak.karahan@ornek.test",
                "Paşa",
                "Karma Aşı (DHPPi)",
                bugun.AddDays(-372),
                bugun.AddDays(-7),
                "Yıllık pekiştirme dozu süresi geçti."),
            new(
                "ayse.yilmaz@ornek.test",
                "Pamuk",
                "Karma Aşı (FVRCP)",
                bugun.AddDays(-355),
                bugun.AddDays(10),
                "Yıllık karma aşı tekrar zamanı yaklaşıyor."),
            new(
                "burak.karahan@ornek.test",
                "Zeytin",
                "Kuduz Aşısı",
                bugun.AddDays(-345),
                bugun.AddDays(20),
                "Kuduz aşısı yıllık pekiştirme randevusu planlanabilir."),
            new(
                "merve.aksoy@ornek.test",
                "Tarçın",
                "Bronchine Aşısı",
                bugun.AddDays(-175),
                bugun.AddDays(5),
                "Altıncı ay solunum yolu koruyucu aşısı yaklaşıyor."),
            new(
                "ayse.yilmaz@ornek.test",
                "Pamuk",
                "Kuduz Aşısı",
                bugun.AddDays(-60),
                bugun.AddDays(305),
                "Sorunsuz uygulandı, gözlemde yan etki görülmedi."),
            new(
                "merve.aksoy@ornek.test",
                "Limon",
                "Yavru Karma Aşı (1. Doz)",
                bugun.AddDays(-90),
                bugun.AddDays(275),
                "Yavru aşı takvimi normal seyrinde ilerliyor."),
            new(
                "ayse.yilmaz@ornek.test",
                "Karabaş",
                "İç-Dış Parazit Uygulaması",
                bugun.AddDays(-12),
                null,
                "Mevsimsel parazit uygulaması tamamlandı.")
        ];

        List<AsiKaydi> eklenecekler = new List<AsiKaydi>();
        bool guncellemeVar = false;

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
            if (mevcutSozluk.TryGetValue(anahtar, out AsiKaydi? mevcutAsi))
            {
                if (!string.Equals(mevcutAsi.AsiAdi, asiAdi, StringComparison.Ordinal) ||
                    !string.Equals(mevcutAsi.Notlar, notlar, StringComparison.Ordinal))
                {
                    mevcutAsi.AsiAdi = asiAdi;
                    mevcutAsi.Notlar = notlar;
                    guncellemeVar = true;
                }

                continue;
            }

            AsiKaydi yeniAsi = new AsiKaydi
            {
                EvcilHayvanId = hayvan.Id,
                AsiAdi = asiAdi,
                YapilmaTarihi = tanim.YapilmaTarihi,
                SonrakiDozTarihi = tanim.SonrakiDozTarihi,
                Notlar = notlar
            };

            eklenecekler.Add(yeniAsi);
            mevcutSozluk[anahtar] = yeniAsi;
        }

        if (eklenecekler.Count > 0)
        {
            baglam.AsiKayitlari.AddRange(eklenecekler);
        }

        if (eklenecekler.Count > 0 || guncellemeVar)
        {
            await baglam.SaveChangesAsync();
            if (eklenecekler.Count > 0)
            {
                gunlukleyici.LogInformation("{Adet} ornek asi kaydi yuklendi.", eklenecekler.Count);
            }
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
        List<Randevu> mevcutRandevular = await baglam.Randevular.ToListAsync();

        // Tarih bugune gore kaydigindan sonraki gunlerde tekrar seed edilirken kopya uretilmez.
        Dictionary<RandevuAnahtari, Randevu> mevcutSozluk = new Dictionary<RandevuAnahtari, Randevu>();
        List<Randevu> aktifRandevular = new List<Randevu>();

        foreach (Randevu mevcut in mevcutRandevular)
        {
            RandevuAnahtari anahtar = new RandevuAnahtari(
                mevcut.EvcilHayvanId,
                mevcut.HizmetId,
                mevcut.VeterinerHekimId,
                AnahtarNormalizeEt(mevcut.Durum));

            mevcutSozluk.TryAdd(anahtar, mevcut);

            if (RandevuAktifMi(mevcut.Durum))
            {
                aktifRandevular.Add(mevcut);
            }
        }

        DateTime bugun = DateTime.Today;

        OrnekRandevuTanimi[] tanimlar =
        [
            new(
                "Sakarya Pati Veteriner Kliniği",
                "Genel Muayene",
                "Dr. Ahmet Yılmaz",
                "ayse.yilmaz@ornek.test",
                "Pamuk",
                bugun.AddDays(-14).AddHours(10),
                RandevuServisi.DurumTamamlandi,
                "Genel durum iyi, ateş 38.4 C, kalp ve akciğer sesleri normal. 6 ay sonra rutin kontrol önerildi.",
                null,
                null,
                null,
                null,
                null),
            new(
                "Sakarya Pati Veteriner Kliniği",
                "Diş Temizliği",
                "Dr. Zeynep Kaya",
                "ayse.yilmaz@ornek.test",
                "Karabaş",
                bugun.AddDays(-10).AddHours(11),
                RandevuServisi.DurumTamamlandi,
                "Ultrasonik diş taşı temizliği tamamlandı, diş eti iltihabı görülmedi. 48 saat yumuşak mama önerildi.",
                null,
                null,
                null,
                null,
                null),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Kuduz Aşısı Uygulaması",
                "Dr. Mehmet Demir",
                "burak.karahan@ornek.test",
                "Paşa",
                bugun.AddDays(-6).AddHours(9).AddMinutes(30),
                RandevuServisi.DurumTamamlandi,
                "Aşı öncesi muayene normal. Kuduz aşısı uygulandı, gözlem süresinde reaksiyon gelişmedi.",
                null,
                null,
                null,
                null,
                null),
            new(
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Detaylı Kontrol Muayenesi",
                "Dr. Can Öztürk",
                "merve.aksoy@ornek.test",
                "Limon",
                bugun.AddDays(-3).AddHours(14),
                RandevuServisi.DurumTamamlandi,
                "Kilo gelişimi yaşına uygun, tüy yapısı sağlıklı. Mevsimsel iç parazit koruması yenilendi.",
                null,
                null,
                null,
                null,
                null),
            new(
                "Sakarya Pati Veteriner Kliniği",
                "Karma Aşı Uygulaması",
                "Dr. Ahmet Yılmaz",
                "ayse.yilmaz@ornek.test",
                "Karabaş",
                bugun.AddHours(10).AddMinutes(30),
                RandevuServisi.DurumOnaylandi,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Kısırlaştırma Danışmanlığı",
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
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Tırnak ve Tüy Bakımı",
                "Dr. Selin Çelik",
                "merve.aksoy@ornek.test",
                "Tarçın",
                bugun.AddHours(15),
                RandevuServisi.DurumOnaylandi,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Sakarya Pati Veteriner Kliniği",
                "Tıraş ve Bakım",
                "Dr. Zeynep Kaya",
                "ayse.yilmaz@ornek.test",
                "Pamuk",
                bugun.AddDays(2).AddHours(11),
                RandevuServisi.DurumOnaylandi,
                null,
                "Tıraş ve Bakım",
                "Dr. Zeynep Kaya",
                bugun.AddDays(3).AddHours(14),
                "İş toplantısı nedeniyle randevunun ertesi gün 14:00 saatine alınmasını rica ediyorum.",
                RandevuServisi.TalepDurumBekliyor),
            new(
                "Adapazarı Dostlar Veteriner Kliniği",
                "Diş Taşı Temizliği",
                "Dr. Mehmet Demir",
                "burak.karahan@ornek.test",
                "Paşa",
                bugun.AddDays(3).AddHours(10),
                RandevuServisi.DurumBekliyor,
                null,
                null,
                null,
                null,
                null,
                null),
            new(
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Yavru Karma ve Kuduz Aşı Paketi",
                "Dr. Can Öztürk",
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
                "Erenler Yeşil Pati Veteriner Kliniği",
                "Detaylı Kontrol Muayenesi",
                "Dr. Selin Çelik",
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
                "Adapazarı Dostlar Veteriner Kliniği",
                "Kuduz Aşısı Uygulaması",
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
        bool guncellemeVar = false;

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

            string? muayeneNotu = string.IsNullOrWhiteSpace(tanim.MuayeneNotu) ? null : tanim.MuayeneNotu.Trim();
            if (muayeneNotu != null && muayeneNotu.Length > RandevuMuayeneNotuEnCokUzunluk)
            {
                gunlukleyici.LogWarning("Muayene notu sinirini asan ornek randevu atlandi: {HayvanAdi}", hayvan.Ad);
                continue;
            }

            RandevuAnahtari anahtar = new RandevuAnahtari(
                hayvan.Id,
                hizmet.Id,
                hekim.Id,
                AnahtarNormalizeEt(tanim.Durum));

            if (mevcutSozluk.TryGetValue(anahtar, out Randevu? mevcutRandevu))
            {
                if (muayeneNotu != null &&
                    !string.Equals(mevcutRandevu.MuayeneNotu, muayeneNotu, StringComparison.Ordinal))
                {
                    mevcutRandevu.MuayeneNotu = muayeneNotu;
                    guncellemeVar = true;
                }

                if (!string.IsNullOrWhiteSpace(tanim.DegisiklikTalepAciklamasi) &&
                    mevcutRandevu.DegisiklikTalepDurumu == RandevuServisi.TalepDurumBekliyor &&
                    !string.Equals(
                        mevcutRandevu.DegisiklikTalepAciklamasi,
                        tanim.DegisiklikTalepAciklamasi,
                        StringComparison.Ordinal))
                {
                    mevcutRandevu.DegisiklikTalepAciklamasi = tanim.DegisiklikTalepAciklamasi;
                    guncellemeVar = true;
                }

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
            mevcutSozluk[anahtar] = yeniRandevu;

            if (RandevuAktifMi(yeniRandevu.Durum))
            {
                aktifRandevular.Add(yeniRandevu);
            }
        }

        if (eklenecekler.Count > 0)
        {
            baglam.Randevular.AddRange(eklenecekler);
        }

        if (eklenecekler.Count > 0 || guncellemeVar)
        {
            await baglam.SaveChangesAsync();
            if (eklenecekler.Count > 0)
            {
                gunlukleyici.LogInformation("{Adet} ornek randevu kaydi yuklendi.", eklenecekler.Count);
            }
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

    private static string AnahtarNormalizeEt(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return string.Empty;
        }

        StringBuilder olusturucu = new StringBuilder(metin.Length);
        bool oncekiBosluk = true;

        foreach (char hamKarakter in metin.Trim())
        {
            if (char.IsWhiteSpace(hamKarakter))
            {
                if (!oncekiBosluk)
                {
                    olusturucu.Append(' ');
                    oncekiBosluk = true;
                }

                continue;
            }

            char donusen = hamKarakter switch
            {
                'İ' or 'I' or 'ı' or 'i' => 'i',
                'Ş' or 'ş' => 's',
                'Ç' or 'ç' => 'c',
                'Ğ' or 'ğ' => 'g',
                'Ü' or 'ü' => 'u',
                'Ö' or 'ö' => 'o',
                _ => char.ToLowerInvariant(hamKarakter)
            };

            olusturucu.Append(donusen);
            oncekiBosluk = false;
        }

        return olusturucu.ToString();
    }

    private sealed record OrnekKullaniciTanimi(string Eposta, string Rol, string AdSoyad);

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
        string DurumAnahtari);

    private readonly record struct RandevuTekillestirmeAnahtari(
        int EvcilHayvanId,
        int HizmetId,
        int VeterinerHekimId,
        DateTime BaslangicZamani,
        string DurumAnahtari);

    private sealed class NormalizeMetinKarsilastirici : IEqualityComparer<string>
    {
        public bool Equals(string? x, string? y)
        {
            return string.Equals(AnahtarNormalizeEt(x), AnahtarNormalizeEt(y), StringComparison.Ordinal);
        }

        public int GetHashCode(string obj)
        {
            return StringComparer.Ordinal.GetHashCode(AnahtarNormalizeEt(obj));
        }
    }

    private sealed class NormalizeIdAdKarsilastirici : IEqualityComparer<(int Id, string Ad)>
    {
        public bool Equals((int Id, string Ad) x, (int Id, string Ad) y)
        {
            return x.Id == y.Id &&
                   string.Equals(AnahtarNormalizeEt(x.Ad), AnahtarNormalizeEt(y.Ad), StringComparison.Ordinal);
        }

        public int GetHashCode((int Id, string Ad) obj)
        {
            return HashCode.Combine(obj.Id, StringComparer.Ordinal.GetHashCode(AnahtarNormalizeEt(obj.Ad)));
        }
    }

    private sealed class NormalizeCiftMetinKarsilastirici : IEqualityComparer<(string Birinci, string Ikinci)>
    {
        public bool Equals((string Birinci, string Ikinci) x, (string Birinci, string Ikinci) y)
        {
            return string.Equals(AnahtarNormalizeEt(x.Birinci), AnahtarNormalizeEt(y.Birinci), StringComparison.Ordinal) &&
                   string.Equals(AnahtarNormalizeEt(x.Ikinci), AnahtarNormalizeEt(y.Ikinci), StringComparison.Ordinal);
        }

        public int GetHashCode((string Birinci, string Ikinci) obj)
        {
            return HashCode.Combine(
                StringComparer.Ordinal.GetHashCode(AnahtarNormalizeEt(obj.Birinci)),
                StringComparer.Ordinal.GetHashCode(AnahtarNormalizeEt(obj.Ikinci)));
        }
    }
}
