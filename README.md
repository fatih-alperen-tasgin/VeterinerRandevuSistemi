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
- **Kimlik ve Yetkilendirme:** ASP.NET Core Identity (`Microsoft.AspNetCore.Identity.EntityFrameworkCore` `10.*`) ve Cookie tabanlı oturum yönetimi
- **REST API:** `[ApiController]` tabanlı JSON uçları (`VeterinerRandevuSistemi/Controllers/Api/`), standart `ApiYanitDto<T>` ve `SayfaliSonucDto<T>` sözleşmeleri
- **MCP Sunucusu:** `ModelContextProtocol.AspNetCore` (`2.4.1`), `/mcp` uç noktasında Streamable HTTP taşıma katmanı (`VeterinerRandevuSistemi.Mcp` `v1.0.0`)
- **Yerel Asistan:** Dış LLM API çağrısı olmadan yalnızca `IMcpSorguServisi` ve `IMcpIslemServisi` üzerinde çalışan Türkçe niyet/komut yönlendirici (`VeterinerRandevuSistemi/Servisler/AsistanServisi.cs`)
- **Ön Yüz:** Bootstrap 5, özelleştirilmiş tema CSS katmanı (`VeterinerRandevuSistemi/wwwroot/css/site.css`, `VeterinerRandevuSistemi/Views/Shared/_Layout.cshtml.css`) ve Vanilla JavaScript (`VeterinerRandevuSistemi/wwwroot/js/site.js`)

---

## 2. Roller, Yetki Politikaları ve Güvenlik Önlemleri

### Sistem Rolleri (`VeterinerRandevuSistemi/Data/VeriBaslatici.cs`)

Uygulama başlangıcında `VeriBaslatici.BaslatAsync` tarafından aşağıdaki 3 Identity rolü oluşturulur:

- **`VeriBaslatici.RolAdmin` (`"Admin"`):** Klinik, hizmet, veteriner hekim, tüm aşı kayıtları, tüm randevular, raporlar ve Yönetici Asistanı üzerinde tam yetkiye sahiptir.
- **`VeriBaslatici.RolVeteriner` (`"Veteriner"`):** Yalnızca kendisine atanan randevuları (`KullaniciId` eşleşmesiyle) görüntüler, durum/muayene notu günceller, değişiklik taleplerini onaylar/reddeder, aşı kayıtlarını API/MCP üzerinden yönetir ve kendi hekim performans/durum raporlarını görür. `/Asistan` modülüne erişemez.
- **`VeriBaslatici.RolUye` (`"Uye"`):** Kendi evcil hayvanlarını, kendi hayvanlarının aşı kayıtlarını ve randevularını yönetir; onaylı randevular için değişiklik talebi açabilir ve Üye Asistanı üzerinden iki adımlı onayla randevu oluşturabilir.

### MVC Kontrolcü Erişim Matrisi

| Kontrolcü                   | Rol / Erişim Kuralı                                                                    | Başlıca İşlemler                                                                                                                                                                                                                                                                                             |
| ---------------------------- | ---------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `HomeController`           | Anonim erişim açık                                                                    | `Index`, `Privacy`, `Error`                                                                                                                                                                                                                                                                                |
| `HesapController`          | `Giris`, `Kayit`, `YetkisizErisim` `[AllowAnonymous]`; `Cikis` `[Authorize]` | Çerez oturumu açma, üye kaydı (`RolUye`), güvenli çıkış                                                                                                                                                                                                                                               |
| `KlinikController`         | `[Authorize(Roles = RolAdmin)]`                                                        | Klinik listeleme ve CRUD (`Index`, `Olustur`, `Duzenle`, `Sil`)                                                                                                                                                                                                                                          |
| `HizmetController`         | `[Authorize(Roles = RolAdmin)]`                                                        | Hizmet listeleme ve CRUD (`Index`, `Olustur`, `Duzenle`, `Sil`)                                                                                                                                                                                                                                          |
| `VeterinerHekimController` | `[Authorize(Roles = RolAdmin)]`                                                        | Hekim listeleme ve CRUD (`Index`, `Olustur`, `Duzenle`, `Sil`)                                                                                                                                                                                                                                           |
| `EvcilHayvanController`    | `[Authorize(Roles = RolUye)]`                                                          | Üyenin kendi hayvanlarını listelemesi, fotoğraf yükleme ve CRUD (`Liste`, `Olustur`, `Duzenle`, `Sil`)                                                                                                                                                                                              |
| `AsiKaydiController`       | `[Authorize(Roles = $"{RolAdmin},{RolUye}")]`                                          | Aşı kayıtlarını listeleme ve CRUD (üye yalnızca kendi hayvanları için)                                                                                                                                                                                                                                  |
| `RandevuController`        | Sınıf: `RolAdmin, RolVeteriner, RolUye`                                              | Ortak: `Index`, `Detay` · `RolUye`: `Olustur`, `Duzenle`, `DegisiklikTalebi`, `KlinikSecenekleriGetir`, `UygunSaatleriGetir` · `RolAdmin, RolVeteriner`: `DurumGuncelle`, `MuayeneNotuGuncelle`, `DegisiklikTalebiOnayla`, `DegisiklikTalebiReddet` · `RolAdmin, RolUye`: `Sil` |
| `AsistanController`        | Sınıf: `RolUye, RolAdmin`                                                            | Ortak: `Index`, `Sorgula` · `RolUye`: `RandevuOnizle`, `RandevuOnayla` · `RolAdmin`: `RandevuDurumOnizle`, `RandevuDurumOnayla`                                                                                                                                                                |

### Yetki Politikaları ve Güvenlik Önlemleri

- **MCP Yetki Politikası (`VeterinerRandevuSistemi/Program.cs`):** `McpYetkiPolitikasi`, kimliği doğrulanmış kullanıcı ve `Admin`, `Veteriner`, `Uye` rollerinden en az birini zorunlu kılar (`app.MapMcp("/mcp").RequireAuthorization("McpYetkiPolitikasi")`).
- **Çerez Olayları (`ConfigureApplicationCookie`):** `/api` ve `/mcp` isteklerinde kimlik doğrulama veya yetki başarısız olduğunda HTML giriş sayfasına yönlendirme yerine standart `401 Unauthorized` ve `403 Forbidden` JSON yanıtı döndürülür; MVC rotalarında `/Hesap/Giris` ve `/Hesap/YetkisizErisim` kullanılır.
- **CSRF / Anti-Forgery Koruması:** Tüm durum değiştiren MVC `POST` aksiyonlarında `[ValidateAntiForgeryToken]` zorunludur.
- **IDOR ve Sahiplik Koruması:** İstemciden kullanıcı kimliği kabul edilmez; kimlik bilgisi yalnızca sunucu oturumundan (`ClaimsPrincipal` / `IMcpKimlikBaglami`) alınır. Evcil hayvan, aşı kaydı ve randevu işlemlerinde sahiplik veya atanmış hekim eşleşmesi doğrulanır (`KayitErisimSonucu<T>`, `McpHataKodu.IdorIhlali`).
- **Tıbbi Kayıt Koruması:** `Uye` rolündeki kullanıcılar `Tamamlandi` durumundaki veya muayene notu girilmiş randevuları güncelleyemez ve silemez; bu kısıt MVC, REST API ve MCP katmanlarının tamamında ortak servis kurallarıyla uygulanır.
- **Doğrulama ve İstek Güvenliği:** `InvalidModelStateResponseFactory`, REST API model doğrulama hatalarını `400 Bad Request` ve `ApiYanitDto<object>` biçiminde döndürür. Razor görünümlerinde ve `VeterinerRandevuSistemi/wwwroot/js/site.js` içinde `innerHTML` kullanılmaz.
- **Harici LLM API Kullanılmaması:** `/Asistan` modülü tamamen yerel kurallarla çalışır; kullanıcı verileri üçüncü taraf yapay zeka servislerine gönderilmez ve dış API anahtarı gerekmez.
- **Yapılandırma Gizliliği ve Parola Notu:** Başlangıç yönetici bilgileri kaynak koda yazılmaz; yalnızca `BaslangicYonetici:Eposta` ve `BaslangicYonetici:Sifre` yapılandırma anahtarlarından okunur. `VeterinerRandevuSistemi/Program.cs` içinde ödev testi amacıyla parola uzunluğu ve karakter zorunluluğu gevşetilmiştir (`RequiredLength = 3`, karakter zorunlulukları `false`); canlı/üretim dağıtımlarında güçlü parola kuralları etkinleştirilmelidir.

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
    ├── Mcp/                      # MCP sunucu araç sınıfları (McpOkumaAraclari, McpYazmaAraclari)
    ├── Migrations/               # EF Core Code First migrasyonları (3 migrasyon + ModelSnapshot)
    ├── Models/                   # 6 temel alan varlığı ve ErrorViewModel
    ├── Properties/               # launchSettings.json geliştirme profilleri
    ├── Servisler/                # Ortak iş kuralı servisleri, RaporApiServisi, MCP ve Asistan servisleri
    ├── ViewModels/               # MVC ekranları ve formlar için ViewModel sınıfları
    ├── Views/                    # Razor görünümleri, rol bazlı _Layout.cshtml ve _Layout.cshtml.css
    ├── wwwroot/                  # Statik varlıklar (css/site.css, js/site.js, lib/, uploads/)
    ├── Program.cs                # DI kayıtları, Identity, Cookie JSON olayları, API ve /mcp yapılandırması
    ├── appsettings.json          # Varsayılan SQLite bağlantı dizesi ve günlükleme ayarları
    └── VeterinerRandevuSistemi.csproj
```

### Veri Modeli Özeti (`VeterinerRandevuSistemi/Models/` & `VeterinerRandevuSistemi/Data/VeritabaniBaglami.cs`)

- **`Klinik`:** `Id`, `Ad` (150), `Adres` (300), `Telefon` (20), `AcilisSaati`, `KapanisSaati`. Alt `Hizmetler` ve `Hekimler` için `Cascade` silme uygulanır.
- **`Hizmet`:** `Id`, `KlinikId`, `Ad` (120), `Aciklama` (500), `SureDakika`, `Ucret` (`decimal(10,2)`).
- **`VeterinerHekim`:** `Id`, `KlinikId`, `KullaniciId` (indeksli), `AdSoyad` (120), `UzmanlikAlani` (120), `CalismaBaslangic`, `CalismaBitis`.
- **`EvcilHayvan`:** `Id`, `SahipKullaniciId` (zorunlu, indeksli), `Ad` (80), `Tur` (60), `Irk` (80), `DogumTarihi`, `KiloKg` (`decimal(6,2)`), `FotografYolu` (300). Bağlı `AsiKayitlari` ve `Randevular` için `Cascade` silme uygulanır.
- **`AsiKaydi`:** `Id`, `EvcilHayvanId`, `AsiAdi` (120), `YapilmaTarihi`, `SonrakiDozTarihi`, `Notlar` (500).
- **`Randevu`:** `Id`, `KlinikId`, `HizmetId`, `VeterinerHekimId`, `EvcilHayvanId`, `BaslangicZamani`, `BitisZamani`, `Ucret` (`decimal(10,2)`), `Durum` (varsayılan `"Bekliyor"` — geçerli sabitler: `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`), `MuayeneNotu` (1000) ve değişiklik talebi alanları (`TalepEdilenHizmetId`, `TalepEdilenVeterinerHekimId`, `TalepEdilenBaslangicZamani`, `DegisiklikTalepAciklamasi`, `DegisiklikTalepDurumu`). Klinik, hizmet ve hekim ilişkileri `Restrict` silme davranışına sahiptir; `(VeterinerHekimId, BaslangicZamani)` ve `DegisiklikTalepDurumu` alanlarında indeks bulunur.
- **Migrasyonlar (`VeterinerRandevuSistemi/Migrations/`):** `IlkKurulum`, `HekimKullaniciIliskisi`, `RandevuDegisiklikTalebi`.

> [Görsel Taslağı: Veritabanı ER Diyagramı (6 varlık, AspNetUsers ilişkileri ve Cascade/Restrict kenarları) eklenecek]

> [Görsel Taslağı: Ana Sayfa ve Rol Bazlı Üst Gezinme Çubuğu ekran görüntüsü eklenecek]

> [Görsel Taslağı: Randevu Yönetimi, Değişiklik Talebi ve Muayene Notu ekran görüntüsü eklenecek]

---

## 4. REST API Uçları ve MCP Araçları

### REST API Uçları (`VeterinerRandevuSistemi/Controllers/Api/`) — Toplam 35 Uç

Tüm API yanıtları `ApiYanitDto<T>` (`BasariliMi`, `Mesaj`, `Hatalar`, `Veri`) zarfında, listeleme uçları ise `SayfaliSonucDto<T>` (`SayfaNo`, `SayfaBoyutu`, `ToplamKayit`, `ToplamSayfa`, `Ogeler`) yapısında döner.

#### Kaynak Uçları (30 Uç)

| Kaynak Kökü              | HTTP & Yol                              | Yetki / Kapsam       | Açıklama ve Parametreler                                                                          |
| -------------------------- | --------------------------------------- | -------------------- | --------------------------------------------------------------------------------------------------- |
| `api/klinikler`          | `GET /api/klinikler`                  | Herkese açık       | Sayfalı klinik listesi (`SayfaNo`, `SayfaBoyutu`, `arama`)                                   |
| `api/klinikler`          | `GET /api/klinikler/{id}`             | Herkese açık       | Klinik detayı                                                                                      |
| `api/klinikler`          | `POST /api/klinikler`                 | `Admin`            | Yeni klinik oluşturma (`KlinikIstekDto`)                                                         |
| `api/klinikler`          | `PUT /api/klinikler/{id}`             | `Admin`            | Klinik güncelleme (`KlinikIstekDto`)                                                             |
| `api/klinikler`          | `DELETE /api/klinikler/{id}`          | `Admin`            | Klinik silme                                                                                        |
| `api/hizmetler`          | `GET /api/hizmetler`                  | Herkese açık       | Sayfalı hizmet listesi (`arama`, `klinikId`)                                                   |
| `api/hizmetler`          | `GET /api/hizmetler/{id}`             | Herkese açık       | Hizmet detayı                                                                                      |
| `api/hizmetler`          | `POST /api/hizmetler`                 | `Admin`            | Yeni hizmet oluşturma (`HizmetIstekDto`)                                                         |
| `api/hizmetler`          | `PUT /api/hizmetler/{id}`             | `Admin`            | Hizmet güncelleme (`HizmetIstekDto`)                                                             |
| `api/hizmetler`          | `DELETE /api/hizmetler/{id}`          | `Admin`            | Hizmet silme                                                                                        |
| `api/veteriner-hekimler` | `GET /api/veteriner-hekimler`         | Herkese açık       | Sayfalı hekim listesi (`klinikId`)                                                               |
| `api/veteriner-hekimler` | `GET /api/veteriner-hekimler/{id}`    | Herkese açık       | Hekim detayı                                                                                       |
| `api/veteriner-hekimler` | `POST /api/veteriner-hekimler`        | `Admin`            | Yeni hekim oluşturma (`VeterinerHekimIstekDto`)                                                  |
| `api/veteriner-hekimler` | `PUT /api/veteriner-hekimler/{id}`    | `Admin`            | Hekim güncelleme (`VeterinerHekimIstekDto`)                                                      |
| `api/veteriner-hekimler` | `DELETE /api/veteriner-hekimler/{id}` | `Admin`            | Hekim silme                                                                                         |
| `api/evcil-hayvanlar`    | `GET /api/evcil-hayvanlar`            | `[Authorize]`      | `Admin` tümü; diğer roller kendi kayıtları                                                   |
| `api/evcil-hayvanlar`    | `GET /api/evcil-hayvanlar/{id}`       | `[Authorize]`      | Sahiplik/Admin kontrolü ile detay                                                                  |
| `api/evcil-hayvanlar`    | `POST /api/evcil-hayvanlar`           | `[Authorize]`      | Aktif kullanıcı adına hayvan ekleme (`EvcilHayvanIstekDto`)                                    |
| `api/evcil-hayvanlar`    | `PUT /api/evcil-hayvanlar/{id}`       | `[Authorize]`      | Sahiplik/Admin kontrolü ile güncelleme                                                            |
| `api/evcil-hayvanlar`    | `DELETE /api/evcil-hayvanlar/{id}`    | `[Authorize]`      | Sahiplik/Admin kontrolü ile silme                                                                  |
| `api/asi-kayitlari`      | `GET /api/asi-kayitlari`              | `[Authorize]`      | `Admin/Veteriner` tümü; `Uye` kendi hayvanları (`evcilHayvanId`)                           |
| `api/asi-kayitlari`      | `GET /api/asi-kayitlari/{id}`         | `[Authorize]`      | Yetki/sahiplik kontrolü ile detay                                                                  |
| `api/asi-kayitlari`      | `POST /api/asi-kayitlari`             | `Admin, Veteriner` | Yeni aşı kaydı (`AsiKaydiIstekDto`)                                                            |
| `api/asi-kayitlari`      | `PUT /api/asi-kayitlari/{id}`         | `Admin, Veteriner` | Aşı kaydı güncelleme                                                                            |
| `api/asi-kayitlari`      | `DELETE /api/asi-kayitlari/{id}`      | `Admin, Veteriner` | Aşı kaydı silme                                                                                  |
| `api/randevular`         | `GET /api/randevular`                 | `[Authorize]`      | Rol kapsamına göre sayfalı randevular (`RaporFiltreDto`)                                       |
| `api/randevular`         | `GET /api/randevular/{id}`            | `[Authorize]`      | Rol/sahiplik kontrolü ile detay                                                                    |
| `api/randevular`         | `POST /api/randevular`                | `[Authorize]`      | İş/çakışma kurallarıyla randevu oluşturma (`RandevuOlusturIstekDto`)                       |
| `api/randevular`         | `PATCH /api/randevular/{id}/durum`    | `[Authorize]`      | `Admin/Veteriner` durum günceller; `Uye` yalnızca kendi randevusunu `IptalEdildi` yapabilir |
| `api/randevular`         | `DELETE /api/randevular/{id}`         | `Admin, Uye`       | `Uye` tamamlanmış/muayene notlu kaydı silemez                                                  |

#### Raporlama Uçları (`api/rapor` — 5 Uç)

| HTTP & Yol                                | Yetki / Kapsam       | Açıklama                                                                                                                             |
| ----------------------------------------- | -------------------- | -------------------------------------------------------------------------------------------------------------------------------------- |
| `GET /api/rapor/klinik-yogunluk`        | `Admin, Veteriner` | Klinik bazlı toplam, bekleyen, onaylı ve tamamlanan randevu yoğunluk raporu                                                         |
| `GET /api/rapor/hekim-performans`       | `Admin, Veteriner` | Hekim performans raporu (`Veteriner` yalnızca kendi verisini sorgulayabilir)                                                        |
| `GET /api/rapor/randevu-durum-dagilimi` | `Admin, Veteriner` | Randevu durum dağılımı ve yüzdeleri (`Veteriner` kendi kapsamıyla sınırlıdır)                                              |
| `GET /api/rapor/hizmet-dagilimi`        | `Admin, Veteriner` | Hizmet bazlı randevu sayısı ve tahmini toplam gelir dağılımı                                                                    |
| `GET /api/rapor/asi-durumu`             | `[Authorize]`      | Yaklaşan/gecikmiş aşı takibi (`yaklasanGunSayisi`, `durum`: `Gecikmis` / `Yaklasan`; `Uye` kendi hayvanlarını görür) |

---

### MCP Araçları (`/mcp`) — Toplam 14 Araç

MCP uç noktası `McpYetkiPolitikasi` ile korunur; tüm araçlar `McpYanitDto<T>` (`Basarili`, `HataKodu`, `Mesaj`, `Veri`) ve standart `McpHataKodu` (`KIMLIK_EKSIK`, `YETKISIZ_ERISIM`, `IDOR_IHLALI`, `GECERSIZ_GIRDI`, `IS_KURALI_IHLALI`, `KAYIT_BULUNAMADI`, `BEKLENMEYEN_HATA`) döndürür.

#### `McpOkumaAraclari` (10 Araç)

| MCP Araç Adı               | C# Metodu                       | Yetkili Roller ve Kapsam  | Açıklama                                                                                      |
| ---------------------------- | ------------------------------- | ------------------------- | ----------------------------------------------------------------------------------------------- |
| `oturum_bilgisi_getir`     | `OturumBilgisiGetir`          | `Uye, Veteriner, Admin` | Aktif kullanıcının kimlik, e-posta ve rol listesini döndürür                              |
| `klinikleri_listele`       | `KlinikleriListeleAsync`      | `Uye, Veteriner, Admin` | Klinikleri sayfalı listeler (`sayfa`, `sayfaBoyutu`, `arama`)                            |
| `hizmetleri_listele`       | `HizmetleriListeleAsync`      | `Uye, Veteriner, Admin` | Hizmetleri sayfalı listeler (`sayfa`, `sayfaBoyutu`, `arama`)                            |
| `hekimleri_listele`        | `HekimleriListeleAsync`       | `Uye, Veteriner, Admin` | Veteriner hekimleri sayfalı listeler (`klinikId`, `sayfa`, `sayfaBoyutu`)                |
| `evcil_hayvanlari_listele` | `EvcilHayvanlariListeleAsync` | `Uye, Veteriner, Admin` | Kullanıcının yetkisi kapsamındaki evcil hayvanları sayfalı listeler                       |
| `evcil_hayvan_getir`       | `EvcilHayvanGetirAsync`       | `Uye, Veteriner, Admin` | Sahiplik/yetki kontrolü ile evcil hayvan detayını getirir                                    |
| `asi_kayitlarini_listele`  | `AsiKayitlariniListeleAsync`  | `Uye, Veteriner, Admin` | Yetki kapsamındaki aşı kayıtlarını listeler (`evcilHayvanId`)                           |
| `randevulari_listele`      | `RandevulariListeleAsync`     | `Uye, Veteriner, Admin` | Rol kapsamındaki randevuları `durum`, `baslangicTarihi`, `bitisTarihi` ile listeler     |
| `randevu_getir`            | `RandevuGetirAsync`           | `Uye, Veteriner, Admin` | Rol ve sahiplik kontrolü ile tek randevu detayını getirir                                    |
| `rapor_ozeti_getir`        | `RaporOzetiGetirAsync`        | `Admin, Veteriner`      | Klinik yoğunluğu, hekim performansı, durum/hizmet dağılımı ve aşı özetini döndürür |

#### `McpYazmaAraclari` (4 Araç)

| MCP Araç Adı                    | C# Metodu                          | Yetkili Roller       | İş Kuralları ve Kısıtlar                                                                      |
| --------------------------------- | ---------------------------------- | -------------------- | -------------------------------------------------------------------------------------------------- |
| `randevu_olustur`               | `RandevuOlusturAsync`            | `Uye, Admin`       | Sahiplik, klinik-hizmet-hekim uyumu, çalışma saati ve çakışma kurallarını uygular          |
| `randevu_guncelle`              | `RandevuGuncelleAsync`           | `Uye, Admin`       | Yalnızca `Bekliyor` durumundaki randevunun klinik, hizmet, hekim veya tarihini günceller       |
| `randevu_sil`                   | `RandevuSilAsync`                | `Uye, Admin`       | `Uye`, tamamlanmış (`Tamamlandi`) veya muayene notu içeren randevuyu silemez                |
| `randevu_durum_ve_not_guncelle` | `RandevuDurumVeNotGuncelleAsync` | `Admin, Veteriner` | `Veteriner` yalnızca kendi randevusunu güncelleyebilir; muayene notu en fazla 1000 karakterdir |

> [Görsel Taslağı: Canlı REST API (`/api/rapor/*`) ve MCP (`/mcp`) JSON Yanıt Örnekleri eklenecek]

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

### Odak, Erişilebilirlik ve Yerleşim Özellikleri

- **Hızlı Komut Odak Yönetimi:** Üye ve yönetici ekranlarındaki tüm hızlı komutlarda yanıt, rapor özeti (`#asistan-rapor-ozet-alani`), onay kartı (`#asistan-randevu-onay-kart`, `#asistan-durum-onay-kart`) veya form alanına `tabindex="-1"`, `scrollIntoView` ve `focus({ preventScroll: true })` ile yumuşak geçiş yapılır.
- **Erişilebilirlik Standartları:** Yanıt bölgesi `aria-live="polite"`, hızlı komut butonları `aria-pressed`, form alanları `aria-labelledby` ve `aria-describedby` nitelikleriyle tanımlanır; `prefers-reduced-motion: reduce` tercihi dikkate alınır ve sabit üst menü altında kalmayı önlemek için `scroll-margin-top` uygulanır.
- **Tek Satır Üst Menü Düzeni:** Yönetici ve üye ekranlarında `navbar-expand-xl` (`1200px`), kapsamsız `.vrs-navbar` kuralları ve `1200px–1399.98px` genişlik ayarlarıyla gezinme bağlantıları ve sağ kullanıcı/çıkış grubu masaüstünde tek satırda hizalanır.

> [Görsel Taslağı: Üye Asistanı (`/Asistan`) ve İki Adımlı Onaylı Randevu Özeti ekran görüntüsü eklenecek]

> [Görsel Taslağı: Yönetici Asistanı (`/Asistan`) Rapor Özeti KPI Kartları ve Durum/Not Onay Kartı ekran görüntüsü eklenecek]

---

## 6. Kurulum, Yapılandırma, Çalıştırma ve Doğrulama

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
  }
}
```

### Çalıştırma

```powershell
cd VeterinerRandevuSistemi
dotnet restore
dotnet build
dotnet run
```

- `VeterinerRandevuSistemi/Properties/launchSettings.json` geliştirme profilleri: `https://localhost:7294` ve `http://localhost:5161`
- Uygulama ilk çalıştırmada `VeriBaslatici.BaslatAsync` üzerinden EF Core SQLite migrasyonlarını uygular, 3 rolü (`Admin`, `Veteriner`, `Uye`) oluşturur, yapılandırılmışsa başlangıç yönetici hesabına `Admin` rolü atar ve `Klinikler` tablosu boşsa örnek klinik, 4 hizmet ve 2 veteriner hekim kaydı yükler.

### Derleme ve Temel Doğrulama Adımları

1. **Derleme Kontrolü:** `VeterinerRandevuSistemi` dizininde `dotnet build` çıktısının `0 Hata` ve `0 Uyarı` verdiğini doğrulayın.
2. **Yetki ve Kimlik Kontrolleri:**
   - Oturumsuz `GET /api/randevular` ve `POST /mcp` isteklerinin yönlendirme yerine `401 Unauthorized` JSON döndürdüğünü doğrulayın.
   - `RolUye` kullanıcısı ile `GET /api/rapor/klinik-yogunluk`, `Klinik/Olustur` ve `Asistan/RandevuDurumOnizle` isteklerinin `403` / yetkisiz erişim döndürdüğünü doğrulayın.
   - `RolVeteriner` kullanıcısı ile `/Asistan` erişiminin engellendiğini doğrulayın.
3. **Asistan İki Adımlı Akış Kontrolü:**
   - `RolUye` oturumunda `/Asistan` üzerinden randevu hazırlama formunun doğrudan yazma yapmadığını, önce onay kartı ürettiğini ve `RandevuOnayla` sonrası randevu oluşturduğunu kontrol edin.
   - `RolAdmin` oturumunda `Durum / Not Güncelle` akışının önce onay özet kartı gösterip `RandevuDurumOnayla` sonrasında `RandevuDurumVeNotGuncelleAsync` işlemini tamamladığını kontrol edin.
