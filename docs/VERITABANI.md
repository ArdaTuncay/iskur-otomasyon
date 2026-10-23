# Veritabanı Tasarımı

Gereksinimlere (`docs/GEREKSINIMLER.md` §9) göre şemanın **son hâli** (G3). SQL Server, EF Core Code First. 20 Ekim 2026'da onaylandı; Bölüm 6'daki bütün migration'lar uygulandı ve şema bu belgeyle aynıdır (kaynak: `Models/`, `Data/AppDbContext.cs`, `Migrations/`).

**Özet:** 21 tablo. İlk sürümün 12 tablosundan 3'ü aynen kalır, 2'sine küçük kural eklenir, 6'sı değişir, 1'i (`WorkDaySelections`) kalkar; 10 tablo yeni.

## 1. Genel kurallar

- Her tablonun birincil anahtarı (PK) `Id`'dir (int, otomatik artar). Tek istisna `Settings`: anahtarı `Key`.
- Yabancı anahtarlarda (FK) zincirleme silme kapalıdır (`Restrict`). Bir kayıt silinmek istenirse ona bağlı geçmiş kayıtlar engel olur. Öğrenci, plan ve devam kaydı zaten silinmez.
- Tarihler `date`, anlar `datetime2` (UTC saklanır, ekranda yerel saat) türündedir. Durumlar enum'dur, sayı olarak saklanır (Bölüm 4).
- Geçmiş üç yolla korunur:
  1. Atama ve katılım tabloları başlangıç–bitiş tarihlidir; değişince eski satır kapanır, yenisi açılır, eski satır silinmez.
  2. Düzeltme ve değerlendirmeler kendi tablolarında satır satır birikir (`AttendanceCorrections`, `TaskUpdates`).
  3. Diğer bütün değişiklikler `AuditLogs`'a, ilgili öğrenciye bağlı olarak yazılır.
- Hesaplanabilen bilgi saklanmaz: devamsızlık, kalan izin hakkı, aktif/pasif durumu ve raporlar sorguyla üretilir. İstisna olarak, sonradan değişmemesi gereken değerler kayıt anında yazılır: `PlanDays.UnitId`, `Attendances.Hours`, `AbsenceRequests.DurationDays`.
- "…ByUserId" alanları işlemi yapan kullanıcıyı tutar (FK → `Users`). Boşsa işlemi sistem yapmıştır (kurulum, geçiş).

## 2. İlişki diyagramı

Diyagram sade kalsın diye "işlemi yapan kullanıcı" bağlantıları (`DecidedByUserId`, `AssignedByUserId`, `CorrectedByUserId` gibi) çizgi olarak gösterilmedi; hepsi `Users.Id`'ye FK'dir. Tam alan listeleri Bölüm 3'te.

```mermaid
erDiagram
    Departments ||--o{ Students : "bölümün öğrencisi"
    Departments |o--o{ Users : "personelin bölümü"
    Users ||--o| Students : "öğrenci hesabı"
    Students ||--o{ ProgramPeriods : "katılım dönemi"
    Students ||--o{ UnitAssignments : "birim ataması"
    Units ||--o{ UnitAssignments : "atanan birim"
    Students ||--o{ AdvisorAssignments : "danışman ataması"
    Users ||--o{ AdvisorAssignments : "danışman"
    Students ||--o{ Lessons : "ders programı"
    Terms ||--o{ Lessons : "dönemin dersi"
    Terms ||--o{ Holidays : "dönemin tatili"
    Students ||--o{ MonthlyPlans : "aylık plan"
    MonthlyPlans ||--|{ PlanDays : "plan günü"
    Units ||--o{ PlanDays : "çalışılan birim"
    PlanDays ||--o| Attendances : "devam kaydı"
    Attendances ||--o{ AttendanceCorrections : "düzeltme"
    Students ||--o{ AbsenceRequests : "izin talebi"
    Students ||--o{ StudentTasks : "görev"
    StudentTasks ||--o{ TaskUpdates : "değerlendirme"
    Students ||--o{ StudentNotes : "danışman notu"
    Students ||--o{ AbsenceReports : "devamsızlık bildirimi"
    Students |o--o{ AuditLogs : "işlem geçmişi"
    Users |o--o{ AuditLogs : "işlemi yapan"

    Users {
        int Id PK
        int Role
        string LoginNo
        int DepartmentId FK
    }
    Departments {
        int Id PK
        string Name UK
    }
    Units {
        int Id PK
        string Name UK
        int DailyQuota
    }
    Students {
        int Id PK
        int UserId FK, UK
        int DepartmentId FK
        string NationalId UK
        string Iban
    }
    ProgramPeriods {
        int Id PK
        int StudentId FK
        date StartDate
        date EndDate
        int EndKind
    }
    UnitAssignments {
        int Id PK
        int StudentId FK
        int UnitId FK
        date StartDate
        date EndDate
    }
    AdvisorAssignments {
        int Id PK
        int StudentId FK
        int AdvisorUserId FK
        date StartDate
        date EndDate
    }
    Terms {
        int Id PK
        string Name
        date StartDate
        date EndDate
        bool IsActive
    }
    Lessons {
        int Id PK
        int StudentId FK
        int TermId FK
        int DayOfWeek
    }
    Holidays {
        int Id PK
        int TermId FK
        date StartDate
        date EndDate
    }
    MonthlyPlans {
        int Id PK
        int StudentId FK
        int Year
        int Month
        int Status
    }
    PlanDays {
        int Id PK
        int MonthlyPlanId FK
        int UnitId FK
        date WorkDate
        int Shift
    }
    Attendances {
        int Id PK
        int PlanDayId FK, UK
        datetime CheckInAt
        datetime CheckOutAt
        decimal Hours
    }
    AttendanceCorrections {
        int Id PK
        int AttendanceId FK
        int CorrectedByUserId FK
        string Reason
    }
    AbsenceRequests {
        int Id PK
        int StudentId FK
        int Type
        date StartDate
        date EndDate
        int Status
    }
    StudentTasks {
        int Id PK
        int StudentId FK
        int AdvisorUserId FK
        date DueDate
        date CompletedAt
    }
    TaskUpdates {
        int Id PK
        int StudentTaskId FK
        int UserId FK
        bool IsCompleted
    }
    StudentNotes {
        int Id PK
        int StudentId FK
        int AuthorUserId FK
    }
    AbsenceReports {
        int Id PK
        int StudentId FK
        int ReportedByUserId FK
        int Status
    }
    AuditLogs {
        int Id PK
        int UserId FK
        int StudentId FK
        string Action
    }
    Settings {
        string Key PK
        string Value
    }
```

## 3. Tablolar

Etiketler: **Aynı** · **Küçük değişiklik** · **Değişir** · **Yeni** · **Kalkar**. Parantezdeki harf, migration'ın geleceği aşamadır (Bölüm 6).

### 3.1 Kullanıcılar ve öğrenciler

#### Users — Değişir (B)
Sisteme giriş yapan herkes: öğrenci, Fakülte Yönetimi, bölüm başkanı, danışman.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| Role | int (UserRole) | Hayır | Student, Staff, DepartmentHead, Advisor. **Yeni:** son iki değer |
| LoginNo | nvarchar(20) | Hayır | Öğrenci numarası ya da sicil numarası |
| PasswordHash | nvarchar(max) | Hayır | `PasswordHasher` çıktısı, açık şifre saklanmaz |
| FullName | nvarchar(100) | Hayır | Ad soyad |
| Email | nvarchar(100) | Evet | |
| Phone | nvarchar(20) | Evet | Öğrencide ilk kayıtta zorunlu |
| DepartmentId | int | Evet | **Yeni.** FK → Departments. Bölüm başkanı ve danışmanın bölümü (öğrencinin bölümü `Students`'ta) |

Kurallar:
- Öğrenci numarası öğrenciler arasında, sicil numarası personel (Staff, DepartmentHead, Advisor) arasında benzersizdir; iki filtreli benzersiz indeks. **Değişir:** ilk sürümde (Role, LoginNo) ikilisi benzersizdi. Neden: giriş ekranındaki "Personel" sekmesi artık üç rolü birden kapsıyor.
- Bir bölümün tek başkanı olur: `DepartmentId` benzersizdir, yalnızca `Role = DepartmentHead` satırlarında.

#### Departments — Küçük değişiklik (B)
Bölümler (5 tane).

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| Name | nvarchar(100) | Hayır | **Yeni kural:** benzersiz |

#### Units — Küçük değişiklik (B)
Çalışma birimleri (22 tane) ve günlük kontenjanları.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| Name | nvarchar(100) | Hayır | **Yeni kural:** benzersiz (kod bunu zaten kontrol ediyor, artık veritabanı da) |
| DailyQuota | int | Hayır | 1–30 |

#### Students — Değişir (B, C)
Öğrenci profili. Giriş bilgileri bağlı olduğu `Users` satırındadır.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| UserId | int | Hayır | FK → Users, benzersiz |
| DepartmentId | int | Hayır | FK → Departments. Öğrenciyi ekleyen Fakülte Yönetimi seçer, çünkü bölüm başkanının hangi öğrencileri göreceğini bu alan belirler |
| EducationType | int | Hayır | 1. / 2. Öğretim |
| NationalId | nvarchar(11) | Evet | **Yeni.** T.C. kimlik no. İlk kayıtta zorunlu; 11 hane ve kontrol haneleri doğrulanır |
| Iban | nvarchar(26) | Evet | **Yeni.** Boşluksuz "TR" + 24 hane; kontrol hanesi doğrulanır |
| EnrollmentYear | int | Evet | **Yeni.** Kayıt yılı, ilk kayıtta zorunlu |
| RegisteredAt | datetime2 | Evet | **Yeni.** Kayıt formunun tamamlandığı an. Boşsa giriş sonrası önce kayıt formu açılır |
| NotifyReminder | bit | Hayır | Profil > Bildirimler |
| NotifyDecision | bit | Hayır | Profil > Bildirimler |

Kurallar:
- `UserId` benzersiz. `NationalId` benzersiz (boş olmayan satırlarda): aynı kişi iki kez kaydedilemez.
- **Kalkar (C):** `UnitId`. Güncel birim ve geçmişi `UnitAssignments`'ta durur, iki kaynak birbiriyle çelişmesin. B4'te bu alan boş bırakılabilir hâle gelir (birim kayıttan sonra atanır; 12 dosyayı etkilediği için ayrı adım).
- Aktif/pasif için sütun yoktur: öğrencinin açık bir katılım dönemi varsa (`ProgramPeriods.EndDate` boş) aktiftir.

#### ProgramPeriods — Yeni (B)
Öğrencinin İŞKUR programına katılım dönemleri. Programa yeniden katılan öğrenciye yeni satır açılır, eski satırlar kalır.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| StartDate | date | Hayır | Programa başlangıç |
| EndDate | date | Evet | Bitiş. Boşsa devam ediyor, öğrenci aktif |
| EndKind | int (ProgramEndKind) | Evet | Tamamladı / Ayrıldı / İlişik kesildi |
| EndReason | nvarchar(500) | Evet | Bitişin açıklaması; ilişik kesmede karar gerekçesi |
| EndedByUserId | int | Evet | FK → Users: bitişi kaydeden |
| EndedAt | datetime2 | Evet | Bitişin kaydedildiği an |
| CreatedAt | datetime2 | Hayır | |

Kurallar:
- Öğrencinin en fazla bir açık dönemi olur: `StudentId` benzersizdir, yalnızca `EndDate` boş satırlarda.
- İlişik kesme kararı ayrı bir tabloda tutulmaz. Kararın kaydı şudur: `EndKind` = İlişik kesildi, gerekçe, kaydeden kullanıcı ve an. Neden: karar, katılımı bitiren olaydır; aynı bilgiyi iki yerde tutmamak için.

#### UnitAssignments — Yeni (C)
Öğrencinin çalıştığı birim ve birim geçmişi.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| UnitId | int | Hayır | FK → Units |
| StartDate | date | Hayır | |
| EndDate | date | Evet | Boşsa güncel birim |
| AssignedByUserId | int | Evet | FK → Users: atayan (Fakülte Yönetimi) |
| CreatedAt | datetime2 | Hayır | |

Kural: öğrencinin tek güncel birimi olur (`StudentId` benzersiz, `EndDate` boş satırlarda). Birim değişince eski satırın `EndDate`'i dolar, yeni satır açılır.

#### AdvisorAssignments — Yeni (B)
Öğrencinin danışmanı ve danışman geçmişi (doküman §9, ilke 3).

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| AdvisorUserId | int | Hayır | FK → Users (rolü Advisor ya da DepartmentHead) |
| StartDate | date | Hayır | |
| EndDate | date | Evet | Boşsa güncel danışman |
| AssignedByUserId | int | Evet | FK → Users: atayan bölüm başkanı |
| CreatedAt | datetime2 | Hayır | |

Kurallar:
- Öğrencinin tek güncel danışmanı olur (`StudentId` benzersiz, `EndDate` boş satırlarda).
- Danışman öğrencinin bölümünden olmalıdır (`Users.DepartmentId` = `Students.DepartmentId`); bu kontrol kodda yapılır.

### 3.2 Dönem ve takvim

#### Terms — Değişir (C)
Akademik dönem (örn. 2026–2027 Güz). Dersler ve tatiller döneme bağlıdır. Aylık plan döneme bağlı değildir: bir ay iki döneme yayılabilir, bir günün hangi ders programına bakılacağı tarihinden bulunur.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| Name | nvarchar(50) | Hayır | |
| StartDate, EndDate | date | Hayır | |
| IsActive | bit | Hayır | Aynı anda tek aktif dönem (filtreli benzersiz indeks) |
| MidtermStart, MidtermEnd | date | Evet | **Yeni.** Vize dönemi |
| FinalStart, FinalEnd | date | Evet | **Yeni.** Final dönemi |

Sınav günlerinde öğrenci planı boş bırakabilir, yani o haftalarda haftalık en az gün kuralı aranmaz (doküman §4.1, madde 6). Neden `Holidays`'e konmadı: tatil günleri seçilemez ve devamsızlık yazılmaz, sınav günleri ise seçilebilir. Mevcut kod `Holidays`'teki her satırı tatil sayıyor (`WorkDayRules.FindHoliday` ve dört yer daha); sınav dönemini oraya koymak bu kontrolleri bozardı.

#### Lessons — Aynı
Öğrencinin yüklediği haftalık ders programı. Sarı (dersli) günler buradan hesaplanır.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| TermId | int | Hayır | FK → Terms |
| DayOfWeek | int | Hayır | |
| StartTime, EndTime | time | Hayır | |
| Title | nvarchar(100) | Hayır | Ders adı |

#### Holidays — Aynı
Resmî tatil ve muafiyet günleri. Bu günlerde plan yapılamaz, devamsızlık yazılmaz, izin hakkından düşülmez.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| TermId | int | Hayır | FK → Terms |
| Name | nvarchar(100) | Hayır | |
| StartDate, EndDate | date | Hayır | |
| Kind | int (HolidayKind) | Hayır | Resmî tatil / Muafiyet |

#### Settings — Aynı yapı, yeni anahtarlar
Anahtar–değer ayarları (Ayarlar sayfası). Yapı değişmez: `Key` nvarchar(50) PK, `Value` nvarchar(200).

| Anahtar | Varsayılan | Not |
|---|---|---|
| MinDaysPerWeek, MaxDaysPerWeek | 1, 3 | Yarım gün 0,5 sayılır |
| WorkStart, WorkEnd | 09:00, 16:00 | |
| HalfDaySplit | 12:30 | **Yeni (C).** Öğleden önce / öğleden sonra ayrımı |
| PlanOpenDay, PlanCloseDay | 15, 25 | **Yeni (C).** Sonraki ayın planı her ayın bu günleri arasında girilir ve düzeltilir |
| QrRefreshSeconds | 30 | **Değişir (C):** ilk sürümde 60 |
| LateToleranceMinutes | 15 | |
| LeaveAllowanceDays | 10 | **Yeni (D).** İzin hakkı |
| LeaveWarningDays | 2 | **Yeni (D).** Kalan hak bu sayıya inince uyarı |
| AbsenceLimitDays, AbsenceWarningDays | 5, 4 (katılım dönemi başına) | **Yeni (D).** Devamsızlık sınırı ve uyarı eşiği |
| HourlyWage | 100 | **Yeni (H1).** Saatlik ücret, TL (temsili); ödeme listesindeki tutar = çalışma saati × ücret. Migration gerekmez: eksik anahtarı açılışta `SetupSeeder` ekler |
| EmailNotifications, WorkDayReminders | true, true | |
| LastReminderDate | (boş) | Sistem yazar |

### 3.3 Plan ve devam

#### MonthlyPlans — Yeni (C)
Öğrencinin bir aylık çalışma planı. Onay ay bazındadır.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| Year | int | Hayır | |
| Month | int | Hayır | 1–12 |
| Status | int (ApprovalStatus) | Hayır | Bekliyor / Onaylandı / Reddedildi |
| StudentNote | nvarchar(500) | Evet | Dersli gün seçildiyse açıklama; o durumda zorunlu |
| CreatedAt | datetime2 | Hayır | İlk gönderim |
| UpdatedAt | datetime2 | Hayır | Son değişiklik (öğrenci ya da Fakülte Yönetimi) |
| DecidedByUserId | int | Evet | FK → Users |
| DecidedAt | datetime2 | Evet | |
| RejectReason | nvarchar(500) | Evet | Son ret gerekçesi |

Kurallar:
- (`StudentId`, `Year`, `Month`) benzersizdir: her öğrencinin her ay için tek planı olur, önceki ayların planları ayrı satırlarda kalır.
- Gönderme, onay, ret ve her değişiklik `AuditLogs`'a yazılır. Önceki ret gerekçeleri de orada kalır.
- Not plan başına tektir. Neden: doküman tek bir not alanı istiyor; Fakülte Yönetimi tek açıklama okur, hangi günlerin dersli olduğunu `PlanDays` gösterir.
- Taslak durumu yoktur, plan "Onaya Gönder" ile kaydedilir (ilk sürümdeki gibi).

#### PlanDays — Yeni (C), `WorkDaySelections` yerine
Plandaki her çalışma günü.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| MonthlyPlanId | int | Hayır | FK → MonthlyPlans |
| WorkDate | date | Hayır | Gerçek tarih |
| Shift | int (WorkShift) | Hayır | Tam gün / Öğleden önce / Öğleden sonra |
| UnitId | int | Hayır | FK → Units. Plan anındaki birim: kontenjan sayımı ve QR'daki birim kontrolü buna bakar, öğrencinin birimi sonradan değişse de geçmiş bozulmaz |
| HasLessonConflict | bit | Hayır | Plan anında dersle çakışıyor muydu (sarı gün) |

Kurallar:
- (`MonthlyPlanId`, `WorkDate`) benzersiz. `WorkDate` planın ayında olmalıdır (kodda).
- Kontenjan sayımı için (`UnitId`, `WorkDate`) indeksi.
- Devam kaydı olan gün plandan çıkarılamaz (`Attendances` FK'si `Restrict`).

#### Attendances — Değişir (C)
QR ile giriş ve çıkış kaydı. Her plan gününe en fazla bir kayıt.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| PlanDayId | int | Hayır | **Yeni.** FK → PlanDays, benzersiz |
| CheckInAt | datetime2 | Hayır | Giriş anı |
| CheckOutAt | datetime2 | Evet | Çıkış anı |
| IsLate | bit | Hayır | Vardiya başlangıcı + tolerans sonrası giriş |
| HasLessonConflict | bit | Hayır | Giriş anı bir dersin saatine denk geldi |
| Hours | decimal(3,1) | Evet | **Yeni.** Çıkışta yazılır: 7 ya da 3,5 |

Kurallar:
- **Kalkar:** `StudentId`, `WorkDate`, `UnitId`. Neden: üçü de plan gününde var. Devam kaydı plana doğrudan bağlanır, böylece planlanan ile gerçekleşen karşılaştırılabilir (doküman §6).
- `PlanDayId` benzersiz olduğu için aynı öğrenci aynı aralıkta (gün ya da yarım gün) ikinci kayıt oluşturamaz.

#### AttendanceCorrections — Yeni (D)
Yetkilinin devam kaydında yaptığı düzeltmeler (doküman §6: neden ve işlemi yapan kullanıcı).

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| AttendanceId | int | Hayır | FK → Attendances |
| OldCheckInAt, OldCheckOutAt | datetime2 | Evet | Düzeltmeden önceki değerler |
| NewCheckInAt | datetime2 | Hayır | |
| NewCheckOutAt | datetime2 | Evet | |
| Reason | nvarchar(500) | Hayır | Düzeltme nedeni |
| CorrectedByUserId | int | Hayır | FK → Users |
| CreatedAt | datetime2 | Hayır | |

Öğrenci geldiği hâlde QR okutamadıysa düzeltme yeni bir devam kaydı açar; eski değerler boş kalır.

### 3.4 İzin

#### AbsenceRequests — Değişir (D)
İzin, mazeret ve sağlık raporu talepleri.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| Type | int (RequestType) | Hayır | İzin / Mazeret / **Sağlık raporu (yeni)** |
| StartDate, EndDate | date | Hayır | |
| Reason | nvarchar(200) | Hayır | **Yeni.** İzin gerekçesi |
| Description | nvarchar(500) | Evet | **Değişir:** artık isteğe bağlı açıklama |
| AttachmentPath | nvarchar(260) | Evet | Belge (`App_Data` içinde, wwwroot dışında) |
| DurationDays | decimal(4,1) | Hayır | **Yeni.** Aralıktaki planlı çalışma günleri (yarım gün 0,5). Gönderimde hesaplanır, onayda yeniden hesaplanıp sabitlenir |
| Status | int (ApprovalStatus) | Hayır | Bekliyor / Onaylandı / Reddedildi |
| CreatedAt | datetime2 | Hayır | Başvuru tarihi |
| DecidedByUserId | int | Evet | FK → Users: onaylayan |
| DecidedAt | datetime2 | Evet | Onay tarihi |

İzin hakkı sorguyla hesaplanır (tablo yok):
- **Kullanılan:** onaylı İzin ve Mazeret taleplerinin `DurationDays` toplamı.
- **Bekleyen:** bekleyen taleplerin toplamı.
- **Kalan:** `LeaveAllowanceDays` − kullanılan.
- Sağlık raporu toplamı ayrı gösterilir, haktan düşmez. Saat karşılığı = gün × günlük çalışma saati.

### 3.5 Danışman ve görev

#### StudentTasks — Yeni (E)
Danışmanın öğrenciye verdiği görevler.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| AdvisorUserId | int | Hayır | FK → Users: görevi atayan danışman |
| Title | nvarchar(100) | Hayır | |
| Description | nvarchar(1000) | Evet | Görevin açıklaması |
| AssignedAt | date | Hayır | Atanma tarihi |
| DueDate | date | Evet | Hedef tarih |
| CompletedAt | date | Evet | Doluysa Tamamlandı, boşsa Tamamlanmadı |
| CreatedAt | datetime2 | Hayır | |

Durum için ayrı sütun yoktur: `CompletedAt` hem durumu hem "ne zaman tamamlandı" bilgisini verir (doküman §2.3).

#### TaskUpdates — Yeni (E)
Görevle ilgili her değerlendirme ve durum değişikliği.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentTaskId | int | Hayır | FK → StudentTasks |
| UserId | int | Hayır | FK → Users: yazan |
| Note | nvarchar(1000) | Evet | Değerlendirme notu |
| IsCompleted | bit | Hayır | Bu değerlendirmeden sonraki durum |
| CreatedAt | datetime2 | Hayır | |

Her not ve durum değişikliği yeni bir satırdır; eski değerlendirmeler düzenlenmez, silinmez.

#### StudentNotes — Yeni (E)
Danışmanın öğrenci hakkındaki, göreve bağlı olmayan notları. Bölüm başkanı görür.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| AuthorUserId | int | Hayır | FK → Users |
| Text | nvarchar(1000) | Hayır | |
| CreatedAt | datetime2 | Hayır | |

#### AbsenceReports — Yeni (E)
Danışmanın devamsızlık bildirimi ve izlediği yol: danışman → bölüm başkanı → dekanlık.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| StudentId | int | Hayır | FK → Students |
| ReportedByUserId | int | Hayır | FK → Users: bildiren danışman |
| StartDate, EndDate | date | Hayır | Sorunlu günler |
| Description | nvarchar(1000) | Hayır | |
| Status | int (ReportStatus) | Hayır | Bölüm başkanında / Dekanlıkta / Kapatıldı |
| CreatedAt | datetime2 | Hayır | |
| ForwardedByUserId | int | Evet | FK → Users: dekanlığa ileten bölüm başkanı |
| ForwardedAt | datetime2 | Evet | |
| ForwardNote | nvarchar(500) | Evet | |
| ClosedByUserId | int | Evet | FK → Users: kapatan |
| ClosedAt | datetime2 | Evet | |
| CloseNote | nvarchar(500) | Evet | |

Bölüm başkanının ve dekanlığın "Bildirimler" listesi bu tablodur; ayrı bir bildirim tablosu yoktur. E-posta da ayrıca gider.

### 3.6 İşlem geçmişi

#### AuditLogs — Değişir (B)
"Kim neyi ne zaman yaptı" kaydı.

| Alan | Tür | Boş? | Açıklama |
|---|---|---|---|
| Id | int | Hayır | PK |
| UserId | int | Evet | FK → Users: işlemi yapan (boşsa sistem) |
| StudentId | int | Evet | **Yeni.** FK → Students: kaydın ilgili olduğu öğrenci |
| Action | nvarchar(100) | Hayır | |
| Detail | nvarchar(500) | Evet | |
| CreatedAt | datetime2 | Hayır | |

(`StudentId`, `CreatedAt`) indeksi. Öğrencinin işlem geçmişi ve "kişisel verisini kim görüntüledi, kim dışa aktardı" listesi buradan çıkar (doküman §11).

### 3.7 Kalkan tablo

#### WorkDaySelections — Kalkar (C)
Yerine `MonthlyPlans` + `PlanDays` geliyor. Neden: onay artık ay bazında ve günler plana bağlı.

## 4. Enum değerleri

| Enum | Değerler | Kullanan |
|---|---|---|
| UserRole | Student (0), Staff (1), DepartmentHead (2), Advisor (3) | Users.Role. 0 ve 1 değişmez, mevcut kullanıcılar etkilenmez |
| EducationType | First (1), Second (2) | Students |
| ApprovalStatus | Pending, Approved, Rejected | MonthlyPlans, AbsenceRequests |
| RequestType | Leave, Excuse, HealthReport (yeni) | AbsenceRequests |
| HolidayKind | OfficialHoliday, Exemption | Holidays |
| WorkShift (yeni) | Full, Morning, Afternoon | PlanDays |
| ProgramEndKind (yeni) | Completed, Left, Dismissed | ProgramPeriods |
| ReportStatus (yeni) | AtDepartmentHead, AtDean, Closed | AbsenceReports |

## 5. Dokümanla eşleşme

### 5.1 Veri grupları (§9)

| Dokümandaki veri grubu | Tablo |
|---|---|
| Kullanıcılar ve yetkiler | Users (Role, DepartmentId) |
| Öğrenci profilleri | Students |
| Bölümler | Departments |
| Danışman atamaları | AdvisorAssignments |
| İŞKUR programı ve katılım dönemleri | ProgramPeriods (akademik dönem: Terms) |
| Aylık çalışma planları | MonthlyPlans |
| Çalışma günü ve saatleri | PlanDays (Shift) + Settings (saatler) |
| Karekod devam kayıtları | Attendances, AttendanceCorrections |
| İzin talepleri ve izin hareketleri | AbsenceRequests (hareket = onaylı talebin `DurationDays`'i) |
| Görevler ve danışman değerlendirmeleri | StudentTasks, TaskUpdates, StudentNotes |
| Aylık ve yıllık raporlar için ilişkiler | MonthlyPlans (Year, Month) → PlanDays → Attendances; raporlar saklanmaz, sorguyla üretilir |
| İşlem ve değişiklik geçmişi | AuditLogs + tarihli atama ve düzeltme tabloları |

### 5.2 İlkeler (§9, madde 1–8)

| İlke | Nasıl |
|---|---|
| 1. Her kayda benzersiz kimlik | Her tabloda `Id` PK |
| 2. Yıl/ay kayıtları ayırt edilir | Plan (Year, Month) benzersiz; günler gerçek tarih |
| 3. Danışman değişince geçmiş kalır | AdvisorAssignments başlangıç–bitiş tarihli, satır silinmez |
| 4. Önceki aylar üzerine yazılmaz | Her ay ayrı plan satırı; devam kaydı plan gününe bağlı ve silinemez |
| 5. İzin, onay ve düzeltme geçmişi | Kararlar AuditLogs'ta öğrenciye bağlı; düzeltmeler AttendanceCorrections'ta |
| 6. Ayrılan öğrencinin kaydı silinmez | Katılım dönemi kapanır (EndKind), FK'ler `Restrict` |
| 7. Mükerrer kayıt engeli | Benzersiz indeksler: öğrenci no, sicil no, T.C., plan (öğrenci+ay), plan günü, devam (plan günü) |
| 8. Yedekleme ve kurtarma | `yedekle.ps1` (BACKUP … WITH CHECKSUM) ve `geri-yukle.ps1` (asıl veritabanına ya da ayrı bir kopyaya geri yükleme) |

## 6. Aşamalara göre migration'lar

| Aşama | Migration | İçerik |
|---|---|---|
| B1 | `RolesAndProfile` (uygulandı) | Users: yeni rol değerleri, DepartmentId, giriş indeksleri; Departments ve Units ad benzersizliği; Students: NationalId, Iban, EnrollmentYear, RegisteredAt; ProgramPeriods; AdvisorAssignments; AuditLogs.StudentId |
| B4 | `StudentUnitOptional` (uygulandı) | Students.UnitId boş bırakılabilir |
| C1 | `MonthlyPlans` (uygulandı) | MonthlyPlans, PlanDays, UnitAssignments (Students.UnitId'den kopyalanır), Attendances.PlanDayId, Terms vize/final tarihleri |
| C2 | `PlanSwitch` (uygulandı) | WorkDaySelections, Students.UnitId ve Attendances'ın eski sütunları (StudentId, UnitId, WorkDate) kalkar; PlanDayId zorunlu ve tekil. Plan gününe bağlanamayan eski girişler silinir |
| D | `LeaveAllowance` (uygulandı; eski açıklama gerekçeye taşınır, süre plan günlerinden hesaplanır) | AbsenceRequests: Reason, DurationDays, Description isteğe bağlı; AttendanceCorrections |
| E | `AdvisorTasks` (uygulandı) | StudentTasks, TaskUpdates, StudentNotes, AbsenceReports |

F ve G aşamalarında şema değişmedi.

**Geçiş notları:**
- **B1 (yapıldı):** mevcut öğrencilere aktif dönemin başından birer açık katılım dönemi açıldı, böylece aktif kaldılar. `RegisteredAt` boş olduğu için B5'ten sonra ilk girişte kayıt formunu dolduracaklar.
- **C1 (yapıldı):** öğrencilerin mevcut birimi (`Students.UnitId`) migration içinde `UnitAssignments`'a kopyalandı, C2'de sütun kaldırıldı. Bu, şema değil veri kopyalama işidir.
- **C2 (yapıldı):** ilk sürümün gün seçimleri ve plan gününe bağlanamayan devam kayıtları taşınmadı (sadece örnek veriydi); örnek veri seeder'dan yeniden gelir, `kurulum.ps1` veritabanını sıfırdan kurar.
- **D1 (yapıldı):** eski taleplerin açıklaması gerekçeye taşındı, süreleri plan günlerinden hesaplandı.

## 7. Verilen kararlar

Aşamalarda sorulan sorular ve cevapları (ayrıntı ve nedenler `docs/PLAN.md` > Kararlar'da):

- **B:** "Kayıt yılı" üniversiteye kayıt yılıdır. Öğrenci profilde telefon, e-posta ve IBAN'ı değiştirir; T.C., ad, numara, bölüm ve kayıt yılı yalnız Fakülte Yönetimi'nde. Pasif öğrenci giriş yapıp geçmişini görür; plan giremez, QR okutamaz, talep gönderemez.
- **C:** Plan girme günleri ayın 15'i–25'i (Ayarlar). Sonraki ayın planı bu sürede onaylı olsa da düzeltilebilir ve yeniden onaya düşer (`Pending`). Ayın başındaki/sonundaki yarım haftalarda en az gün aranmaz, en fazla günde komşu ayın planı da sayılır; dönem dışındaki günler seçilemez. Birim değişince gönderilmiş planların günleri ve girişler plan anındaki birimde kalır, yeni planlar yeni birime yazılır.
- **D:** Mazeret izin hakkından düşer, sağlık raporu düşmez. İzin hakkı katılım dönemi başına 10 gün (2 gün kala uyarı), devamsızlık sınırı katılım dönemi başına 5 gün (4. günde uyarı). Sağlık raporunda belge zorunlu değil.
- **E:** Öğrenci görevlerini ve durumunu görür, danışman notlarını görmez. Fakülte Yönetimi görev ve notları salt okunur görür; yazan yalnız öğrencinin güncel danışmanıdır.
