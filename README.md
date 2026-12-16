# Veteriner Kliniği Randevu ve Hasta Takip Sistemi + Gömülü MCP Sunucusu

- **Öğrenci Numarası:** `b241210020`
- **Adı Soyadı:** Mehmet Çayan Çelebi
- **Ders Grubu:** 1A
- **GitHub Deposu:** https://github.com/cayan123708/veterinerkliniksistemi

---

## 1. Proje Hakkında

Bu proje, Sakarya Üniversitesi 2026–2027 Güz Dönemi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilmiş tam kapsamlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** ile uygulamaya doğrudan gömülü bir **MCP (Model Context Protocol) Sunucusu** içermektedir.

Sistem üç rol (`Admin`, `Veteriner`, `Uye`) etrafında çalışır:
- **Admin:** Klinik bilgilerini ve çalışma saatlerini, hizmetleri (süre ve ücret dahil), veteriner hekimleri (uzmanlık, verebildikleri hizmetler, haftalık müsaitlik çizelgesi ve şifre sıfırlama dahil), tüm randevuları, aşı kayıtlarını ve ciro raporlarını yönetir.
- **Veteriner:** Yalnızca kendine atanan randevuları görüntüler, onaylar veya reddeder, tamamlanan randevulara muayene notu girer ve evcil hayvanlara aşı kaydı ekler/günceller.
- **Üye (Hayvan Sahibi):** Sisteme kayıt olur, birden fazla evcil hayvanını (opsiyonel fotoğrafla) yönetir, hizmet süresi ve hekim müsaitliği gözetilerek çakışmasız randevu alır, kendi hayvanlarının aşı geçmişini ve muayene notlarını takip eder.

### Mimari İlkeler
- **Tek Doğruluk Kaynağı (Ortak Servis Katmanı):** Randevu çakışma hesabı, müsaitlik aralığı doğrulaması, aşı takvimi, sahiplik/IDOR kontrolleri ve ciro hesaplamaları `Services/` katmanındaki 5 serviste (`IPetService`, `IVetService`, `IAppointmentService`, `IVaccineService`, `IReportService`) toplanmıştır. MVC Controller'ları, REST API uçları ve MCP araçları aynı servis katmanını kullanır.
- **IDOR ve Yetki Koruması:** Bir üye URL üzerindeki `id` parametresini değiştirerek başka bir üyenin evcil hayvanına, aşı takvimine veya randevusuna erişemez (`403 Forbidden` / `404 Not Found`). Aynı izolasyon veterinerler için de uygulanır; bir hekim yalnızca kendine ait randevularda işlem yapabilir.
- **Snapshot (Anlık Görüntü) Tasarımı:** Randevu oluşturulduğu anda hizmetin süresi (`DurationMinutesSnapshot`) ve ücreti (`PriceSnapshot`) randevu kaydına kopyalanır; ileride hizmet fiyatı değişse dahi geçmiş randevular ve ciro raporları etkilenmez.
- **Çift Katmanlı Doğrulama:** Tüm formlarda DataAnnotations + jQuery Unobtrusive Validation ile istemci tarafında, `ModelState.IsValid` + servis iş kuralları ile sunucu tarafında doğrulama yapılır.

---

## 2. Kullanılan Teknolojiler

| Katman | Teknoloji |
| :--- | :--- |
| Framework & Dil | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veritabanı & ORM | SQLite (`veteriner.db`), Entity Framework Core 10 (Code First, Migration), LINQ |
| Kimlik Doğrulama | ASP.NET Core Identity (Rol bazlı yetkilendirme + Cookie & MCP Bearer API Key) |
| Yapay Zekâ Entegrasyonu | `ModelContextProtocol.AspNetCore` (Resmî MCP C# SDK — Streamable HTTP) |
| Ön Yüz | Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery & jQuery Validation |

---

## 3. Klasör Yapısı

```text
veterinerkliniksistemi/
├── VeterinerKlinikSistemi.slnx
├── README.md
├── docs/
│   └── screenshots/                # Rapor ekran görüntüleri
└── VeterinerKlinik/
    ├── Controllers/                # MVC Controller'ları (Account, Home, Clinic, Services, Veterinarians, Pets, Appointments, Vaccines, Reports)
    │   └── Api/                    # REST API Controller'ları (VeterinariansApi, PetsApi, ReportsApi, AppointmentsApi)
    ├── Data/                       # ApplicationDbContext ve DbInitializer (Migration + Seed)
    ├── Mcp/                        # McpApiKeyAuthenticationHandler ve VeterinerMcpTools (3 MCP aracı)
    ├── Migrations/                 # EF Core Code First migration dosyaları
    ├── Models/
    │   ├── Entities/               # Veritabanı varlık sınıfları
    │   ├── ViewModels/             # MVC form ve sayfa modelleri
    │   └── DTOs/                   # REST API ve MCP veri aktarım nesneleri
    ├── Services/
    │   ├── Interfaces/             # Ortak servis arayüzleri
    │   └── Implementations/        # İş kurallarının tek merkezi
    ├── Views/                      # Rol bazlı Bootstrap 5 Razor görünümleri
    ├── api-test.http               # VS Code REST Client örnek test istekleri
    └── Program.cs                  # DI, Identity, Cookie/API 401-403, CORS ve MCP yapılandırması
```

---

## 4. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o| Veterinarians : "UserId (0..1)"
    AspNetUsers ||--o{ Pets : "OwnerId (1..N)"
    Pets ||--o{ VaccineRecords : "PetId (1..N)"
    Pets ||--o{ Appointments : "PetId (1..N)"
    Veterinarians ||--o{ VeterinarianAvailabilities : "VeterinarianId (1..N)"
    Veterinarians ||--o{ VeterinarianServices : "VeterinarianId (1..N)"
    Services ||--o{ VeterinarianServices : "ServiceId (1..N)"
    Veterinarians ||--o{ Appointments : "VeterinarianId (1..N)"
    Services ||--o{ Appointments : "ServiceId (1..N)"

    Clinics {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
    }

    AspNetUsers {
        string Id PK
        string FullName
        string Email UK
        string McpApiKey UK
        string PasswordHash
    }

    Services {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
    }

    Veterinarians {
        int Id PK
        string FullName
        string Specialty
        string UserId FK
    }

    VeterinarianServices {
        int VeterinarianId PK, FK
        int ServiceId PK, FK
    }

    VeterinarianAvailabilities {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }

    Pets {
        int Id PK
        string Name
        string Species
        string Breed
        date BirthDate
        double WeightKg
        string PhotoPath
        string OwnerId FK
    }

    VaccineRecords {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
    }

    Appointments {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime StartTime
        datetime EndTime
        int DurationMinutesSnapshot
        decimal PriceSnapshot
        int Status
        string ExaminationNotes
    }
```

### Temel Tablo ve İlişki Özeti
- **`AspNetUsers` (`ApplicationUser`):** Identity kullanıcı tablosudur. Ek olarak `FullName` ve her kullanıcı için çalışma zamanında rastgele üretilen benzersiz `McpApiKey` alanını barındırır.
- **`Clinics`:** Tek kliniğin ad, adres, telefon ve genel çalışma saatlerini tutar.
- **`Services` & `Veterinarians` & `VeterinarianServices`:** Bir hekim birden fazla hizmet verebildiği ve bir hizmet birden fazla hekim tarafından sunulabildiği için çoka-çok (`N-N`) ilişki bileşik birincil anahtarlı `VeterinarianServices` ara tablosu ile kurulmuştur.
- **`VeterinarianAvailabilities`:** Her hekimin haftanın günlerine göre başlangıç ve bitiş çalışma saatlerini saklar.
- **`Pets` & `VaccineRecords`:** Hayvan sahiplerinin evcil hayvanlarını ve bu hayvanların aşı geçmişini/yaklaşan doz tarihlerini tutar.
- **`Appointments`:** `StartTime` ve `EndTime = StartTime + DurationMinutes` aralıklarıyla çakışma kontrolüne esas oluşturur; `Status` (`Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`), `DurationMinutesSnapshot`, `PriceSnapshot` ve `ExaminationNotes` bilgilerini saklar.

---

## 5. Kurulum ve Çalıştırma

### Gereksinimler
- .NET 10 SDK
- (MCP Inspector testi için) Node.js

### Adımlar
```bash
git clone [https://github.com/cayan123708/veterinerkliniksistemi.git](https://github.com/cayan123708/veterinerkliniksistemi.git)
cd veterinerkliniksistemi/VeterinerKlinik
dotnet restore
dotnet run
```

Uygulama ilk açılışta `DbInitializer.SeedAsync` aracılığıyla SQLite veritabanını (`veteriner.db`) otomatik olarak oluşturur, tüm migration'ları uygular ve örnek başlangıç verilerini yükler. Varsayılan çalışma adresi: `http://localhost:5005`

### Yerel Test / Değerlendirme Hesapları (Seed)
- **Admin:** `b241210020@sakarya.edu.tr` | Şifre: `sau`
- **Veteriner 1:** `ayse.yilmaz@vetklinik.com` | Şifre: `vet123`
- **Veteriner 2:** `mehmet.kaya@vetklinik.com` | Şifre: `vet123`
- **Üye (Pamuk & Karabaş'ın sahibi):** `uye@vetklinik.com` | Şifre: `uye123`

> **Güvenlik Notu:** Depoda hiçbir veritabanı parolası, harici gizli anahtar veya sabit MCP API anahtarı bulunmamaktadır. Her kullanıcının `McpApiKey` değeri yalnızca çalışma zamanında veritabanı oluşturulurken rastgele üretilir ve kullanıcı kendi `/Account/Profile` sayfasından anahtarını görüntüleyip yenileyebilir.

---

## 6. REST API Dokümantasyonu

Tüm REST API uçları `VeterinerKlinik/Controllers/Api/` altında yer alır, Entity yerine yalnızca DTO döndürür ve `/api/*` isteklerinde oturumsuz/yetkisiz durumlarda `302` yönlendirmesi yerine doğrudan `401` / `403` HTTP durum kodlarını üretir.

| Metot | Uç Nokta | Yetki | Açıklama | Durum Kodları |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinarians` | Herkese Açık | Tüm veteriner hekimleri uzmanlık, hizmet ve çalışma saatleriyle listeler | `200` |
| `GET` | `/api/veterinarians/available?serviceId=1&date=2026-12-21` | Herkese Açık | Seçilen hizmet ve tarih için uygun hekimleri ve boş saat dilimlerini döner | `200`, `400`, `404` |
| `GET` | `/api/pets/{petId}/vaccines` | Giriş Yapmış (Sahiplik Kontrollü) | İlgili evcil hayvanın geçmiş ve yaklaşan aşı takvimini döner | `200`, `400`, `401`, `403`, `404` |
| `GET` | `/api/reports/services?startDate=&endDate=` | `Admin` | Hizmet bazlı randevu sayısı ve ciro raporunu LINQ `GroupBy` ile döner (Admin Rapor sayfasında AJAX ile tüketilir) | `200`, `400`, `401`, `403` |
| `GET` | `/api/appointments/{id}` | Giriş Yapmış (Sahiplik/Rol Kontrollü) | Belirli randevunun DTO detayını döner | `200`, `401`, `403`, `404` |
| `POST` | `/api/appointments` | `Uye`, `Admin` | Ortak servis üzerinden çakışma kontrollü yeni randevu oluşturur | `201`, `400`, `401`, `403`, `404`, `409` |

### Örnek İstek ve Cevap

**İstek:**
```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-21 HTTP/1.1
Host: localhost:5005
Accept: application/json
```

**Cevap (`200 OK`):**
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Dr. Ayşe Yılmaz",
    "specialty": "Küçük Hayvan & Dahiliye",
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "durationMinutes": 30,
    "price": 500.00,
    "date": "2026-12-21",
    "workingHours": "09:00-17:00",
    "availableSlots": [
      "09:00",
      "09:30",
      "10:30",
      "11:00",
      "11:30"
    ]
  }
]
```

**Hizmet Bazlı Ciro Raporu Örnek Cevabı (`GET /api/reports/services` — `200 OK`):**
```json
{
  "startDate": null,
  "endDate": null,
  "grandTotalAppointments": 3,
  "grandTotalActiveAppointments": 3,
  "grandTotalCompletedAppointments": 1,
  "grandTotalCompletedRevenue": 500.00,
  "grandTotalActiveRevenue": 1600.00,
  "services": [
    {
      "serviceId": 5,
      "serviceName": "Tıraş ve Bakım",
      "totalAppointments": 1,
      "activeAppointments": 1,
      "completedAppointments": 0,
      "cancelledOrRejectedAppointments": 0,
      "completedRevenue": 0.00,
      "activeRevenue": 750.00
    }
  ]
}
```

---

## 7. MCP (Model Context Protocol) Sunucusu

Uygulama, resmî **`ModelContextProtocol.AspNetCore`** SDK'sı kullanılarak `/mcp` ucunda **Streamable HTTP** taşımasıyla çalışan gömülü bir MCP sunucusu barındırır.

### Yetkilendirme ve Veri İzolasyonu
- `/mcp` ucu, `McpApiKeyAuthenticationHandler` ve `"McpPolicy"` ile korunmaktadır.
- İstemcinin her istekte `Authorization: Bearer <McpApiKey>` başlığını göndermesi zorunludur; anahtar eksik veya geçersizse sunucu `401 Unauthorized` döndürür.
- Her kullanıcının `McpApiKey` değeri profil ekranından (`/Account/Profile`) kopyalanabilir ve tek tıkla yenilenebilir.
- Araçlar kullanıcı ID'sini dışarıdan parametre olarak almaz; doğrulanmış `ClaimsPrincipal` üzerinden okuyup ortak servis katmanına ilettiği için her kullanıcı yalnızca kendi evcil hayvanlarına erişebilir.

### Sunulan MCP Araçları

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `uygun_saatler` | Okuma | `hizmetId` (int), `tarih` (`yyyy-MM-dd`) | Belirli hizmet ve tarihte çalışan hekimleri ve boş saat dilimlerini `IVetService` üzerinden listeler. |
| `asi_takvimi` | Okuma (Kullanıcıya Özel) | `hayvanAdi` (string) | Yalnızca doğrulanmış kullanıcının kendi evcil hayvanına ait geçmiş ve yaklaşan aşıları `IVaccineService` üzerinden döner. |
| `randevu_olustur` | Yazma (Kullanıcıya Özel) | `hayvanAdi` (string), `hizmetId` (int), `veterinerId` (int), `tarihSaat` (`yyyy-MM-dd HH:mm`) | Yetkili kullanıcı adına `Bekliyor` durumunda randevu oluşturur; çalışma saati veya randevu çakışması varsa nedenini açıkça döndürür (`IAppointmentService`). |

### MCP Inspector ile Test
1. Web uygulamasını başlatın (`dotnet run` -> `http://localhost:5005`).
2. Üye hesabıyla giriş yapıp `/Account/Profile` sayfasından `McpApiKey` değerini kopyalayın.
3. Ayrı bir terminalde MCP Inspector'ı çalıştırın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
4. **Transport Type:** `Streamable HTTP`, **URL:** `http://localhost:5005/mcp`, **Header:** `Authorization: Bearer <McpApiKey>` ayarlarıyla bağlanıp `uygun_saatler`, `asi_takvimi` ve `randevu_olustur` araçlarını çalıştırın.

### MCP İstemcisi (MCP Inspector) Ekran Görüntüsü
![MCP Inspector Araç Çağrısı](docs/screenshots/mcp-inspector.png)

---

## 8. Uygulama Ekran Görüntüleri

### Ana Sayfa (Klinik, Hizmetler ve Hekimler)
![Ana Sayfa](docs/screenshots/ana-sayfa.png)

### Admin Paneli — Veteriner Hekim, Hizmet ve Müsaitlik Yönetimi
![Admin Veteriner Yönetimi](docs/screenshots/admin-veteriner.png)

### Üye Paneli — Evcil Hayvan Hasta Dosyası, Aşı Geçmişi ve Muayene Notları
![Evcil Hayvan Detay](docs/screenshots/evcil-hayvan-detay.png)

### Çakışma Kontrollü Randevu Oluşturma Ekranı
![Randevu Oluşturma](docs/screenshots/randevu-olustur.png)

### Admin Paneli — Hizmet Bazlı Randevu ve Ciro Raporu (jQuery / AJAX)
![Admin Ciro Raporu](docs/screenshots/admin-rapor.png)