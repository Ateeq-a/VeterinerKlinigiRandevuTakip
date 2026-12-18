# VetCare - Veteriner Klinik Yönetim Sistemi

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
│
├── Data/
│   ├── ApplicationDbContext.cs
│   └── ApplicationUser.cs
│
├── DTOs/
│
├── Mcp/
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

## 7. Kurulum ve Çalıştırma

### Gereksinimler

Projeyi çalıştırmak için aşağıdaki yazılımlar gereklidir:

- Visual Studio
- .NET 10 SDK
- Microsoft SQL Server veya SQL Server LocalDB
- Entity Framework Core Tools

### Projenin İndirilmesi

GitHub üzerinden projeyi klonlayın:

```bash
git clone REPOSITORY_URL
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

### Veritabanının Oluşturulması

Projedeki migration dosyaları mevcutsa aşağıdaki komutla veritabanını güncelleyin:

```bash
dotnet ef database update
```

### Paketlerin Yüklenmesi

```bash
dotnet restore
```

### Projenin Çalıştırılması

```bash
dotnet run
```

Uygulama çalıştıktan sonra terminalde gösterilen yerel adres üzerinden web sitesine erişebilirsiniz.

## 8. Yapay Zekâ ve MCP Entegrasyonu

Projede Groq AI API kullanılarak yapay zekâ destekli bir asistan geliştirilmiştir.

Ayrıca Model Context Protocol (MCP) entegrasyonu sayesinde uygulamanın belirli işlevleri MCP araçları aracılığıyla kullanılabilir.

MCP sunucusu `/mcp` endpoint'i üzerinden HTTP transport ile çalışacak şekilde yapılandırılmıştır.

MCP yapılandırması için uygulamanın gerekli API anahtarı ve kullanıcı bilgileri güvenli şekilde ayarlanmalıdır.

## 9. Güvenlik

Projede ASP.NET Core Identity kullanılarak kullanıcı kimlik doğrulama ve rol tabanlı yetkilendirme sağlanmaktadır.

- Kullanıcı parolaları Identity tarafından güvenli şekilde yönetilir.
- Kullanıcı rolleri üzerinden erişim kontrolü sağlanır.
- Veritabanı ilişkilerinde Entity Framework Core kullanılır.
- MCP erişimi için kimlik doğrulama mekanizmaları uygulanır.
- API anahtarları ve gizli bilgiler GitHub üzerinde paylaşılmamalıdır.

## 10. Geliştirici

**Proje Adı:** Veteriner Klinik Randevu Takip Sistemi (VetCare)

**Proje Türü:** Web Tabanlı Veteriner Klinik Yönetim Sistemi

**Programlama Dili:** C#

**Platform:** ASP.NET Core MVC

**Veritabanı:** Microsoft SQL Server

---

© 2026 VetCare - Veteriner Klinik Yönetim Sistemi.