# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci Bilgileri

- Öğrenci Numarası: b241200064
- Adı Soyadı: Deniz Özgören
- Ders Grubu: 2. öğretim A grubu
- GitHub: https://github.com/DenizOzgoren/veteriner-klinik-randevu-sistemi

## Proje Hakkında

Bu proje, 2026-2027 Güz Dönemi Web Programlama dersi kapsamında bireysel olarak geliştirilmektedir.

Projenin amacı, veteriner kliniklerinde randevu, evcil hayvan, aşı ve muayene kayıtlarının dijital ortamda yönetilmesini sağlamaktır.

## Kullanılacak Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS)
- C#
- SQLite
- Entity Framework Core
- ASP.NET Core Identity
- LINQ
- REST API
- Model Context Protocol (MCP)
- Bootstrap 5
- HTML5, CSS3, JavaScript ve jQuery

## Tamamlanan ve planlanan özellikler

- Klinik ve hizmet yönetimi
- Veteriner hekim yönetimi
- Evcil hayvan ve aşı takibi
- Randevu oluşturma ve çakışma kontrolü
- Randevu onaylama ve reddetme
- Rol bazlı yetkilendirme
- REST API ve LINQ sorguları
- Yapay zekâ entegrasyonu ve MCP sunucusu

## Proje Durumu

10.12.2026: Proje deposu oluşturuldu ve geliştirme ortamı hazırlandı.
11.12.2026: Veritabanı modelleri oluşturuldu. Entity Framework Core ile tablo ilişkileri tanımlandı ve Code First Migration işlemleri başarıyla gerçekleştirildi.

### 14 Aralık 2026 — Identity ve paneller

- Normal kayıt sırasında sunucu yalnızca Üye rolünü atar. Giriş için hesap onayı gerekir. Mevcut doğrulama bağlantısı geliştirme amaçlıdır. Canlı kullanımdan önce gerçek e-posta gönderimi kurulmalı ve ekrandaki onay bağlantısı kaldırılmalıdır.
- Üst menü ve varsayılan giriş yönlendirmesi kullanıcının rolüne göre belirlenir. Güvenli yerel dönüş adresi önceliklidir. Birden çok rol varsa varsayılan sıra Admin, Veteriner, Üye şeklindedir. Rolsüz kullanıcı ana sayfaya döner.
- Her panel kendi rolünü sunucuda denetler. Admin panelindeki kartlar gerçek kayıt sayılarını gösterir ve yönetim ekranlarına açılır. Üye ve Veteriner panellerindeki kartlar planlanan işlemleri açıklar.

### 14 Aralık 2026 — Admin yönetimi

1. **Klinikler** (`/Clinics`) ekranında kliniği kaydedin. Detay ve saatler sayfasından açık ve kapalı günleri ayrı ayrı kaydedin. Aynı güne tek çalışma aralığı tanımlanabilir. Mevcut hekim müsaitlikleri dışarıda kalacak şekilde saatler daraltılamaz.
2. **Hizmetler** (`/Services`) ekranında klinik, süre, açıklama, TL cinsinden ücret ve aktiflik durumunu yönetin. Hekim veya randevu bağlantısı olan hizmetler silinemez ya da başka kliniğe taşınamaz. Bağlı hekimi veya hizmeti olan klinik silinemez.
3. **Hekimler** (`/Veterinarians`) ekranında yeni e-posta ve güçlü bir parola ile Veteriner hesabı oluşturun. Admin adresi önceden doğrulamalıdır. Identity hesabı, rolü, profil ve hizmetler birlikte kaydedilir. Pasif profil hesabın girişini engellemez. Mevcut kullanıcılar bu ekrandan yükseltilemez.
4. Hekime aynı kliniğin aktif hizmetlerini seçin. Hekim detayında klinik saatleri içinde birden fazla çakışmayan aralık tanımlanabilir. Müsaitliği veya randevusu olan hekimin kliniği değiştirilemez.

Listelerde arama ve filtreler bulunur. Yönetim işlemleri Admin rolüyle sınırlıdır. Değişiklik yapan formlar CSRF doğrulaması kullanır. Bu aşama için yeni migration gerekmez. Randevu ve evcil hayvan yönetimi henüz geliştirilmemiştir.

| Rol | Panel adresi |
|---|---|
| Admin | `/Admin/Dashboard` |
| Veteriner | `/Veteriner/Dashboard` |
| Üye | `/Uye/Dashboard` |

### İlk Admin hesabı

Migration işlemlerinden sonra VetCare klasöründe PowerShell ile aşağıdaki komutları çalıştırın. Yeni ve yalnızca yöneticiye ait bir e-posta kullanın. Parola en az 12 karakter içermeli, büyük ve küçük harf, rakam ve özel karakter barındırmalıdır.

```powershell
$env:VetCareAdmin__Email = Read-Host "Yeni yönetici e-postası"
try {
    $env:VetCareAdmin__Password = [System.Net.NetworkCredential]::new("", (Read-Host "Yönetici parolası" -AsSecureString)).Password
    dotnet run
} finally {
    Remove-Item Env:VetCareAdmin__Password, Env:VetCareAdmin__Email -ErrorAction SilentlyContinue
}
```

Yeni Admin hesabı onaylı oluşturulur. Başarı mesajından sonra Ctrl+C ile uygulamayı durdurun. Geçici ortam değişkenleri temizlenir. Sonraki açılışlarda yalnızca `dotnet run` yeterlidir. Değişkenler olmadan yeni Admin oluşturulmaz. Mevcut adresler için parola veya rol değişmez. Bu yöntemle Veteriner hesabı oluşturulmaz.

## Veritabanı Altyapısı

Projede SQLite veritabanı ve Entity Framework Core kullanılmaktadır.

Oluşturulan temel tablolar:

- Clinics: Klinik bilgileri
- ClinicWorkingHours: Klinik çalışma saatleri
- Services: Klinik hizmetleri
- Veterinarians: Veteriner hekimler
- VeterinarianServices: Veteriner ve hizmet ilişkileri
- VeterinarianAvailabilities: Veteriner müsaitlik saatleri
- Pets: Evcil hayvan bilgileri
- Vaccinations: Aşı kayıtları
- Appointments: Randevu kayıtları
- ExaminationNotes: Muayene notları

Tablolar arasında bire bir, bire çok ve çoka çok ilişkiler tanımlanmıştır. Veri bütünlüğü için birincil anahtarlar, yabancı anahtarlar, birleşik anahtarlar ve benzersiz indeksler kullanılmıştır.

## Projeyi Çalıştırma

Proje için .NET 10 SDK gerekmektedir.

GitHub deposu indirildikten sonra terminalde aşağıdaki komutlar çalıştırılmalıdır:

```powershell
cd VetCare
dotnet restore
dotnet tool restore
dotnet ef database update
dotnet run
```

SQLite veritabanı dosyası güvenlik nedeniyle GitHub deposuna dahil edilmemektedir. Veritabanı Migration dosyaları kullanılarak yeniden oluşturulabilmektedir.
