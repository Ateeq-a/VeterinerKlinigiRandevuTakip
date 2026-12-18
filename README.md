# VetCare - Veteriner Klinik Yönetim Sistemi

**Öğrenci Numarası:** B231200569

**Adı Soyadı:** ATEIK AHMED MUBARAK HESN

**GitHub:** https://github.com/Ateeq-a/VeterinerKlinigiRandevuTakip

---

## 1. Proje Hakkında

VetCare, veteriner kliniklerinin günlük operasyonlarını dijital ortamda yönetmek için geliştirilmiş web tabanlı bir Veteriner Klinik Yönetim Sistemidir.

Sistem, evcil hayvan sahiplerinin hayvanlarını kaydetmelerine, veteriner randevusu oluşturmalarına ve aşı geçmişlerini takip etmelerine olanak sağlar. Ayrıca klinik yöneticileri veterinerleri, hizmetleri ve çalışma saatlerini tek bir platform üzerinden yönetebilir.

Projenin temel amacı, veteriner kliniklerinde randevu ve hasta yönetimini kolaylaştırmak, zaman kaybını azaltmak ve hayvan sahiplerine daha iyi bir hizmet sunmaktır.

## 2. Projenin Özellikleri

### Kullanıcı Yönetimi
- Kullanıcı kaydı ve giriş sistemi.
- ASP.NET Core Identity ile kimlik doğrulama.
- Rol tabanlı yetkilendirme.
- Admin, Veterinarian ve Member rolleri.

### Evcil Hayvan Yönetimi
- Yeni evcil hayvan ekleme.
- Hayvan bilgilerini görüntüleme.
- Hayvan bilgilerini güncelleme.
- Evcil hayvan kayıtlarını silme.
- Hayvan türü, cinsi, doğum tarihi ve ağırlık bilgilerinin yönetimi.

### Veteriner Yönetimi
- Veteriner profillerinin oluşturulması.
- Uzmanlık alanlarının tanımlanması.
- Veteriner iletişim bilgilerinin yönetimi.
- Veterinerlerin klinikle ilişkilendirilmesi.
- Veteriner hesaplarının yönetimi.

### Randevu Yönetimi
- Yeni randevu oluşturma.
- Mevcut randevuları görüntüleme.
- Randevu bilgilerini güncelleme.
- Randevu iptali.
- Randevu durumlarının takibi.
- Veteriner, hizmet ve uygun zaman seçimi.

### Hizmet Yönetimi
- Veterinerlik hizmetlerinin tanımlanması.
- Hizmet açıklamalarının yönetimi.
- Hizmet sürelerinin belirlenmesi.
- Hizmet fiyatlarının belirlenmesi.
- Veterinerlere hizmet atanması.

### Çalışma Saatleri ve Uygunluk Yönetimi
- Kliniğin haftalık çalışma saatlerinin belirlenmesi.
- Kapalı günlerin tanımlanması.
- Veterinerlerin haftalık çalışma programlarının oluşturulması.
- Veteriner uygunluk saatlerinin yönetilmesi.
- Klinik ve veteriner çalışma saatlerinin uyumlu şekilde yönetilmesi.

### Aşı Takibi
- Evcil hayvanların aşı kayıtlarının oluşturulması.
- Uygulanan aşıların kaydedilmesi.
- Aşı uygulama tarihinin takibi.
- Bir sonraki aşı tarihinin kaydedilmesi.

### Yapay Zekâ Asistanı
- Groq AI API entegrasyonu.
- Kullanıcılara yapay zekâ destekli veteriner asistanı sunulması.
- MCP (Model Context Protocol) sunucu entegrasyonu.
- Veteriner kliniği işlemleri için MCP araçlarının kullanılması.

### REST API
- Evcil hayvan kayıtlarının API üzerinden görüntülenmesi.
- Yeni evcil hayvan kaydı oluşturulması.
- Evcil hayvan bilgilerinin güncellenmesi.
- Evcil hayvan kayıtlarının silinmesi.
- API üzerinden veri doğrulama ve filtreleme işlemleri.
- HTTP durum kodlarının kullanılması.
- Kimlik doğrulama ve Anti-Forgery güvenlik kontrolleri.

## 3. Kullanılan Teknolojiler

| Teknoloji | Kullanım Amacı |
|---|---|
| C# | Programlama dili |
| ASP.NET Core MVC | Web uygulaması geliştirme |
| .NET 10 | Uygulama platformu |
| Entity Framework Core | ORM ve veritabanı işlemleri |
| Microsoft SQL Server | Veritabanı yönetimi |
| ASP.NET Core Identity | Kullanıcı kimlik doğrulama |
| HTML5 | Sayfa yapısı |
| CSS3 | Tasarım ve stil |
| JavaScript | İstemci tarafı işlemler |
| REST API | Uygulama programlama arayüzü |
| Groq AI API | Yapay zekâ entegrasyonu |
| Model Context Protocol (MCP) | Yapay zekâ ve uygulama araçları entegrasyonu |

## 4. Proje Klasör Yapısı

```text
VeterinerKlinigiRandevuTakip/
│
├── Areas/
│   └── Identity/
│
├── Controllers/
│   ├── Api/
│   ├── AdminController.cs
│   └── ...
│
├── Data/
│   ├── ApplicationDbContext.cs
│   └── ApplicationUser.cs
│
├── DTOs/
│
├── Mcp/
│   └── VeterinaryClinicMcpTools.cs
│
├── Models/
│   ├── Appointment.cs
│   ├── Clinic.cs
│   ├── ClinicWorkingHour.cs
│   ├── Pet.cs
│   ├── Service.cs
│   ├── VaccineRecord.cs
│   ├── Veterinarian.cs
│   ├── VeterinarianAvailability.cs
│   └── VeterinarianService.cs
│
├── Services/
│
├── Views/
│
├── wwwroot/
│
├── docs/
│   └── screenshots/
│
├── Program.cs
├── appsettings.json
├── README.md
└── .gitignore
```

## 5. Veritabanı ER Diyagramı

Aşağıdaki ER diyagramı, sistemde kullanılan temel tabloları, alanları ve tablolar arasındaki ilişkileri göstermektedir.

```mermaid
erDiagram
    ASPNET_USERS {
        string Id PK
        string UserName
        string Email
        string PhoneNumber
    }

    ASPNET_ROLES {
        string Id PK
        string Name
    }

    ASPNET_USER_ROLES {
        string UserId PK, FK
        string RoleId PK, FK
    }

    CLINIC {
        int Id PK
        string Name
        string Address
        string PhoneNumber
        string Email
        bool IsActive
    }

    VETERINARIAN {
        int Id PK
        string FullName
        string Specialization
        string PhoneNumber
        string Email
        int ClinicId FK
        string IdentityUserId FK
        bool IsActive
    }

    SERVICE {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        int ClinicId FK
        bool IsActive
    }

    PET {
        int Id PK
        string Name
        string Species
        string Breed
        datetime BirthDate
        decimal WeightKg
        string PhotoPath
        string OwnerId FK
    }

    APPOINTMENT {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime AppointmentDate
        int DurationMinutes
        decimal Price
        string Status
        string ExaminationNote
    }

    VACCINE_RECORD {
        int Id PK
        int PetId FK
        string VaccineName
        datetime DateAdministered
        datetime NextDoseDate
    }

    CLINIC_WORKING_HOUR {
        int Id PK
        int ClinicId FK
        int DayOfWeek
        time OpeningTime
        time ClosingTime
        bool IsClosed
    }

    VETERINARIAN_AVAILABILITY {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsAvailable
    }

    VETERINARIAN_SERVICE {
        int Id PK
        int VeterinarianId FK
        int ServiceId FK
    }

    ASPNET_USERS ||--o{ PET : owns
    ASPNET_USERS o|--o| VETERINARIAN : linked_account

    ASPNET_USERS ||--o{ ASPNET_USER_ROLES : assigned
    ASPNET_ROLES ||--o{ ASPNET_USER_ROLES : contains

    CLINIC ||--o{ VETERINARIAN : employs
    CLINIC ||--o{ SERVICE : offers
    CLINIC ||--o{ CLINIC_WORKING_HOUR : defines

    VETERINARIAN ||--o{ VETERINARIAN_AVAILABILITY : has
    VETERINARIAN ||--o{ VETERINARIAN_SERVICE : provides
    SERVICE ||--o{ VETERINARIAN_SERVICE : assigned_to

    PET ||--o{ APPOINTMENT : books
    VETERINARIAN ||--o{ APPOINTMENT : handles
    SERVICE ||--o{ APPOINTMENT : selected_for

    PET ||--o{ VACCINE_RECORD : receives
```

## 6. Veritabanı İlişkileri

Sistemde Entity Framework Core kullanılarak aşağıdaki ilişkiler oluşturulmuştur:

- Bir klinikte birden fazla veteriner çalışabilir.
- Bir klinik birden fazla hizmet sunabilir.
- Bir kliniğin haftanın farklı günleri için çalışma saatleri bulunabilir.
- Bir veterinerin haftalık uygunluk kayıtları bulunabilir.
- Veterinerler birden fazla hizmet verebilir.
- Bir hizmet birden fazla veterinere atanabilir.
- Bir evcil hayvanın birden fazla randevusu olabilir.
- Bir veteriner birden fazla randevuyu yönetebilir.
- Bir hizmet birden fazla randevuda seçilebilir.
- Bir evcil hayvanın birden fazla aşı kaydı olabilir.
- Kullanıcılar birden fazla evcil hayvan kaydına sahip olabilir.
- Veteriner profilleri isteğe bağlı olarak bir Identity hesabına bağlanabilir.

## 7. REST API Dokümantasyonu

Projede ASP.NET Core Web API kullanılarak uygulamanın temel işlemlerini gerçekleştiren API controller yapısı oluşturulmuştur.

### 7.1 API Endpoint'leri

#### Pets API

Base Route: `/api/pets`

| HTTP Method | Endpoint | Açıklama |
|---|---|---|
| GET | `/api/pets` | Kullanıcının evcil hayvanlarını listeler. |
| GET | `/api/pets/{id}` | Belirli bir evcil hayvanın bilgilerini getirir. |
| POST | `/api/pets` | Yeni evcil hayvan oluşturur. |
| PUT | `/api/pets/{id}` | Evcil hayvan bilgilerini günceller. |
| DELETE | `/api/pets/{id}` | Evcil hayvan kaydını siler. |

#### Security API

Base Route: `/api/security`

| HTTP Method | Endpoint | Açıklama |
|---|---|---|
| GET | `/api/security/csrf-token` | CSRF doğrulama token'ı oluşturur. |

### 7.2 API Özellikleri

- API controller'larında `[ApiController]` kullanılmıştır.
- Yetkisiz erişimi önlemek için `[Authorize]` uygulanmıştır.
- Kullanıcılar yalnızca kendi evcil hayvan kayıtlarına erişebilir.
- Veri doğrulama işlemleri Data Annotations ve ModelState üzerinden gerçekleştirilir.
- POST, PUT ve DELETE işlemlerinde Anti-Forgery doğrulaması uygulanır.
- Başarılı kayıt işlemlerinde HTTP 201 Created yanıtı döndürülür.
- Başarılı silme işlemlerinde HTTP 204 No Content yanıtı döndürülür.
- İlgili kayıt bulunamadığında HTTP 404 Not Found yanıtı döndürülür.
- İlişkili randevu veya aşı kaydı bulunan hayvanların silinmesi HTTP 409 Conflict ile engellenir.

### 7.3 API İstek ve Yanıt Örneği

Yeni evcil hayvan oluşturmak için:

```http
POST /api/pets
Content-Type: application/json
```

Örnek JSON isteği:

```json
{
    "name": "Luna",
    "species": "Cat",
    "breed": "Persian",
    "birthDate": "2023-05-14T00:00:00",
    "weightKg": 4.5
}
```

Başarılı işlemde HTTP 201 Created yanıtı döndürülür.

Örnek yanıt:

```json
{
    "id": 1,
    "name": "Luna",
    "species": "Cat",
    "breed": "Persian",
    "birthDate": "2023-05-14T00:00:00",
    "weightKg": 4.5,
    "photoPath": null
}
```

API işlemleri kimlik doğrulaması ve Anti-Forgery koruması kapsamında gerçekleştirilir.

## 8. Yapay Zekâ ve MCP Entegrasyonu

Projede Groq AI API kullanılarak yapay zekâ destekli bir asistan geliştirilmiştir.

Ayrıca Model Context Protocol (MCP) entegrasyonu sayesinde uygulamanın belirli işlevleri MCP araçları aracılığıyla kullanılabilir.

MCP sunucusu `/mcp` endpoint'i üzerinden HTTP transport ile çalışacak şekilde yapılandırılmıştır.

MCP araçları `VeterinaryClinicMcpTools.cs` dosyasında tanımlanmıştır.

### 8.1 MCP Araçları

Projede üç MCP aracı bulunmaktadır.

#### 1. get_available_slots

Seçilen hizmet ve tarih için uygun veterinerleri ve randevu saatlerini getirir.

Parametreler:
- serviceId: Hizmetin ID numarası.
- date: Randevu tarihi (yyyy-MM-dd).

Özellikleri:
- Uygun veterinerleri listeler.
- Uygun randevu saatlerini getirir.
- Veri okuma işlemi gerçekleştirir.

#### 2. get_vaccination_schedule

Giriş yapmış kullanıcının evcil hayvanına ait aşı geçmişini ve yaklaşan aşı tarihlerini getirir.

Parametre:
- petName: Evcil hayvanın adı.

Özellikleri:
- Aşı geçmişini listeler.
- Sonraki aşı tarihlerini gösterir.
- Kullanıcının kendi evcil hayvan verilerini kullanır.

#### 3. create_appointment

Giriş yapmış kullanıcının evcil hayvanı için yeni randevu oluşturur.

Parametreler:
- petId: Evcil hayvan ID numarası.
- veterinarianId: Veteriner ID numarası.
- serviceId: Hizmet ID numarası.
- appointmentDate: Randevu tarihi ve saati.

Özellikleri:
- Yeni randevu oluşturur.
- Randevuyu giriş yapmış kullanıcının evcil hayvanıyla ilişkilendirir.
- Yeni randevu Pending durumunda oluşturulur.

### 8.2 MCP Testleri

MCP araçları MCP Inspector üzerinden test edilmiştir.

| MCP Aracı | Test |
|---|---|
| get_available_slots | Uygun randevu saatlerini getirme |
| get_vaccination_schedule | Aşı geçmişini getirme |
| create_appointment | Yeni randevu oluşturma |

Üç MCP aracının da test işlemleri gerçekleştirilmiştir.

## 9. Güvenlik

Projede ASP.NET Core Identity kullanılarak kullanıcı kimlik doğrulama ve rol tabanlı yetkilendirme sağlanmaktadır.

- Kullanıcı parolaları Identity tarafından güvenli şekilde yönetilir.
- Kullanıcı rolleri üzerinden erişim kontrolü sağlanır.
- API işlemlerinde yetkilendirme kontrolü uygulanır.
- Kullanıcılar yalnızca kendi evcil hayvan kayıtlarına erişebilir.
- Veritabanı işlemlerinde Entity Framework Core kullanılır.
- API yazma işlemlerinde Anti-Forgery koruması uygulanır.
- MCP araçlarında kimlik doğrulama kontrolü uygulanır.
- API anahtarları ve gizli bilgiler GitHub üzerinde paylaşılmamalıdır.

## 10. Kurulum ve Çalıştırma

### Gereksinimler

Projeyi çalıştırmak için aşağıdaki yazılımlar gereklidir:

- Visual Studio
- .NET 10 SDK
- Microsoft SQL Server veya SQL Server LocalDB
- Entity Framework Core Tools
- Git

### Projenin İndirilmesi

GitHub üzerinden projeyi klonlayın:

```bash
git clone https://github.com/Ateeq-a/VeterinerKlinigiRandevuTakip.git
```

Proje klasörüne girin:

```bash
cd VeterinerKlinigiRandevuTakip
```

### Veritabanı Bağlantısı

`appsettings.json` dosyasındaki `DefaultConnection` bağlantı ayarını kendi SQL Server ortamınıza göre yapılandırın.

Örnek:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=VetCareDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

Mevcut bağlantı ayarınız çalışıyorsa değiştirmeniz gerekmez.

### Paketlerin Yüklenmesi

```bash
dotnet restore
```

### Veritabanının Güncellenmesi

```bash
dotnet ef database update
```

### Projenin Çalıştırılması

```bash
dotnet run
```

Uygulama çalıştıktan sonra terminalde gösterilen yerel adres üzerinden web sitesine erişebilirsiniz.

## 11. Ekran Görüntüleri ve Test Kanıtları

Bu bölümde projenin veritabanı yapısını, MCP araçlarının test sonuçlarını, REST API işlemlerini ve web uygulamasının kullanıcı arayüzünü gösteren ekran görüntüleri yer almaktadır.

### 11.1 Veritabanı

#### Database ER Diagram

![Database ER Diagram](docs/screenshots/database-er-diagram.png)

#### Database Tables

![Database Tables](docs/screenshots/database-tables.png)

### 11.2 MCP Tools Testleri

#### get_available_slots

![Available Slots Test](docs/screenshots/mcp-available-slots.png)

#### create_appointment

![Create Appointment Test](docs/screenshots/mcp-create-appointment.png)

#### get_vaccination_schedule

![Vaccination Schedule Test](docs/screenshots/mcp-vaccination-schedule.png)

### 11.3 REST API Testleri

#### Pets API

![Pets API](docs/screenshots/rest-api-pets.png)

#### Appointments API

![Appointments API](docs/screenshots/rest-api-appointments.png)

#### Vaccine Records API

![Vaccine Records API](docs/screenshots/rest-api-vaccine-records.png)

### 11.4 Web Application Screenshots

#### Home Page

![Home Page](docs/screenshots/ui-home.png)

#### Login Page

![Login Page](docs/screenshots/ui-login.png)

#### Admin Dashboard

![Admin Dashboard](docs/screenshots/ui-admin-dashboard.png)

#### My Pets

![My Pets](docs/screenshots/ui-my-pets.png)

#### Create New Pet

![Create New Pet](docs/screenshots/ui-create-pet.png)

#### Appointments

![Appointments](docs/screenshots/ui-appointments.png)

#### Vaccinations

![Vaccinations](docs/screenshots/ui-vaccinations.png)

## 12. Geliştirici

**Proje Adı:** Veteriner Klinik Randevu Takip Sistemi (VetCare)

**Proje Türü:** Web Tabanlı Veteriner Klinik Yönetim Sistemi

**Programlama Dili:** C#

**Platform:** ASP.NET Core MVC

**Framework:** .NET 10

**Veritabanı:** Microsoft SQL Server

**GitHub:** https://github.com/Ateeq-a/VeterinerKlinigiRandevuTakip

---

© 2026 VetCare - Veteriner Klinik Yönetim Sistemi.