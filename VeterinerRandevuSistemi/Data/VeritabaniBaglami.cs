using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Data;

public class VeritabaniBaglami : IdentityDbContext<UygulamaKullanicisi>
{
    public VeritabaniBaglami(DbContextOptions<VeritabaniBaglami> secenekler)
        : base(secenekler)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();

    public DbSet<VeterinerHekim> VeterinerHekimler => Set<VeterinerHekim>();

    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();

    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();

    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder modelOlusturucu)
    {
        ArgumentNullException.ThrowIfNull(modelOlusturucu);
        base.OnModelCreating(modelOlusturucu);

        modelOlusturucu.Entity<UygulamaKullanicisi>(varlik =>
        {
            varlik.Property(k => k.AdSoyad).HasMaxLength(120);
        });

        modelOlusturucu.Entity<Klinik>(varlik =>
        {
            varlik.Property(k => k.Ad).IsRequired().HasMaxLength(150);
            varlik.Property(k => k.Adres).HasMaxLength(300);
            varlik.Property(k => k.Telefon).HasMaxLength(20);
            varlik.Property(k => k.CalismaSaatiModu)
                .IsRequired()
                .HasMaxLength(30)
                .HasDefaultValue(Klinik.ModStandart);
            varlik.Property(k => k.AcilisSaati).HasColumnType("time");
            varlik.Property(k => k.KapanisSaati).HasColumnType("time");
        });

        modelOlusturucu.Entity<Hizmet>(varlik =>
        {
            varlik.Property(h => h.Ad).IsRequired().HasMaxLength(120);
            varlik.Property(h => h.Aciklama).HasMaxLength(500);
            varlik.Property(h => h.Ucret).HasPrecision(10, 2);

            varlik.HasOne(h => h.Klinik)
                .WithMany(k => k.Hizmetler)
                .HasForeignKey(h => h.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelOlusturucu.Entity<VeterinerHekim>(varlik =>
        {
            varlik.Property(v => v.KullaniciId).HasMaxLength(450);
            varlik.Property(v => v.AdSoyad).IsRequired().HasMaxLength(120);
            varlik.Property(v => v.UzmanlikAlani).IsRequired().HasMaxLength(120);
            varlik.Property(v => v.CalismaBaslangic).HasColumnType("time");
            varlik.Property(v => v.CalismaBitis).HasColumnType("time");

            varlik.HasOne(v => v.Klinik)
                .WithMany(k => k.Hekimler)
                .HasForeignKey(v => v.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);

            varlik.HasIndex(v => v.KullaniciId);
        });

        modelOlusturucu.Entity<EvcilHayvan>(varlik =>
        {
            varlik.Property(e => e.SahipKullaniciId).IsRequired().HasMaxLength(450);
            varlik.Property(e => e.Ad).IsRequired().HasMaxLength(80);
            varlik.Property(e => e.Tur).IsRequired().HasMaxLength(60);
            varlik.Property(e => e.Irk).HasMaxLength(80);
            varlik.Property(e => e.DogumTarihi).HasColumnType("date");
            varlik.Property(e => e.KiloKg).HasPrecision(6, 2);
            varlik.Property(e => e.FotografYolu).HasMaxLength(300);

            varlik.HasIndex(e => e.SahipKullaniciId);
        });

        modelOlusturucu.Entity<AsiKaydi>(varlik =>
        {
            varlik.Property(a => a.AsiAdi).IsRequired().HasMaxLength(120);
            varlik.Property(a => a.YapilmaTarihi).HasColumnType("date");
            varlik.Property(a => a.SonrakiDozTarihi).HasColumnType("date");
            varlik.Property(a => a.Notlar).HasMaxLength(500);

            varlik.HasOne(a => a.EvcilHayvan)
                .WithMany(e => e.AsiKayitlari)
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelOlusturucu.Entity<Randevu>(varlik =>
        {
            varlik.Property(r => r.BaslangicZamani).HasColumnType("datetime");
            varlik.Property(r => r.BitisZamani).HasColumnType("datetime");
            varlik.Property(r => r.Ucret).HasPrecision(10, 2);
            varlik.Property(r => r.Durum).IsRequired().HasMaxLength(30).HasDefaultValue("Bekliyor");
            varlik.Property(r => r.MuayeneNotu).HasMaxLength(1000);
            varlik.Property(r => r.TalepEdilenBaslangicZamani).HasColumnType("datetime");
            varlik.Property(r => r.DegisiklikTalepAciklamasi).HasMaxLength(500);
            varlik.Property(r => r.DegisiklikTalepDurumu).HasMaxLength(30);

            varlik.HasOne(r => r.Klinik)
                .WithMany()
                .HasForeignKey(r => r.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            varlik.HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            varlik.HasOne(r => r.VeterinerHekim)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerHekimId)
                .OnDelete(DeleteBehavior.Restrict);

            varlik.HasOne(r => r.TalepEdilenHizmet)
                .WithMany()
                .HasForeignKey(r => r.TalepEdilenHizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            varlik.HasOne(r => r.TalepEdilenVeterinerHekim)
                .WithMany()
                .HasForeignKey(r => r.TalepEdilenVeterinerHekimId)
                .OnDelete(DeleteBehavior.Restrict);

            varlik.HasOne(r => r.EvcilHayvan)
                .WithMany(e => e.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            varlik.HasIndex(r => new { r.VeterinerHekimId, r.BaslangicZamani });
            varlik.HasIndex(r => r.DegisiklikTalepDurumu);
        });
    }
}
