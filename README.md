# Veteriner Randevu Sistemi

- **Ad Soyad :**  Fatih Alperen Tasgin
- **Öğrenci Numarası :** B241210079
- **Ders Grubu:** 1/B
- **GitHub Bağlantısı:** https://github.com/fatih-alperen-tasgin/VeterinerRandevuSistemi

Veteriner klinikleri, sunulan hizmetler, veteriner hekimler, evcil hayvan profilleri, aşı takvimi ve randevu/muayene süreçlerini rol bazlı yöneten ASP.NET Core MVC tabanlı web uygulaması, REST API ve Model Context Protocol (MCP) sunucusu.

---

## 1. Proje Özeti, Amacı ve Kullanılan Teknolojiler

### Proje Amacı

Sistem, evcil hayvan sahiplerinin (`Uye`), veteriner hekimlerin (`Veteriner`) ve yöneticilerin (`Admin`) tek platform üzerinden aşağıdaki süreçleri yürütmesini sağlar:

- Klinik çalışma saatleri ve hizmet sürelerine uyumlu, çakışmasız randevu planlama
- Evcil hayvan kayıtları ve sonraki doz tarihleriyle aşı takibi
- Onaylı randevular için değişiklik talebi oluşturma, onaylama veya reddetme
- Veteriner hekim/yönetici tarafından randevu durumu ve muayene notu güncelleme
- Raporlama için REST API uçları ve kimlik doğrulamalı MCP sunucusu sunma
- Harici yapay zeka API anahtarı gerektirmeden tarayıcı içinden çalışan yerel Türkçe Asistan (`/Asistan`) sağlama

### Kullanılan Teknolojiler

Doğrudan `VeterinerRandevuSistemi/VeterinerRandevuSistemi.csproj`, `VeterinerRandevuSistemi/Program.cs` ve ön yüz dosyalarında kullanılan bileşenler:

- **Çatı:** .NET 10 (`net10.0`), ASP.NET Core MVC (Razor Views)
- **Veri Erişimi ve ORM:** Entity Framework Core Code First + SQLite (`Microsoft.EntityFrameworkCore.Sqlite` `10.*`, `Microsoft.EntityFrameworkCore.Design` `10.*`)
- **Kimlik ve Yetkilendirme:** ASP.NET Core Identity (`Microsoft.AspNetCore.Identity.EntityFrameworkCore` `10.*`), `UygulamaKullanicisi` (`AdSoyad` ve `PhoneNumber`) ve Cookie tabanlı oturum yönetimi
- **Hesap ve Güvenlik Servisleri:** `GucluSifreYardimcisi` (güçlü parola doğrulama ve rastgele geçici şifre üretimi), `IEpostaGonderici` / `EpostaGondericiServisi` (opsiyonel STARTTLS SMTP + yalnızca geliştirme ortamında `GelistiriciEkran` test modu) ve `IKullaniciGorunenAdServisi` / `KullaniciGorunenAdServisi` (rol bazlı görünen ad çözümleme)
- **REST API:** `[ApiController]` tabanlı JSON uçları (`VeterinerRandevuSistemi/Controllers/Api/`), standart `ApiYanitDto<T>` ve `SayfaliSonucDto<T>` sözleşmeleri
- **MCP Sunucusu:** `ModelContextProtocol.AspNetCore` (`2.4.1`), `/mcp` uç noktasında Streamable HTTP taşıma katmanı (`VeterinerRandevuSistemi.Mcp` `v1.0.0`)
- **Yerel Asistan:** Dış LLM API çağrısı olmadan yalnızca `IMcpSorguServisi` ve `IMcpIslemServisi` üzerinde çalışan Türkçe niyet/komut yönlendirici (`VeterinerRandevuSistemi/Servisler/AsistanServisi.cs`)
- **Ön Yüz:** Bootstrap 5, özelleştirilmiş tema CSS katmanı (`VeterinerRandevuSistemi/wwwroot/css/site.css`, `VeterinerRandevuSistemi/Views/Shared/_Layout.cshtml.css`), Vanilla JavaScript (`VeterinerRandevuSistemi/wwwroot/js/site.js`), özgün inline SVG klinik/pati logosu ve `VeterinerRandevuSistemi/wwwroot/favicon.svg`

---

## 2. Roller, Yetki Politikaları ve Güvenlik Önlemleri

### Sistem Rolleri (`VeterinerRandevuSistemi/Data/VeriBaslatici.cs`)

Uygulama başlangıcında `VeriBaslatici.BaslatAsync` tarafından aşağıdaki 3 Identity rolü oluşturulur:

- **`VeriBaslatici.RolAdmin` (`"Admin"`):** Klinik, hizmet, veteriner hekim, tüm aşı kayıtları, tüm randevular, raporlar ve Yönetici Asistanı üzerinde tam yetkiye sahiptir.
- **`VeriBaslatici.RolVeteriner` (`"Veteriner"`):** Yalnızca kendisine atanan randevuları (`KullaniciId` eşleşmesiyle) görüntüler, durum/muayene notu günceller, değişiklik taleplerini onaylar/reddeder, aşı kayıtlarını REST API üzerinden yönetir, MCP üzerinden listeler ve kendi hekim performans/durum raporlarını görür. `/Asistan` modülüne erişemez.
- **`VeriBaslatici.RolUye` (`"Uye"`):** Kendi evcil hayvanlarını, kendi hayvanlarının aşı kayıtlarını ve randevularını yönetir; onaylı randevular için değişiklik talebi açabilir ve Üye Asistanı üzerinden iki adımlı onayla randevu oluşturabilir.

### MVC Kontrolcü Erişim Matrisi

| Kontrolcü | Rol / Erişim Kuralı | Başlıca İşlemler |
| :--- | :--- | :--- |
| `HomeController` | Anonim erişim açık | `Index`, `Privacy` (6 bölümlü güncel gizlilik politikası), `Error` |
| `HesapController` | `Giris`, `Kayit`, `SifremiUnuttum`, `SifreSifirla`, `YetkisizErisim` `[AllowAnonymous]`; `Profil`, `Cikis` `[Authorize]` | Çerez oturumu açma, `AdSoyad` ile üye kaydı (`RolUye`), iki modlu şifre sıfırlama, kendi `AdSoyad`/`PhoneNumber` profil düzenleme, güvenli çıkış |
| `KlinikController` | `[Authorize(Roles = RolAdmin)]` | Klinik listeleme ve CRUD (`Index`, `Olustur`, `Duzenle`, `Sil`), telefon doğrulaması ve 4 çalışma saati modu |
| `HizmetController` | `[Authorize(Roles = RolAdmin)]` | Hizmet listeleme ve CRUD (`Index`, `Olustur`, `Duzenle`, `Sil`) |
| `VeterinerHekimController` | `[Authorize(Roles = RolAdmin)]` | Hekim listeleme ve CRUD (`Index`, `Olustur`, `Duzenle`, `Sil`), tek seferlik güçlü geçici şifre ile `SifreBelirle` |
| `EvcilHayvanController` | `[Authorize(Roles = RolUye)]` | Üyenin kendi hayvanlarını listelemesi, fotoğraf yükleme ve CRUD (`Liste`, `Olustur`, `Duzenle`, `Sil`) |
| `AsiKaydiController` | `[Authorize(Roles = $"{RolAdmin},{RolUye}")]` | Aşı kayıtlarını listeleme ve CRUD (üye yalnızca kendi hayvanları için) |
| `RandevuController` | Sınıf: `RolAdmin, RolVeteriner, RolUye` | Ortak: `Index` (`RolAdmin` için durum + klinik + hekim çoklu filtre, `RolVeteriner` için yalnızca durum filtresi), `Detay` · `RolUye`: `Olustur`, `Duzenle`, `DegisiklikTalebi`, `KlinikSecenekleriGetir`, `UygunSaatleriGetir` · `RolAdmin, RolVeteriner`: `DurumGuncelle`, `MuayeneNotuGuncelle`, `DegisiklikTalebiOnayla`, `DegisiklikTalebiReddet` · `RolAdmin, RolUye`: `Sil` |
| `AsistanController` | Sınıf: `RolUye, RolAdmin` | Ortak: `Index`, `Sorgula` · `RolUye`: `RandevuOnizle`, `RandevuOnayla` · `RolAdmin`: `RandevuDurumOnizle`, `RandevuDurumOnayla` |

### Yetki Politikaları ve Güvenlik Önlemleri

- **MCP Yetki Politikası (`VeterinerRandevuSistemi/Program.cs`):** `McpYetkiPolitikasi`, kimliği doğrulanmış kullanıcı ve `Admin`, `Veteriner`, `Uye` rollerinden en az birini zorunlu kılar (`app.MapMcp("/mcp").RequireAuthorization("McpYetkiPolitikasi")`).
- **Çerez Olayları (`ConfigureApplicationCookie`):** `/api` ve `/mcp` isteklerinde kimlik doğrulama veya yetki başarısız olduğunda HTML giriş sayfasına yönlendirme yerine standart `401 Unauthorized` ve `403 Forbidden` JSON yanıtı döndürülür; MVC rotalarında `/Hesap/Giris` ve `/Hesap/YetkisizErisim` kullanılır.
- **CSRF / Anti-Forgery Koruması:** Tüm durum değiştiren MVC `POST` aksiyonlarında `[ValidateAntiForgeryToken]` zorunludur.
- **IDOR ve Sahiplik Koruması:** İstemciden kullanıcı kimliği kabul edilmez; kimlik bilgisi yalnızca sunucu oturumundan (`ClaimsPrincipal` / `IMcpKimlikBaglami`) alınır. Evcil hayvan, aşı kaydı ve randevu işlemlerinde sahiplik veya atanmış hekim eşleşmesi doğrulanır (`KayitErisimSonucu<T>`, `McpHataKodu.IdorIhlali`).
- **Tıbbi Kayıt Koruması:** `Uye` rolündeki kullanıcılar `Tamamlandi` durumundaki veya muayene notu girilmiş randevuları güncelleyemez ve silemez; bu kısıt MVC, REST API ve MCP katmanlarının tamamında ortak servis kurallarıyla uygulanır.
- **Doğrulama ve İstek Güvenliği:** `InvalidModelStateResponseFactory`, REST API model doğrulama hatalarını `400 Bad Request` ve `ApiYanitDto<object>` biçiminde döndürür. Razor görünümlerinde ve `VeterinerRandevuSistemi/wwwroot/js/site.js` içinde `innerHTML` kullanılmaz.
- **Harici LLM API Kullanılmaması:** `/Asistan` modülü tamamen yerel kurallarla çalışır; kullanıcı verileri üçüncü taraf yapay zeka servislerine gönderilmez ve dış API anahtarı gerekmez.
- **İki Modlu Şifre Sıfırlama ve Güçlü Parola Kuralı:** `HesapController` `SifremiUnuttum` / `SifreSifirla` akışı ASP.NET Core Identity tek kullanımlık ve süre sınırlı sıfırlama jetonlarıyla çalışır (`GeneratePasswordResetTokenAsync` / `ResetPasswordAsync`). E-postanın kayıtlı olup olmadığını belli etmeyen tek tip bilgilendirme mesajı döndürülür; loglara parola veya sıfırlama jetonu yazılmaz. `Smtp:Host`, `Smtp:Port`, `Smtp:Kullanici` ve `Smtp:Sifre` tanımlıysa STARTTLS destekli SMTP ile gönderim yapılır; bu ayarlar boşsa yalnızca `IsDevelopment()` ortamında `GelistiriciEkran` modu devreye girer ve sıfırlama bağlantısı ekranda tek seferlik test kutusunda gösterilir (üretim ortamında kapalıdır). Yeni şifre sıfırlama ve yönetici/hekim şifre belirleme (`VeterinerHekim/SifreBelirle`) işlemlerinde `GucluSifreYardimcisi` (en az 8 karakter, büyük/küçük harf, rakam ve özel karakter) uygulanır; atanan geçici şifre yalnızca işlem sonucunda bir kez gösterilir.
- **Profil Güvenliği ve Parola Göster / Gizle:** `/Hesap/Profil` aksiyonu dışarıdan kullanıcı kimliği kabul etmez ve `ModelState.Remove(nameof(model.Eposta))` dahil salt okunur e-posta korumasıyla yalnızca oturum açmış kullanıcının `AdSoyad` ve `PhoneNumber` alanlarını günceller. Tüm parola giriş alanları (Giriş, Kayıt, Şifre Sıfırla ve Veteriner Hekim oluştur/düzenle/şifre belirle ekranlarında toplam 11 alan) `site.js` destekli `Göster / Gizle` düğmesiyle donatılmıştır; form gönderimi (`submit`), sıfırlama (`reset`), `vrs-sifre-gizle` ve `pageshow` olaylarında alanlar otomatik olarak tekrar `password` tipine döner.
- **Yapılandırma Gizliliği ve Parola Notu:** Başlangıç yönetici bilgileri kaynak koda yazılmaz; yalnızca `BaslangicYonetici:Eposta` ve `BaslangicYonetici:Sifre` yapılandırma anahtarlarından okunur. Örnek `@ornek.test` hekim hesaplarına başlangıç şifresi atanması gerekiyorsa isteğe bağlı `OrnekKullanicilar:Sifre` anahtarı kullanılır ve yalnızca `PasswordHash` alanı boş olan hesaplara uygulanır. `VeterinerRandevuSistemi/Program.cs` içinde temel kayıt/test akışı için Identity parola ayarı esnek bırakılmış olup şifre sıfırlama ve hekim şifre belirleme akışları `GucluSifreYardimcisi` ile güçlü parola kuralını zorunlu kılar.

---

## 3. Mimari, Katmanlar ve Klasör Yapısı

Uygulamada iş kuralları MVC kontrolcüleri, REST API kontrolcüleri ve MCP araçları arasında çoğaltılmaz; tüm kurallar `VeterinerRandevuSistemi/Servisler/` katmanındaki ortak `Scoped` servisler üzerinden yürütülür. Kontrolcü ve MCP katmanları `VeritabaniBaglami`'na doğrudan erişmez.

### Klasör Yapısı

```text
.
├── .gitignore
├── LICENSE
├── README.md
└── VeterinerRandevuSistemi/
    ├── Controllers/              # MVC kontrolcüleri (Hesap, Home, Asistan ve CRUD modülleri)
    │   └── Api/                  # REST API kontrolcüleri (TemelApiController + 7 API kontrolcüsü)
    ├── Data/                     # VeritabaniBaglami (EF Core IdentityDbContext) ve VeriBaslatici
    ├── DTO/                      # API/MCP giriş-çıkış DTO'ları, SayfaliSonucDto, RaporDto, Yanıt zarfları
    ├── docs/                     # README ekran görüntüleri (ekranlar/)
    ├── Mcp/                      # MCP sunucu araç sınıfları (McpOkumaAraclari, McpYazmaAraclari)
    ├── Migrations/               # EF Core Code First migrasyonları (5 migrasyon + ModelSnapshot)
    ├── Models/                   # 6 temel alan varlığı, UygulamaKullanicisi ve ErrorViewModel
    ├── Properties/               # launchSettings.json geliştirme profilleri
    ├── Servisler/                # Ortak iş kuralı servisleri, RaporApiServisi, MCP, Asistan, E-posta ve Görünen Ad servisleri
    ├── ViewModels/               # MVC ekranları ve formlar için ViewModel sınıfları
    ├── Views/                    # Razor görünümleri, rol bazlı _Layout.cshtml ve _Layout.cshtml.css
    ├── wwwroot/                  # Statik varlıklar (favicon.svg, css/site.css, js/site.js, lib/, uploads/)
    ├── Program.cs                # DI kayıtları, Identity, Cookie JSON olayları, API ve /mcp yapılandırması
    ├── appsettings.json          # Varsayılan SQLite bağlantı dizesi ve günlükleme ayarları
    └── VeterinerRandevuSistemi.csproj
```

### Veri Modeli Özeti (`VeterinerRandevuSistemi/Models/` & `VeterinerRandevuSistemi/Data/VeritabaniBaglami.cs`)

- **`UygulamaKullanicisi` (`IdentityUser`):** `AdSoyad` (en fazla 120 karakter, opsiyonel) ve mevcut `PhoneNumber` alanı ile kullanıcı görünen ad ve profil bilgilerini tutar.
- **`Klinik`:** `Id`, `Ad` (150), `Adres` (300), `Telefon` (20 — yalnızca rakam, boşluk, `+`, `-`, `(`, `)` ve en az 10 rakam doğrulaması), `CalismaSaatiModu` (`Standart`, `YediYirmiDort`, `HaftaIci`, `PazarKapali`), `AcilisSaati`, `KapanisSaati`. Alt `Hizmetler` ve `Hekimler` için `Cascade` silme uygulanır.
- **`Hizmet`:** `Id`, `KlinikId`, `Ad` (120), `Aciklama` (500), `SureDakika`, `Ucret` (`decimal(10,2)`).
- **`VeterinerHekim`:** `Id`, `KlinikId`, `KullaniciId` (indeksli), `AdSoyad` (120), `UzmanlikAlani` (120), `CalismaBaslangic`, `CalismaBitis`.
- **`EvcilHayvan`:** `Id`, `SahipKullaniciId` (zorunlu, indeksli), `Ad` (80), `Tur` (60), `Irk` (80), `DogumTarihi`, `KiloKg` (`decimal(6,2)`), `FotografYolu` (300). Bağlı `AsiKayitlari` ve `Randevular` için `Cascade` silme uygulanır.
- **`AsiKaydi`:** `Id`, `EvcilHayvanId`, `AsiAdi` (120), `YapilmaTarihi`, `SonrakiDozTarihi`, `Notlar` (500).
- **`Randevu`:** `Id`, `KlinikId`, `HizmetId`, `VeterinerHekimId`, `EvcilHayvanId`, `BaslangicZamani`, `BitisZamani`, `Ucret` (`decimal(10,2)`), `Durum` (varsayılan `"Bekliyor"` — geçerli sabitler: `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`), `MuayeneNotu` (1000) ve değişiklik talebi alanları (`TalepEdilenHizmetId`, `TalepEdilenVeterinerHekimId`, `TalepEdilenBaslangicZamani`, `DegisiklikTalepAciklamasi`, `DegisiklikTalepDurumu`). Klinik, hizmet ve hekim ilişkileri `Restrict` silme davranışına sahiptir; `(VeterinerHekimId, BaslangicZamani)` ve `DegisiklikTalepDurumu` alanlarında indeks bulunur.
- **Migrasyonlar (`VeterinerRandevuSistemi/Migrations/`):** `20261201170126_IlkKurulum`, `20261202191010_HekimKullaniciIliskisi`, `20261206215736_RandevuDegisiklikTalebi`, `20261218165737_KlinikCalismaSaatiModu`, `20261218192225_KullaniciAdSoyadEklendi`.

### Veritabanı ER Diyagramı

```mermaid
erDiagram
    UygulamaKullanicisi ||--o{ EvcilHayvan : "sahip olur (SahipKullaniciId)"
    UygulamaKullanicisi ||--o{ VeterinerHekim : "eslesir (KullaniciId)"
    Klinik ||--o{ Hizmet : "sunar (Cascade)"
    Klinik ||--o{ VeterinerHekim : "barindirir (Cascade)"
    Klinik ||--o{ Randevu : "ev sahipligi (Restrict)"
    Hizmet ||--o{ Randevu : "secilir (Restrict)"
    VeterinerHekim ||--o{ Randevu : "atanir (Restrict)"
    EvcilHayvan ||--o{ AsiKaydi : "icerir (Cascade)"
    EvcilHayvan ||--o{ Randevu : "alir (Cascade)"

    UygulamaKullanicisi {
        string Id PK
        string Email
        string AdSoyad
        string PhoneNumber
    }
    Klinik {
        int Id PK
        string Ad
        string Telefon
        string CalismaSaatiModu
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }
    VeterinerHekim {
        int Id PK
        int KlinikId FK
        string KullaniciId FK
        string AdSoyad
        string UzmanlikAlani
        time CalismaBaslangic
        time CalismaBitis
    }
    EvcilHayvan {
        int Id PK
        string SahipKullaniciId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal KiloKg
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int KlinikId FK
        int HizmetId FK
        int VeterinerHekimId FK
        int EvcilHayvanId FK
        datetime BaslangicZamani
        datetime BitisZamani
        decimal Ucret
        string Durum
        string DegisiklikTalepDurumu
    }
```

> **İlişki notu:** `VeterinerHekim.KullaniciId` ve `EvcilHayvan.SahipKullaniciId` sütunları `AspNetUsers` ile veritabanı FK kısıtı olmadan indeksli mantıksal ilişki olarak tutulur; `Randevu.TalepEdilenHizmetId` ve `Randevu.TalepEdilenVeterinerHekimId` alanları ise `Restrict` FK olarak tanımlıdır.

---

## 4. REST API Uçları ve MCP Araçları

### REST API Uçları (`VeterinerRandevuSistemi/Controllers/Api/`) — Toplam 35 Uç

Tüm API yanıtları `ApiYanitDto<T>` (`BasariliMi`, `Mesaj`, `Hatalar`, `Veri`) zarfında, listeleme uçları ise `SayfaliSonucDto<T>` (`SayfaNo`, `SayfaBoyutu`, `ToplamKayit`, `ToplamSayfa`, `Ogeler`) yapısında döner.

#### Kaynak Uçları (30 Uç)

| Kaynak Kökü | HTTP & Yol | Yetki / Kapsam | Açıklama ve Parametreler |
| :--- | :--- | :--- | :--- |
| `api/klinikler` | `GET /api/klinikler` | Herkese açık | Sayfalı klinik listesi (`SayfaNo`, `SayfaBoyutu`, `arama`) |
| `api/klinikler` | `GET /api/klinikler/{id}` | Herkese açık | Klinik detayı |
| `api/klinikler` | `POST /api/klinikler` | `Admin` | Yeni klinik oluşturma (`KlinikIstekDto`) |
| `api/klinikler` | `PUT /api/klinikler/{id}` | `Admin` | Klinik güncelleme (`KlinikIstekDto`) |
| `api/klinikler` | `DELETE /api/klinikler/{id}` | `Admin` | Klinik silme |
| `api/hizmetler` | `GET /api/hizmetler` | Herkese açık | Sayfalı hizmet listesi (`arama`, `klinikId`) |
| `api/hizmetler` | `GET /api/hizmetler/{id}` | Herkese açık | Hizmet detayı |
| `api/hizmetler` | `POST /api/hizmetler` | `Admin` | Yeni hizmet oluşturma (`HizmetIstekDto`) |
| `api/hizmetler` | `PUT /api/hizmetler/{id}` | `Admin` | Hizmet güncelleme (`HizmetIstekDto`) |
| `api/hizmetler` | `DELETE /api/hizmetler/{id}` | `Admin` | Hizmet silme |
| `api/veteriner-hekimler` | `GET /api/veteriner-hekimler` | Herkese açık | Sayfalı hekim listesi (`klinikId`) |
| `api/veteriner-hekimler` | `GET /api/veteriner-hekimler/{id}` | Herkese açık | Hekim detayı |
| `api/veteriner-hekimler` | `POST /api/veteriner-hekimler` | `Admin` | Yeni hekim oluşturma (`VeterinerHekimIstekDto`) |
| `api/veteriner-hekimler` | `PUT /api/veteriner-hekimler/{id}` | `Admin` | Hekim güncelleme (`VeterinerHekimIstekDto`) |
| `api/veteriner-hekimler` | `DELETE /api/veteriner-hekimler/{id}` | `Admin` | Hekim silme |
| `api/evcil-hayvanlar` | `GET /api/evcil-hayvanlar` | `[Authorize]` | `Admin` tümü; diğer roller kendi kayıtları |
| `api/evcil-hayvanlar` | `GET /api/evcil-hayvanlar/{id}` | `[Authorize]` | Sahiplik/Admin kontrolü ile detay |
| `api/evcil-hayvanlar` | `POST /api/evcil-hayvanlar` | `[Authorize]` | Aktif kullanıcı adına hayvan ekleme (`EvcilHayvanIstekDto`) |
| `api/evcil-hayvanlar` | `PUT /api/evcil-hayvanlar/{id}` | `[Authorize]` | Sahiplik/Admin kontrolü ile güncelleme |
| `api/evcil-hayvanlar` | `DELETE /api/evcil-hayvanlar/{id}` | `[Authorize]` | Sahiplik/Admin kontrolü ile silme |
| `api/asi-kayitlari` | `GET /api/asi-kayitlari` | `[Authorize]` | `Admin/Veteriner` tümü; `Uye` kendi hayvanları (`evcilHayvanId`) |
| `api/asi-kayitlari` | `GET /api/asi-kayitlari/{id}` | `[Authorize]` | Yetki/sahiplik kontrolü ile detay |
| `api/asi-kayitlari` | `POST /api/asi-kayitlari` | `Admin, Veteriner` | Yeni aşı kaydı (`AsiKaydiIstekDto`) |
| `api/asi-kayitlari` | `PUT /api/asi-kayitlari/{id}` | `Admin, Veteriner` | Aşı kaydı güncelleme |
| `api/asi-kayitlari` | `DELETE /api/asi-kayitlari/{id}` | `Admin, Veteriner` | Aşı kaydı silme |
| `api/randevular` | `GET /api/randevular` | `[Authorize]` | Rol kapsamına göre sayfalı randevular (`RaporFiltreDto`) |
| `api/randevular` | `GET /api/randevular/{id}` | `[Authorize]` | Rol/sahiplik kontrolü ile detay |
| `api/randevular` | `POST /api/randevular` | `[Authorize]` | İş/çakışma kurallarıyla randevu oluşturma (`RandevuOlusturIstekDto`) |
| `api/randevular` | `PATCH /api/randevular/{id}/durum` | `[Authorize]` | `Admin/Veteriner` durum günceller; `Uye` yalnızca kendi randevusunu `IptalEdildi` yapabilir |
| `api/randevular` | `DELETE /api/randevular/{id}` | `Admin, Uye` | `Uye` tamamlanmış/muayene notlu kaydı silemez |

#### Raporlama Uçları (`api/rapor` — 5 Uç)

| HTTP & Yol | Yetki / Kapsam | Açıklama |
| :--- | :--- | :--- |
| `GET /api/rapor/klinik-yogunluk` | `Admin, Veteriner` | Klinik bazlı toplam, bekleyen, onaylı ve tamamlanan randevu yoğunluk raporu |
| `GET /api/rapor/hekim-performans` | `Admin, Veteriner` | Hekim performans raporu (`Veteriner` yalnızca kendi verisini sorgulayabilir) |
| `GET /api/rapor/randevu-durum-dagilimi` | `Admin, Veteriner` | Randevu durum dağılımı ve yüzdeleri (`Veteriner` kendi kapsamıyla sınırlıdır) |
| `GET /api/rapor/hizmet-dagilimi` | `Admin, Veteriner` | Hizmet bazlı randevu sayısı ve tahmini toplam gelir dağılımı |
| `GET /api/rapor/asi-durumu` | `[Authorize]` | Yaklaşan/gecikmiş aşı takibi (`yaklasanGunSayisi`, `durum`: `Gecikmis` / `Yaklasan`; `Uye` kendi hayvanlarını görür) |

#### Örnek İstek ve Cevaplar (`curl.exe`)

##### 1. Oturumsuz Erişim (`GET /api/randevular` — `401 Unauthorized`)

```http
GET /api/randevular HTTP/1.1
Host: localhost:7294
```

```text
HTTP/1.1 401 Unauthorized
Content-Type: application/json; charset=utf-8
Server: Kestrel
```

```json
{
  "basariliMi": false,
  "mesaj": "Bu islem icin kimlik dogrulamasi gereklidir.",
  "hatalar": [],
  "veri": null
}
```

##### 2. Sayfalı Liste (`GET /api/klinikler` — `200 OK`)

```http
GET /api/klinikler?sayfaNo=1&sayfaBoyutu=2 HTTP/1.1
Host: localhost:7294
Cookie: .AspNetCore.Identity.Application=<oturum-cerezi>
```

```json
{
  "basariliMi": true,
  "mesaj": "Klinikler basariyla listelendi.",
  "hatalar": [],
  "veri": {
    "sayfaNo": 1,
    "sayfaBoyutu": 2,
    "toplamKayit": 3,
    "toplamSayfa": 2,
    "oncekiSayfaVarMi": false,
    "sonrakiSayfaVarMi": true,
    "ogeler": [
      {
        "id": 2,
        "ad": "Adapazarı Dostlar Veteriner Kliniği",
        "adres": "Cumhuriyet Mah. Çark Cad. No:48 Adapazarı/Sakarya",
        "telefon": "0264 555 01 02",
        "calismaSaatiModu": "Standart",
        "acilisSaati": "08:30:00",
        "kapanisSaati": "18:30:00"
      },
      {
        "id": 3,
        "ad": "Erenler Yeşil Pati Veteriner Kliniği",
        "adres": "Bağlar Mah. Sakarya Cad. No:75 Erenler/Sakarya",
        "telefon": "0264 555 01 03",
        "calismaSaatiModu": "Standart",
        "acilisSaati": "09:00:00",
        "kapanisSaati": "20:00:00"
      }
    ]
  }
}
```

##### 3. Oturumlu Randevu Listesi (`GET /api/randevular` — `200 OK`)

```http
GET /api/randevular HTTP/1.1
Host: localhost:7294
Cookie: .AspNetCore.Identity.Application=<oturum-cerezi>
```

```text
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
Server: Kestrel
```

```json
{
  "basariliMi": true,
  "mesaj": "Randevular basariyla listelendi.",
  "hatalar": [],
  "veri": {
    "sayfaNo": 1,
    "sayfaBoyutu": 20,
    "toplamKayit": 1,
    "toplamSayfa": 1,
    "oncekiSayfaVarMi": false,
    "sonrakiSayfaVarMi": false,
    "ogeler": [
      {
        "id": 1,
        "baslangicZamani": "2026-12-08T09:00:00",
        "bitisZamani": "2026-12-08T09:30:00",
        "durum": "Reddedildi",
        "ucret": 600.0,
        "muayeneNotu": null,
        "klinikId": 1,
        "klinikAdi": "Sakarya Pati Veteriner Kliniği",
        "veterinerHekimId": 1,
        "veterinerHekimAdi": "Dr. Ahmet Yılmaz",
        "hizmetId": 1,
        "hizmetAdi": "Genel Muayene",
        "evcilHayvanId": 1,
        "evcilHayvanAdi": "Böcük",
        "degisiklikTalepDurumu": null
      }
    ]
  }
}
```

##### 4. İş Kuralı Doğrulaması (`POST /api/randevular` — `400 Bad Request`)

```http
POST /api/randevular HTTP/1.1
Host: localhost:7294
Content-Type: application/json
Cookie: .AspNetCore.Identity.Application=<oturum-cerezi>

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerHekimId": 1,
  "randevuTarihi": "2026-01-12T10:00:00"
}
```

```text
HTTP/1.1 400 Bad Request
Content-Type: application/json; charset=utf-8
Server: Kestrel
```

```json
{
  "basariliMi": false,
  "mesaj": "Geçmiş bir tarih veya saate randevu oluşturulamaz.",
  "hatalar": [],
  "veri": null
}
```

---

### MCP Araçları (`/mcp`) — Toplam 14 Araç

MCP uç noktası `McpYetkiPolitikasi` ile korunur; tüm araçlar `McpYanitDto<T>` (`Basarili`, `HataKodu`, `Mesaj`, `Veri`) ve standart `McpHataKodu` (`KIMLIK_EKSIK`, `YETKISIZ_ERISIM`, `IDOR_IHLALI`, `GECERSIZ_GIRDI`, `IS_KURALI_IHLALI`, `KAYIT_BULUNAMADI`, `BEKLENMEYEN_HATA`) döndürür.

#### `McpOkumaAraclari` (10 Araç)

| MCP Araç Adı | C# Metodu | Yetkili Roller ve Kapsam | Açıklama |
| :--- | :--- | :--- | :--- |
| `oturum_bilgisi_getir` | `OturumBilgisiGetir` | `Uye, Veteriner, Admin` | Aktif kullanıcının kimlik, e-posta ve rol listesini döndürür |
| `klinikleri_listele` | `KlinikleriListeleAsync` | `Uye, Veteriner, Admin` | Klinikleri sayfalı listeler (`sayfa`, `sayfaBoyutu`, `arama`) |
| `hizmetleri_listele` | `HizmetleriListeleAsync` | `Uye, Veteriner, Admin` | Hizmetleri sayfalı listeler (`sayfa`, `sayfaBoyutu`, `arama`) |
| `hekimleri_listele` | `HekimleriListeleAsync` | `Uye, Veteriner, Admin` | Veteriner hekimleri sayfalı listeler (`klinikId`, `sayfa`, `sayfaBoyutu`) |
| `evcil_hayvanlari_listele` | `EvcilHayvanlariListeleAsync` | `Uye, Veteriner, Admin` | Kullanıcının yetkisi kapsamındaki evcil hayvanları sayfalı listeler |
| `evcil_hayvan_getir` | `EvcilHayvanGetirAsync` | `Uye, Veteriner, Admin` | Sahiplik/yetki kontrolü ile evcil hayvan detayını getirir |
| `asi_kayitlarini_listele` | `AsiKayitlariniListeleAsync` | `Uye, Veteriner, Admin` | Yetki kapsamındaki aşı kayıtlarını listeler (`evcilHayvanId`) |
| `randevulari_listele` | `RandevulariListeleAsync` | `Uye, Veteriner, Admin` | Rol kapsamındaki randevuları `durum`, `baslangicTarihi`, `bitisTarihi` ile listeler |
| `randevu_getir` | `RandevuGetirAsync` | `Uye, Veteriner, Admin` | Rol ve sahiplik kontrolü ile tek randevu detayını getirir |
| `rapor_ozeti_getir` | `RaporOzetiGetirAsync` | `Admin, Veteriner` | Klinik yoğunluğu, hekim performansı, durum/hizmet dağılımı ve aşı özetini döndürür |

#### `McpYazmaAraclari` (4 Araç)

| MCP Araç Adı | C# Metodu | Yetkili Roller | İş Kuralları ve Kısıtlar |
| :--- | :--- | :--- | :--- |
| `randevu_olustur` | `RandevuOlusturAsync` | `Uye, Admin` | Sahiplik, klinik-hizmet-hekim uyumu, çalışma saati ve çakışma kurallarını uygular |
| `randevu_guncelle` | `RandevuGuncelleAsync` | `Uye, Admin` | Yalnızca `Bekliyor` durumundaki randevunun klinik, hizmet, hekim veya tarihini günceller |
| `randevu_sil` | `RandevuSilAsync` | `Uye, Admin` | `Uye`, tamamlanmış (`Tamamlandi`) veya muayene notu içeren randevuyu silemez |
| `randevu_durum_ve_not_guncelle` | `RandevuDurumVeNotGuncelleAsync` | `Admin, Veteriner` | `Veteriner` yalnızca kendi randevusunu güncelleyebilir; muayene notu en fazla 1000 karakterdir |

![MCP Oturumlu Çağrı ve Klinik Listesi](VeterinerRandevuSistemi/docs/ekranlar/mcp_cagri.png)

---

## 5. Tarayıcı Tabanlı Yerel Asistan (`/Asistan`)

`/Asistan` modülü, harici bir yapay zeka API'sine bağlanmadan yerel anahtar kelime, tarih/saat ve kayıt eşleştirmesiyle kullanıcı komutlarını doğrudan mevcut `IMcpSorguServisi` ve `IMcpIslemServisi` çağrılarına yönlendirir (`VeterinerRandevuSistemi/Servisler/AsistanServisi.cs`). `AsistanController` sınıf düzeyinde yalnızca `RolUye` ve `RolAdmin` rollerine açıktır; `RolVeteriner` ve anonim istekler reddedilir.

### `RolUye` (Üye Asistanı) Akışı

- **9 Hızlı Komut:** `ozet`, `hayvanlar`, `asilar`, `randevular`, `calisma_saatleri`, `klinikler`, `hizmetler`, `hekimler`, `randevu_hazirla`.
- **Serbest Türkçe Soru:** Doğal dildeki sorgudan niyet, tarih (`yyyy-MM-dd` / `dd.MM.yyyy`), saat ve mevcut hayvan/klinik/hizmet/hekim eşleşmelerini çıkarır.
- **Klinik Bazlı Dinamik Süzme:** Randevu hazırlama formunda seçilen kliniğe göre ilgili hizmet ve veteriner hekim seçenekleri istemci tarafında filtrelenir.
- **İki Adımlı Onaylı Randevu Oluşturma:** Doğal dilde randevu istendiğinde veya form gönderildiğinde doğrudan kayıt oluşturulmaz. Önce `[Authorize(Roles = RolUye)]` korumalı `RandevuOnizle` ile sunucu tarafından doğrulanan onay özet kartı üretilir; yalnızca kullanıcı onayladığında `[ValidateAntiForgeryToken]` korumalı `RandevuOnayla` aksiyonu `RandevuOlusturAsync` çağrısını yürütür.

### `RolAdmin` (Yönetici Asistanı) Akışı

- **9 Hızlı Komut:** `rapor_ozeti`, `randevular`, `bekleyen_randevular`, `asilar`, `hayvanlar`, `klinikler`, `hizmetler`, `hekimler`, `randevu_yonet`.
- **Rapor Özeti ve KPI Kartları:** `IMcpSorguServisi.RaporOzetiGetirAsync` üzerinden toplam/bekleyen randevu, klinik/hekim sayısı, tahmini gelir ve yaklaşan/gecikmiş aşı sayıları KPI kartları ve detay tablolarıyla gösterilir.
- **İki Adımlı Onaylı Durum ve Muayene Notu Güncelleme:** Doğal dilde `#id` veya form üzerinden seçilen randevunun yeni durumu (`Bekliyor`, `Onaylandi`, `Tamamlandi`, `Reddedildi`, `IptalEdildi`) ve en fazla `1000` karakterlik muayene notu önce `[Authorize(Roles = RolAdmin)]` korumalı `RandevuDurumOnizle` ile özetlenir; yalnızca kullanıcı onayladığında `RandevuDurumOnayla` aksiyonu `IMcpIslemServisi.RandevuDurumVeNotGuncelleAsync` çağrısını tamamlar.

### Arayüz, Erişilebilirlik ve UX İyileştirmeleri

- **Hızlı Komut Odak Yönetimi:** Üye ve yönetici ekranlarındaki tüm hızlı komutlarda yanıt, rapor özeti (`#asistan-rapor-ozet-alani`), onay kartı (`#asistan-randevu-onay-kart`, `#asistan-durum-onay-kart`) veya form alanına `tabindex="-1"`, `scrollIntoView` ve `focus({ preventScroll: true })` ile yumuşak geçiş yapılır.
- **Erişilebilirlik Standartları:** Yanıt bölgesi `aria-live="polite"`, hızlı komut butonları `aria-pressed`, form alanları `aria-labelledby` ve `aria-describedby` nitelikleriyle tanımlanır; `prefers-reduced-motion: reduce` tercihi dikkate alınır ve sabit üst menü altında kalmayı önlemek için `scroll-margin-top` uygulanır.
- **Rol Bazlı Görünen Ad ve Üst Menü (Navbar):** `KullaniciGorunenAdServisi`, veteriner oturumunda hekim profilindeki `AdSoyad`, diğer rollerde `UygulamaKullanicisi.AdSoyad` değerini önceliklendirir; `AdSoyad` boş eski hesaplarda rol adına düşmeden önce e-posta `@` öncesini `tr-TR` kültürüyle okunabilir ada dönüştürür. `_Layout.cshtml` içinde görünen ad rol etiketiyle aynıysa tekrar yazdırılmaz (`"Üye Üye"` önlenir). Navbar zemini `#0f4c44` koyu tonuna sabitlenmiş, kullanıcı adı bağlantısı (`/Hesap/Profil`) beyaz metinle korunmuş, yüksek kontrastlı rol rozetleri (`Yönetici`: `#fef3c7/#78350f`, `Veteriner`: `#dcfce7/#14532d`, `Üye`: `#e0f2fe/#0c4a6e`) uygulanmış ve eski `+` simgesi özgün inline SVG kalkan/pati logosu ve `wwwroot/favicon.svg` ile değiştirilmiştir.
- **Ana Sayfa ve Boş Liste Durumları:** `Views/Home/Index.cshtml` karşılama kartına masaüstünde görünen sade dekoratif çizgi SVG amblemi ve rol bazlı kısa özet rozetleri eklendi; tüm boş liste ekranlarında (`.vrs-bos-ikon`) yumuşak klinik renk paletiyle SVG ikon ve aksiyon düğmesi kullanılır.
- **Dropdown, Uzmanlık Satırı ve `site.js` `title` Kuralı:** `wwwroot/css/site.css` içinde tüm `.form-select` bileşenleri için ok ikonu çakışmasını önleyen sağ boşluk (`padding-right: 2.5rem`), `min-width: 0` ve `text-overflow: ellipsis` uygulanır. `Randevu/Olustur`, `Randevu/Duzenle` ve `Randevu/DegisiklikTalebi` ekranlarında hekim seçenekleri kısa tutulur ve `data-uzmanlik` özniteliği üzerinden alt satırdaki `#hekimUzmanlikBilgi` alanı `site.js` tarafından canlı güncellenir (`vrs-hekim-guncellendi` olayı). `site.js`, ilk yüklemede sabit `title` taşıyan seçicileri (`data-vrs-sabit-title="true"`) ezmez; diğerlerinde yalnızca gerçek taşma olduğunda (`scrollWidth > clientWidth + 2`) `title` atar, taşma yoksa kaldırır.
- **Parola Göster / Gizle:** Tüm parola giriş alanları (Giriş, Kayıt, Şifre Sıfırla ve Veteriner Hekim oluştur/düzenle/şifre belirle ekranları) `.vrs-sifre-kapsayici` içinde `type="button"` düğmesiyle sarılmıştır; `aria-pressed`, `aria-label` ve `Göster / Gizle` metni dinamik güncellenir ve `submit`, `reset`, `vrs-sifre-gizle` ve `pageshow` olaylarında alanlar güvenle gizlenir.
- **Gizlilik Politikası (`Views/Home/Privacy.cshtml`):** Mevcut iki bölüm korunarak 2 sütunlu ve 6 bölümlü güncel yapıya taşındı: Toplanan ve Saklanan Bilgiler, Yetkilendirme ve Veri Erişimi, Parola ve Hesap Güvenliği, Çerezler ve Oturum Yönetimi, Veri Paylaşımı ve E-posta Gönderimi, Kullanıcı Hakları ve Kayıt Yönetimi (`Son güncelleme: Aralık 2026`).

---

## 6. Ekran Görüntüleri (`Uye` Rolü ile Doğrulama)

Aşağıdaki görseller uygulama üzerinden `Uye` rolüyle (ve MCP çağrısı için oturumlu PowerShell `curl.exe` ile) alınmıştır.

| Ekran | Dosya Yolu | Açıklama |
| :--- | :--- | :--- |
| Ana Sayfa | `VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Ana_sayfa.png` | Oturumlu ana sayfa, koyu yeşil navbar ve `Üye` rozeti |
| Üye Asistanı | `VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Asistan.png` | Hesap özeti, aşı/randevu tabloları ve randevu hazırlama paneli |
| Profil Bilgilerim | `VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Hesap_Profil.png` | Salt okunur e-posta korumalı profil güncelleme formu |
| Şifremi Unuttum | `VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Hesap_SifremiUnuttum.png` | Geliştirme test modu ve tek seferlik sıfırlama bağlantısı |
| Yeni Şifre Belirle | `VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Hesap_SifreSifirla.png` | Güçlü parola kuralı ve `Göster` butonu |
| Gizlilik Politikası | `VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Home_Privacy.png` | 2 sütunlu, 6 bölümlü veri gizliliği ve güvenlik ilkeleri |

<details>
<summary>Ekranları sayfa içinde görmek için açın</summary>

- **Ana Sayfa:** ![Ana Sayfa](VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Ana_sayfa.png)
- **Üye Asistanı:** ![Üye Asistanı](VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Asistan.png)
- **Profil Bilgilerim:** ![Profil Bilgilerim](VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Hesap_Profil.png)
- **Şifremi Unuttum:** ![Şifremi Unuttum](VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Hesap_SifremiUnuttum.png)
- **Yeni Şifre Belirle:** ![Yeni Şifre Belirle](VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Hesap_SifreSifirla.png)
- **Gizlilik Politikası:** ![Gizlilik Politikası](VeterinerRandevuSistemi/docs/ekranlar/localhost_7294_Home_Privacy.png)

</details>

---

## 7. Kurulum, Yapılandırma, Çalıştırma ve Doğrulama

### Ön Koşullar

- **.NET 10 SDK** (`net10.0` hedef çerçevesi)

### Yapılandırma

1. Varsayılan SQLite bağlantı dizesi `VeterinerRandevuSistemi/appsettings.json` içinde `"ConnectionStrings": { "VarsayilanBaglanti": "Data Source=VeterinerRandevu.db" }` olarak tanımlıdır.
2. Başlangıç yönetici hesabının uygulama başlangıcında oluşturulabilmesi için `BaslangicYonetici:Eposta` ve `BaslangicYonetici:Sifre` değerlerini repoya eklenmeyen `dotnet user-secrets` veya `VeterinerRandevuSistemi/appsettings.Development.json` üzerinden tanımlayın:

```powershell
cd VeterinerRandevuSistemi
dotnet user-secrets init
dotnet user-secrets set "BaslangicYonetici:Eposta" "yonetici@ornek.com"
dotnet user-secrets set "BaslangicYonetici:Sifre" "<guclu-parola>"
```

Alternatif olarak yerel `VeterinerRandevuSistemi/appsettings.Development.json` örneği:

```json
{
  "BaslangicYonetici": {
    "Eposta": "yonetici@ornek.com",
    "Sifre": "<guclu-parola>"
  },
  "OrnekKullanicilar": {
    "Sifre": "<opsiyonel-ornek-parola>"
  },
  "Smtp": {
    "Host": "",
    "Port": 587,
    "Kullanici": "",
    "Sifre": "",
    "GonderenEposta": ""
  }
}
```

> `Smtp` alanları boş bırakıldığında geliştirme ortamında `GelistiriciEkran` modu devreye girer; gerçek parola veya gizli anahtarları repoya yazmamak için `dotnet user-secrets` kullanın.

### Çalıştırma

```powershell
cd VeterinerRandevuSistemi
dotnet restore
dotnet build
dotnet run
```

- `VeterinerRandevuSistemi/Properties/launchSettings.json` geliştirme profilleri: `https://localhost:7294` ve `http://localhost:5161`
- Uygulama ilk çalıştırmada `VeriBaslatici.BaslatAsync` üzerinden EF Core SQLite migrasyonlarını uygular, 3 rolü (`Admin`, `Veteriner`, `Uye`) oluşturur, yapılandırılmışsa başlangıç yönetici hesabına `Admin` rolü atar, yabancı anahtar bağlarını koruyarak olası mükerrer kayıtları tekilleştirir ve örnek klinik, hizmet, veteriner hekim, evcil hayvan, aşı kaydı ve randevu verilerini idempotent olarak yükler. Bilinen `@ornek.test` hesaplarında yalnızca `AdSoyad` alanı boşsa örnek ad doldurulur; `OrnekKullanicilar:Sifre` tanımlıysa yalnızca `PasswordHash` alanı boş olan `@ornek.test` hekim hesaplarına atanır.
- Şifre sıfırlama e-postaları için isteğe bağlı `Smtp:Host`, `Smtp:Port`, `Smtp:Kullanici`, `Smtp:Sifre` ve `Smtp:GonderenEposta` anahtarları tanımlanabilir; boş bırakıldığında geliştirme ortamında `GelistiriciEkran` test modu kullanılır.

### Derleme ve Temel Doğrulama Adımları

1. **Derleme Kontrolü:** `VeterinerRandevuSistemi` dizininde `dotnet build` çıktısının `0 Hata` ve `0 Uyarı` verdiğini doğrulayın.
2. **Yetki ve Kimlik Kontrolleri:**
  - Oturumsuz `GET /api/randevular` ve `POST /mcp` isteklerinin yönlendirme yerine `401 Unauthorized` JSON döndürdüğünü doğrulayın.
  - `RolUye` kullanıcısı ile `GET /api/rapor/klinik-yogunluk`, `Klinik/Olustur` ve `Asistan/RandevuDurumOnizle` isteklerinin `403` / yetkisiz erişim döndürdüğünü doğrulayın.
  - `RolVeteriner` kullanıcısı ile `/Asistan` erişiminin engellendiğini doğrulayın.
3. **Asistan İki Adımlı Akış Kontrolü:**
  - `RolUye` oturumunda `/Asistan` üzerinden randevu hazırlama formunun doğrudan yazma yapmadığını, önce onay kartı ürettiğini ve `RandevuOnayla` sonrası randevu oluşturduğunu kontrol edin.
  - `RolAdmin` oturumunda `Durum / Not Güncelle` akışının önce onay özet kartı gösterip `RandevuDurumOnayla` sonrasında `RandevuDurumVeNotGuncelleAsync` işlemini tamamladığını kontrol edin.