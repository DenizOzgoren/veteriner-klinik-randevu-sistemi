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

## Planlanan Özellikler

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
