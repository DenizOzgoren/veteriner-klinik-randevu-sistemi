# VetCare

- **Öğrenci numarası** B241200064
- **Adı soyadı** Deniz Özgören
- **Ders grubu** 2. öğretim A grubu
- **GitHub** [DenizOzgoren/veteriner-klinik-randevu-sistemi](https://github.com/DenizOzgoren/veteriner-klinik-randevu-sistemi)

## Amaç ve kapsam

VetCare, 2026–2027 güz dönemi Web Programlama dersi için geliştirilen bireysel bir veteriner kliniği randevu ve hasta takip projesidir. Hayvan sahibi uygun bir saati seçer, klinik talebi değerlendirir ve hekim muayene sonrasında bulguları kaydeder. Üye, aşılarını ve muayene geçmişini hayvan profili üzerinden takip eder.

![VetCare ana sayfası ve klinik hizmetleri](docs/ekranlar/ana-sayfa.png)

## Kullanıcı rolleri

| Rol | Yetkiler |
|---|---|
| Admin | Klinik ve haftalık çalışma saatlerini, hizmet ücret ve sürelerini, hekim profillerini, uzmanlıkları, hizmet bağlantılarını ve müsaitlikleri yönetir. Bekleyen talepleri onaylar veya gerekçe ile reddeder. |
| Veteriner | Kendi programını ve kendisine atanmış talepleri görür. Aktif profil ile kendi taleplerine karar verir. Bitiş saati geçmiş onaylı randevuyu muayene notuyla tamamlar. |
| Üye | Kendi hayvanlarını, aşılarını ve randevularını yönetir. Kendi hayvanlarına ait ret gerekçelerini ve muayene geçmişini görür. |

Normal kayıt sunucuda yalnızca Üye rolü verir. Hekim hesabını Admin oluşturur. Bir hekim profilinin silinmesi Identity hesabını silmez. Hizmet bağlantısı, müsaitlik veya randevu geçmişi bulunan hekim silinemez. Böyle bir profil pasif yapılabilir.

## Teknolojiler ve ortak iş kuralları

- ASP.NET Core MVC, Razor, C#, .NET 10 ve ASP.NET Core Identity
- Entity Framework Core 10, SQLite ve LINQ
- Bootstrap 5, CSS, JavaScript ve jQuery doğrulaması
- JSON REST API ve [ModelContextProtocol.AspNetCore 2.5.0](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore/2.5.0) ile Streamable HTTP

MVC, REST ve MCP aynı [randevu servisini](VetCare/Services/AppointmentService.cs) ve [aşı servisini](VetCare/Services/VaccinationService.cs) kullanır.

- Hekim, seçilen kliniğin aktif hizmetini vermelidir. Hizmetin tamamı hem klinik hem hekim saatlerine sığmalıdır. Başlangıçlar 15 dakikalık aralıklardan ve mevcut randevuların tam bitişlerinden seçilir. Saatler uygulama sunucusunun yerel saatidir.
- Bekleyen ve onaylı randevular aynı hekim veya aynı hayvan için çakışamaz. Son uygunluk kontrolü ve kayıt tek SQLite işlemi içindedir. Ücret, bitiş ve süre sunucuda hesaplanır.
- Yeni talepler **Bekliyor** durumundadır. Üye gelecekteki bekleyen veya onaylı kaydı düzenlediğinde tekrar onay gerekir. Silme işlemi geçmişi koruyarak randevuyu **İptal Edildi** durumuna geçirir. Ret ve iptal saati serbest bırakır.
- Muayene için bulgular zorunludur. Teşhis, tedavi ve kontrol tarihi isteğe bağlıdır. Her randevunun en çok bir muayene notu olabilir.
- Sonraki doz bugünden önceyse gecikmiştir. Bugün ve sonraki 30 gün yaklaşan dozlara dahildir. Daha ileri tarihli ve sonraki dozu belirtilmemiş kayıtlar ayrı gösterilir.

## Kurulum

.NET 10 SDK ve Git gerekir. Aşağıdaki komutlar PowerShell içindir.

```powershell
git clone https://github.com/DenizOzgoren/veteriner-klinik-randevu-sistemi.git
Set-Location veteriner-klinik-randevu-sistemi/VetCare
dotnet restore
dotnet build --no-restore
```

### Yerel ders demosu

İlk kurulumda aşağıdaki komutları `VetCare` klasöründe çalıştırın. İstendiğinde ödev yönergesindeki demo parolasını girin. Parola ekrana yazılmaz ve dosyaya kaydedilmez.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:DOTNET_ENVIRONMENT = "Development"
$env:VetCareDemo__Enabled = "true"
$secret = Read-Host "Ödevde verilen demo parolası" -AsSecureString
try {
    $env:VetCareDemo__Password = [System.Net.NetworkCredential]::new("", $secret).Password
    dotnet run --no-launch-profile --urls http://localhost:5249
} finally {
    $env:VetCareDemo__Password = $null
    $env:VetCareDemo__Enabled = $null
    $secret.Dispose()
}
```

[Uygulamayı açın](http://localhost:5249) ve **b241200064@sakarya.edu.tr** ile giriş yapın. Demo, Development ortamında açıkça etkinleştirildiğinde yalnızca yerel bağlantı kabul eder. Mevcut migration'ları ayrı `VetCare.demo.db` dosyasına uygular. İlk kurulumdan sonra aynı demo modunu parola değişkeni olmadan çalıştırabilirsiniz. Tekrar kurulum mevcut kullanıcıyı yükseltmez ve parolasını değiştirmez. Normal hesapların parola kuralları korunur. Production ortamında demo seçeneğiyle başlatma reddedilir.

### Normal yerel kurulum

Demo seçeneği kapalıyken aşağıdaki komutlar normal SQLite veritabanını kullanır. Mevcut bir veritabanını güncellemeden önce yedek alın.

```powershell
$env:VetCareDemo__Enabled = $null
dotnet tool restore
dotnet ef database update
dotnet run --launch-profile http
```

Yeni bir normal yönetici için ilk başlatmadan önce `VetCareAdmin__Email` ve `VetCareAdmin__Password` ortam değişkenlerini verin. En az 12 karakterli, Identity kurallarına uygun bir parola kullanın. Başlatma sonrasında bu değerleri ortamdan kaldırın. Development ortamında yeni üye onay bağlantısı kaydı başlatan tarayıcıya bir kez gösterilir. Production kullanımı için gerçek bir e-posta göndericisi yapılandırılmalıdır.

### İlk randevu

1. Admin panelinde klinik oluşturun. Klinik detayından açık günü ve çalışma saatlerini kaydedin.
2. Kliniğe aktif bir hizmet, ücret ve dakika cinsinden süre ekleyin.
3. Hekim oluştururken aynı kliniği ve hizmeti seçin. Hekim detayında o gün için klinik saatleri içinde müsaitlik ekleyin.
4. Üye hesabıyla giriş yapın, bir hayvan ekleyin ve **Randevularım → Randevu oluştur** adımlarını izleyin.
5. Admin veya atanmış hekim olarak talebi değerlendirin. Onaylı randevunun bitişinden sonra hekim panelinde **Muayeneyi tamamla** seçeneği açılır.

## Veritabanı ve ER diyagramı

[ApplicationDbContext](VetCare/Data/ApplicationDbContext.cs) ilişkileri ve silme kısıtlarını tanımlar. Diyagramdaki Identity tabloları kullanıcı ve rol ilişkisiyle sınırlandırılmıştır.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : alir
    AspNetRoles ||--o{ AspNetUserRoles : atanir
    AspNetUsers ||--o| Veterinarians : profil
    AspNetUsers ||--o{ Pets : sahip
    Clinics ||--o{ ClinicWorkingHours : acik
    Clinics ||--o{ Services : sunar
    Clinics ||--o{ Veterinarians : calistirir
    Veterinarians ||--o{ VeterinarianServices : verir
    Services ||--o{ VeterinarianServices : eslesir
    Veterinarians ||--o{ VeterinarianAvailabilities : musait
    Pets ||--o{ Vaccinations : asi
    Pets ||--o{ Appointments : hasta
    Veterinarians ||--o{ Appointments : hekim
    Services ||--o{ Appointments : hizmet
    Appointments ||--o| ExaminationNotes : muayene
```

| Tablo | Temel alanlar ve kısıtlar |
|---|---|
| Clinics, ClinicWorkingHours | Klinik bilgileri ve gün bazında çalışma saatleri. Klinik ve gün çifti benzersizdir. |
| Services | Klinik, ad, süre, ücret ve aktiflik. |
| Veterinarians | Klinik, benzersiz Identity kullanıcısı, ad ve uzmanlık. |
| VeterinarianServices | Hekim ve hizmet kimliklerinden oluşan birleşik birincil anahtar. |
| VeterinarianAvailabilities | Hekim, gün, başlangıç ve bitiş. |
| Pets, Vaccinations | Hayvanın sahibi, profil bilgileri, aşı adı, uygulama ve sonraki doz tarihleri. |
| Appointments | Hayvan, hekim, hizmet, başlangıç, bitiş, ücret, süre, durum ve ret gerekçesi. |
| ExaminationNotes | Benzersiz randevu kimliği, bulgular, teşhis, tedavi ve kontrol tarihi. |

## REST API

[API denetleyicisi](VetCare/Controllers/VetCareApiController.cs) Identity oturumu kullanır. Kimlikler oturumdan alınır. Yanıtlarda yalnızca gerekli alanları içeren DTO'lar döner.

| Yöntem ve yol | Yetki | İşlev |
|---|---|---|
| `GET /api/veterinarians` | Üç rol | Aktif hekimler. İsteğe bağlı `clinicId`, `serviceId` ve ad veya uzmanlık için `q`. |
| `GET /api/availability?serviceId=1&date=2026-12-25` | Üç rol | Uygun hekimler ve saatler. `veterinarianId` isteğe bağlıdır. Üye kendi `petId` değerini de verirse hayvanın dolu saatleri çıkarılır. |
| `GET /api/pets/{petId}/vaccinations` | Sahibi | Aşı geçmişi. |
| `GET /api/pets/{petId}/vaccinations/upcoming` | Sahibi | Yaklaşan dozlar. |
| `GET /api/antiforgery` | Üye | Aynı oturumdaki POST istekleri için başlık adı ve CSRF belirteci. |
| `POST /api/appointments` | Üye | JSON gövdesiyle randevu oluşturur. |
| `GET /api/appointments/{id}` | Sahibi | Tek randevunun durum ve ücret bilgisi. |
| `POST /api/mcp-token` | Üye | Geçerli oturum ve CSRF doğrulamasıyla 15 dakikalık MCP erişimi verir. |

### Örnek istek ve yanıt

Üye olarak oturum açtıktan sonra VetCare sayfasının tarayıcı konsolunda aşağıdaki örneği kullanabilirsiniz. Örnek kimlik ve tarihi kendi kayıtlarınıza göre değiştirin. Bu istek gerçek bir randevu oluşturur.

```javascript
const csrf = await (await fetch("/api/antiforgery")).json();
const response = await fetch("/api/appointments", {
  method: "POST",
  headers: {
    "Content-Type": "application/json",
    [csrf.headerName]: csrf.requestToken
  },
  body: JSON.stringify({
    petId: 1, serviceId: 1, veterinarianId: 1,
    date: "2026-12-25", time: "10:00"
  })
});
console.log(response.status, await response.json());
```

Başarı durumunda `201 Created` ve `Location` başlığında oluşturulan kaydın adresi döner. Aşağıdaki örnek 45 dakikalık bir hizmet içindir.

```json
{
  "id": 1,
  "petId": 1,
  "serviceId": 1,
  "veterinarianId": 1,
  "startTime": "2026-12-25T10:00:00",
  "endTime": "2026-12-25T10:45:00",
  "durationMinutes": 45,
  "price": 250.75,
  "status": "Pending"
}
```

Hatalı girdi veya CSRF için `400`, oturum eksikliğinde `401`, rol uyuşmazlığında `403`, bulunamayan veya başka üyeye ait kayıtta `404`, uygunluk çakışmasında `409` döner. GET sorguları başarılıysa `200` döner. Uygun hekim yoksa liste boştur.

## MCP sunucusu ve yapay zekâ araçları

[Sunucudaki araçlar](VetCare/Mcp/VetCareTools.cs) Streamable HTTP üzerinden bir MCP istemcisinden çağrılabilir. Bir dil modeli veya ücretli yapay zekâ hesabı gerekmez. Sunucu durum tutmaz. Her istekte üye yetkisi aranır.

| Araç | Örnek parametreler | Sonuç |
|---|---|---|
| `uygun_saatler` | `{"hizmetId":1,"tarih":"2026-12-25"}` | Hizmete uygun hekimler ve başlangıç saatleri. |
| `asi_takvimi` | `{"hayvanAdi":"Mavi"}` | Üyenin ilgili hayvanının aşı geçmişi ve sonraki doz durumları. Aynı adlı hayvanlar ayrı gösterilir. |
| `randevu_olustur` | `{"hayvanId":1,"hizmetId":1,"veterinerId":1,"tarih":"2026-12-25","saat":"10:00"}` | Üyenin kendi hayvanı için SQLite'a tek bir `Pending` kaydı yazar. |

### Yerel MCP istemcisiyle bağlantı

1. Üye olarak oturum açın. VetCare sayfasının tarayıcı geliştirici konsolunda aşağıdaki kodu çalıştırın. Kod, belirteci konsola yazdırmadan Chrome'un `copy` işleviyle panoya kopyalar.
2. Streamable HTTP destekleyen istemcide `http://localhost:5249/mcp` adresini seçin. `Authorization` başlığına `Bearer` yazın, bir boşluk bırakıp belirteci yapıştırın. Belirteci dosyaya, Git'e veya ekran görüntüsüne kaydetmeyin. Panoyu temizleyin.
3. İstemciden `initialize`, `notifications/initialized` ve `tools/list` adımlarını tamamlayın. `tools/call` ile araç adını ve tabloda gösterilen parametreleri gönderin. Tarih ve kimlikleri yerel veriye uyarlayın. Süre dolarsa yeni belirteç alın.

```javascript
{
  const guard = await (await fetch("/api/antiforgery")).json();
  const reply = await fetch("/api/mcp-token", {
    method: "POST",
    headers: { [guard.headerName]: guard.requestToken }
  });
  if (!reply.ok) throw new Error("Üye oturumunu kontrol edin.");
  copy((await reply.json()).accessToken);
}
```

Sunucu farklı bir tarayıcı kökeninden gelen istekleri reddeder. Aynı kökenden çalışan bir istemci veya tarayıcı dışı bir MCP istemcisi kullanın. Yerel makine dışından HTTPS gerekir.

### Gerçek MCP çağrıları

Aşağıdaki görüntü, geçici SQLite veritabanına bağlı yerel test istemcisinde üç gerçek `tools/call` isteğini ve sunucu yanıtlarını gösterir. Yazma çağrısından sonra randevunun bekleyen durumuyla kaydedildiği ve aynı saatin yeniden alınamadığı doğrulandı.

![Uygun saatler, aşı takvimi ve randevu oluşturma çağrıları](docs/ekranlar/mcp-istemci.png)

## Uygulama ekranları

Görüntüler çalışan ASP.NET Core uygulamasından Chrome ile alınmıştır. Gösterilen kullanıcılar ve klinikler geçici test kayıtlarıdır.

### Admin paneli

![Yönetim modülleri ve bekleyen randevu](docs/ekranlar/admin.png)

### Veteriner paneli

![Hekimin programı, müsaitliği ve karar bekleyen talep](docs/ekranlar/veteriner.png)

### Üye paneli

![Üye işlemleri ve yaklaşan aşı sayısı](docs/ekranlar/uye.png)

### Hayvan profili

![Hayvanın aşı geçmişi ve muayene alanı](docs/ekranlar/hayvan.png)
