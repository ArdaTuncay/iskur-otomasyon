# 2. Veritabanı Tasarımı

Teknoloji Fakültesi İŞKUR Öğrenci Çalışma Takip Otomasyonu · 2026–2027 Güz · Arda Tuncay

Veriler SQL Server'da ilişkisel olarak tutulur. Şema Entity Framework Core ile kod üzerinden tanımlanır (Code First) ve sekiz migration ile kurulur. Elle SQL ile şema değiştirilmez.

**Son şema:** 21 tablo, 21 birincil anahtar, 35 yabancı anahtar, 14 benzersiz indeks.
- Tam betik (CREATE TABLE, PK, FK, indeksler): [veritabani/sema.sql](veritabani/sema.sql)
- Bütün alanların açıklaması: [docs/VERITABANI.md](../docs/VERITABANI.md)

## 2.1 Tasarım ilkeleri

- **Anahtarlar:** her tablonun birincil anahtarı `Id`'dir (otomatik artan tamsayı). Tek istisna `Settings`; onun anahtarı `Key`'dir.
- **Silme yok:** yabancı anahtarlarda zincirleme silme kapalıdır (`ON DELETE NO ACTION`). Bir kaydın geçmişi varken o kayıt silinemez.
- **Geçmiş korunur:**
  - Ayrılan öğrenci silinmez, katılım dönemi kapatılır (`ProgramPeriods`).
  - Birim ve danışman atamaları başlangıç ve bitiş tarihiyle saklanır (`UnitAssignments`, `AdvisorAssignments`).
  - Plan kararları, devam düzeltmeleri ve izin kararları kimin, ne zaman yaptığıyla tutulur.
  - Önemli işlemler `AuditLogs` tablosuna yazılır.
- **Tarih ve saat:** çalışma ve izin tarihleri gerçek tarih (`date`) olarak tutulur, hafta ya da gün adı olarak değil. Zaman damgaları UTC'dir (`datetime2`). Durumlar ve türler sayı olarak saklanır (enum).
- **Hesaplanan değer tabloda tutulmaz:** devamsızlık, kalan izin hakkı ve saat toplamları her seferinde kurallarla sorgudan hesaplanır. Böylece tek doğru kaynak vardır, sayılar birbirini tutar.
- **Genişlemeye uygunluk:** yeni modül yeni tablo ve yeni migration demektir. Sistem iki rolden dört role, haftalık seçimden aylık plana bu yolla geçti, mevcut kayıtlar korundu. Yıl ve ay alanları sayesinde geçmiş yıllar aynı tablolardan sorgulanır.

## 2.2 ER diyagramı

Tablolar arası ilişkiler (`||--o{` bire çok, `||--o|` bire bir, isteğe bağlı):

![ER diyagramı: ilişkiler](diyagramlar/er-iliskiler.png)

Tablolar, anahtarları ve önemli alanları:

![ER diyagramı: tablolar](diyagramlar/er-tablolar.png)

Diyagramın kaynağı [diyagramlar/er-diyagrami.html](diyagramlar/er-diyagrami.html) dosyasındadır (tarayıcıda yakınlaştırılabilir). `Users`'a giden "işlemi yapan kullanıcı" anahtarları diyagram kalabalık olmasın diye çizilmedi; hepsi 2.4'te listelidir. Bunlar: karar veren, atayan, düzelten, yazan.

## 2.3 Tablolar ve alanlar

**Kullanıcı ve öğrenci**

| Tablo | Ne tutar | Önemli alanlar |
|---|---|---|
| `Users` | Bütün kullanıcılar (öğrenci ve personel) | `Role` (0 Öğrenci, 1 Fakülte Yönetimi, 2 Bölüm Başkanı, 3 Danışman), `LoginNo`, `PasswordHash`, `FullName`, `Email`, `Phone`, `DepartmentId` |
| `Departments` | Bölümler | `Name` |
| `Students` | Öğrenci profili ve kayıt formu | `UserId`, `DepartmentId`, `EducationType`, `NationalId`, `Iban`, `EnrollmentYear`, `RegisteredAt`, bildirim tercihleri |
| `ProgramPeriods` | Programa katılım dönemleri, aktif/pasif durumu | `StartDate`, `EndDate`, `EndKind` (Tamamladı / Ayrıldı / İlişik kesildi), `EndReason`, `EndedByUserId` |
| `Units` | Çalışılan birimler | `Name`, `DailyQuota` |
| `UnitAssignments` | Birim atama geçmişi | `StudentId`, `UnitId`, `StartDate`, `EndDate`, `AssignedByUserId` |
| `AdvisorAssignments` | Danışman atama geçmişi | `StudentId`, `AdvisorUserId`, `StartDate`, `EndDate`, `AssignedByUserId` |

**Dönem, takvim ve ayarlar**

| Tablo | Ne tutar | Önemli alanlar |
|---|---|---|
| `Terms` | Akademik dönemler ve sınav tarihleri | `Name`, `StartDate`, `EndDate`, `IsActive`, `MidtermStart/End`, `FinalStart/End` |
| `Holidays` | Resmî tatil ve muafiyet günleri | `TermId`, `Name`, `StartDate`, `EndDate`, `Kind` |
| `Lessons` | Öğrencinin ders programı | `StudentId`, `TermId`, `DayOfWeek`, `StartTime`, `EndTime`, `Title` |
| `Settings` | Ayarlar (anahtar–değer) | `Key`, `Value`: haftalık gün sınırları, çalışma saatleri, plan girme günleri, QR süresi, izin hakkı, devamsızlık sınırı, günlük ücret |

**Aylık plan ve devam**

| Tablo | Ne tutar | Önemli alanlar |
|---|---|---|
| `MonthlyPlans` | Öğrencinin bir aylık planı | `StudentId`, `Year`, `Month`, `Status` (0 Bekliyor, 1 Onaylandı, 2 Reddedildi), `StudentNote`, `CreatedAt`, `UpdatedAt`, `DecidedByUserId`, `DecidedAt`, `RejectReason` |
| `PlanDays` | Plandaki çalışma günleri | `MonthlyPlanId`, `WorkDate`, `Shift` (0 tam gün, 1 öğleden önce, 2 öğleden sonra), `UnitId` (plan anındaki birim), `HasLessonConflict` |
| `Attendances` | QR ile giriş ve çıkış | `PlanDayId`, `CheckInAt`, `CheckOutAt`, `Hours`, `IsLate`, `HasLessonConflict` |
| `AttendanceCorrections` | Yetkilinin devam düzeltmeleri | `AttendanceId`, eski ve yeni giriş/çıkış, `Reason`, `CorrectedByUserId` |

**İzin, danışman ve görev**

| Tablo | Ne tutar | Önemli alanlar |
|---|---|---|
| `AbsenceRequests` | İzin, mazeret, sağlık raporu talepleri | `StudentId`, `Type`, `StartDate`, `EndDate`, `Reason`, `Description`, `DurationDays`, `Status`, `DecidedByUserId`, `DecidedAt` |
| `StudentTasks` | Danışmanın verdiği görevler | `StudentId`, `AdvisorUserId`, `Title`, `Description`, `AssignedAt`, `DueDate`, `CompletedAt` |
| `TaskUpdates` | Görev değerlendirmeleri (silinmez) | `StudentTaskId`, `UserId`, `Note`, `IsCompleted`, `CreatedAt` |
| `StudentNotes` | Danışmanın tarihli notları | `StudentId`, `AuthorUserId`, `Text`, `CreatedAt` |
| `AbsenceReports` | Devamsızlık bildirimi (danışman → bölüm başkanı → dekanlık) | `StudentId`, `ReportedByUserId`, tarih aralığı, `Status`, iletme ve kapatma bilgisi |

**Denetim**

| Tablo | Ne tutar | Önemli alanlar |
|---|---|---|
| `AuditLogs` | İşlem kayıtları: ayar değişikliği, karar, kişisel veri görüntüleme ve dışa aktarma | `UserId`, `StudentId`, `Action`, `Detail`, `CreatedAt` |

## 2.4 Birincil ve yabancı anahtarlar

- **Birincil anahtar:** 20 tabloda `Id` (int, IDENTITY), `Settings`'te `Key` (nvarchar(50)).
- **Yabancı anahtarlar (35):**

| Tablo | Yabancı anahtar → başvurduğu tablo |
|---|---|
| `Users` | `DepartmentId` → `Departments` |
| `Students` | `UserId` → `Users`, `DepartmentId` → `Departments` |
| `ProgramPeriods` | `StudentId` → `Students`, `EndedByUserId` → `Users` |
| `UnitAssignments` | `StudentId` → `Students`, `UnitId` → `Units`, `AssignedByUserId` → `Users` |
| `AdvisorAssignments` | `StudentId` → `Students`, `AdvisorUserId` → `Users`, `AssignedByUserId` → `Users` |
| `Holidays` | `TermId` → `Terms` |
| `Lessons` | `StudentId` → `Students`, `TermId` → `Terms` |
| `MonthlyPlans` | `StudentId` → `Students`, `DecidedByUserId` → `Users` |
| `PlanDays` | `MonthlyPlanId` → `MonthlyPlans`, `UnitId` → `Units` |
| `Attendances` | `PlanDayId` → `PlanDays` |
| `AttendanceCorrections` | `AttendanceId` → `Attendances`, `CorrectedByUserId` → `Users` |
| `AbsenceRequests` | `StudentId` → `Students`, `DecidedByUserId` → `Users` |
| `StudentTasks` | `StudentId` → `Students`, `AdvisorUserId` → `Users` |
| `TaskUpdates` | `StudentTaskId` → `StudentTasks`, `UserId` → `Users` |
| `StudentNotes` | `StudentId` → `Students`, `AuthorUserId` → `Users` |
| `AbsenceReports` | `StudentId` → `Students`, `ReportedByUserId`, `ForwardedByUserId`, `ClosedByUserId` → `Users` |
| `AuditLogs` | `UserId` → `Users`, `StudentId` → `Students` |

## 2.5 Benzersizlik kuralları (14 benzersiz indeks)

Bazı iş kuralları veritabanının kendisinde de güvence altındadır:

| İndeks | Anlamı |
|---|---|
| `MonthlyPlans (StudentId, Year, Month)` | Bir öğrencinin her ay için tek planı olur; farklı aylar ve yıllar ayrı satırlardır |
| `PlanDays (MonthlyPlanId, WorkDate)` | Bir planda aynı tarih bir kez bulunur |
| `Attendances (PlanDayId)` | Plan günü başına tek devam kaydı (aynı aralıkta ikinci giriş yapılamaz) |
| `Students (NationalId)`, T.C. doluysa | Aynı T.C. ile ikinci kayıt açılamaz |
| `Students (UserId)` | Her öğrenci hesabının tek öğrenci kaydı olur |
| `Users (LoginNo)`, öğrenciler için | Öğrenci numarası tekildir |
| `Users (LoginNo)`, personel için | Personel sicil numarası tekildir |
| `Users (DepartmentId)`, bölüm başkanları için | Her bölümün tek bölüm başkanı olur |
| `ProgramPeriods (StudentId)`, bitişi boşsa | Öğrencinin aynı anda tek açık katılım dönemi olur |
| `UnitAssignments (StudentId)`, bitişi boşsa | Öğrencinin aynı anda tek güncel birimi olur |
| `AdvisorAssignments (StudentId)`, bitişi boşsa | Öğrencinin aynı anda tek güncel danışmanı olur |
| `Terms (IsActive)`, aktifse | Aynı anda tek aktif dönem olur |
| `Departments (Name)`, `Units (Name)` | Bölüm ve birim adları tekildir |

Kontenjan sayımı hızlı olsun diye `PlanDays (UnitId, WorkDate)` üzerinde benzersiz olmayan bir indeks de vardır.

## 2.6 Farklı ay ve yıllara ait kayıtların ayrımı

- **Plan:** her aylık plan `MonthlyPlans`'ta yıl ve ay ile tek satırdır. Benzersiz indeks (`StudentId, Year, Month`) aynı ayın ikinci planını engeller. Örneğin örnek veride öğrenci 104'ün üç ayrı planı vardır: geçen ay ve bu ay onaylı, gelecek ay bekliyor. Önceki ayların planları değişmeden kalır.
- **Gün:** planın günleri `PlanDays.WorkDate`'te gerçek tarih olarak durur. Devam kaydı (`Attendances`) doğrudan o güne bağlıdır. Böylece "Kasım 2026'nın 3'ü" ile "Kasım 2027'nin 3'ü" hiçbir zaman karışmaz.
- **Dönem ve katılım:** dersler ve tatiller döneme bağlıdır (`Terms`). Öğrencinin programa her katılımı ayrı bir dönemdir (`ProgramPeriods`). Ayrılıp yeniden katılan öğrencinin eski kayıtları kaybolmaz; izin hakkı ve devamsızlık güncel katılım dönemine göre hesaplanır.
- **Atamalar:** birim ve danışman atamaları başlangıç–bitiş tarihlidir. Plan günü, plan anındaki birimi ayrıca saklar; öğrencinin birimi sonra değişse de geçmiş bozulmaz.
- **Sorgulama:**
  - Filtreli raporlarda yıl ve ay seçilir; bütün yıl seçilirse yıllık görünüm gelir.
  - Aylık planlar sayfasında ay ve yıl seçilir.
  - Ayarlar'daki "Geçmiş dönemler" raporları o dönemin tarihleriyle açar.
  - Bu ayrım [veritabani/ornek-sorgular.sql](veritabani/ornek-sorgular.sql)'deki 3. ve 5. sorgularla doğrudan veritabanında da gösterilir.

## 2.7 Örnek test verileri

Örnek veri uygulama açılırken kodla eklenir (`Data/SetupSeeder.cs`, `SampleStudentsSeeder.cs`, `SampleRoster.cs`, `SampleWorkPlans.cs`, `SampleStaffSeeder.cs`).
- Yalnız boş veritabanına eklenir; tekrar çalışınca çiftlenmez.
- Tarihler kurulum gününe göre hesaplanır; sunum sabahı kurulumla her şey o güne göre hazır olur.
- İsimler uydurmadır. T.C. ve IBAN'lar da uydurmadır ama kontrol hanelerinden geçer; gerçek kişilere ait değildir.
- Şifreler repoda değil, yerel ayar dosyasındadır.

**Temel veri**
- 5 bölüm ve günlük kontenjanlarıyla 22 birim.
- Aktif dönem: 2026–2027 Güz, 21 Eylül 2026 – 31 Ocak 2027.
- Dönemin içine düşen resmî tatiller: 29 Ekim, 1 Ocak.
- Ayarların varsayılanları: haftada 1–3 gün, 09:00–16:00, yarım gün ayrımı 12:30, plan girme günleri 15–25, QR 30 sn, izin hakkı 10 gün, devamsızlık sınırı 5 gün, günlük ücret 1375 TL (tam gün, 7 saat).

**Personel hesapları**

| Numara | Ad | Rol |
|---|---|---|
| 1001 | İŞKUR Birim Sorumlusu (ad kurulum ayarından gelir) | Fakülte Yönetimi |
| 2001 | Ahmet Demir | Bölüm Başkanı, Bilgisayar Mühendisliği |
| 2002 | Ayşe Şahin | Danışman, Bilgisayar Mühendisliği |
| 2003 / 2004 | Mustafa Koçak / Zehra Yıldırım | Bölüm Başkanı / Danışman, Mekatronik Mühendisliği |
| 2005 / 2006 | Hasan Erdem / Seda Kaplan | Bölüm Başkanı / Danışman, Elektrik-Elektronik Mühendisliği |
| 2007 / 2008 | Murat Şen / Ömer Aksoy | Bölüm Başkanı / Danışman, Makine Mühendisliği |
| 2009 / 2010 | Kemal Uçar / Nur Tekin | Bölüm Başkanı / Danışman, Metalurji ve Malzeme Mühendisliği |

**20 öğrenci (101–120)**

Hepsinin kayıt formu dolu, şifreleri aynı.

Plan düzeni:
- 104–120 haftada iki gün çalışır; dört gün düzeninden biri sırayla verilir.
- Her üçüncü öğrencinin ikinci günü öğleden sonradır (yarım gün).
- Geçen ayın ve bu ayın planı onaylıdır; bugünden önceki günler giriş-çıkışlıdır.

| No | Ad soyad | Bölüm | Birim | Danışman | Gösterdiği durum |
|---|---|---|---|---|---|
| 101 | Elif Kaya | Bilgisayar | Öğrenci İşleri | Ayşe Şahin | Bu ayın onaylı planında **bugün** çalışma günü (QR demosu); önceki iki iş günü giriş-çıkışlı |
| 102 | Mert Yıldız | Metalurji ve Malzeme | Dekanlık | — | Gelecek ayın planı onay bekliyor; ilk Pazartesi sabahı dersli, açıklamalı |
| 103 | Zeynep Aydın | Bilgisayar | Bilgi İşlem | Ayşe Şahin | Bu ay planı yok (sunumda plan girer); gelecek haftaya izin talebi bekliyor |
| 104 | Ali Yılmaz | Bilgisayar | Bilgisayar Müh. | Ayşe Şahin | Geçen ay ve bu ay onaylı; gelecek ay bekliyor (üç ayrı ay) |
| 105 | Gizem Çelik | Elektrik-Elektronik | Elektrik Elektronik Müh. | — | Onaylı; yarım günler |
| 106 | Mehmet Öztürk | Makine | Makina Müh. | — | Onaylı; son gününde geç giriş |
| 107 | Fatma Arslan | Mekatronik | Mekatronik Müh. | — | Bu ay planı yok |
| 108 | Emre Doğan | Bilgisayar | Dijital Veri Merkezi | Ayşe Şahin | Onaylı; yarım günler |
| 109 | Büşra Kılıç | Metalurji ve Malzeme | Malzeme Müh. | — | Onaylı; gelecek ay bekliyor |
| 110 | Can Aslan | Elektrik-Elektronik | Dekanlık | — | Onaylı; gelecek ayın planı gerekçeyle reddedilmiş |
| 111 | Selin Çetin | Makine | Öğrenci İşleri | — | Onaylı; yarım günler |
| 112 | Burak Kara | Mekatronik | Teknisyen | — | Onaylı; gelecek ay bekliyor |
| 113 | Merve Koç | Bilgisayar | Bilgisayar Müh. | Ahmet Demir (bölüm başkanı) | Onaylı |
| 114 | Oğuzhan Kurt | Metalurji ve Malzeme | Malzeme Müh. | — | Bu ay planı yok |
| 115 | İrem Özdemir | Elektrik-Elektronik | Elektrik Elektronik Müh. | — | Onaylı |
| 116 | Kerem Polat | Makine | Makina Müh. | — | Onaylı; son 4 planlı gününe gelmedi: devamsızlık uyarısı |
| 117 | Ece Şimşek | Mekatronik | Mekatronik Müh. | — | Onaylı; yarım günler; gelecek ay bekliyor |
| 118 | Yusuf Aydemir | Bilgisayar | TÜBİTAK | — | Onaylı; son gününde geç giriş; danışmanı sunumda atanır |
| 119 | Derya Bulut | Elektrik-Elektronik | Tahakkuk | — | Onaylı |
| 120 | Hakan Güneş | Makine | Sosyal Medya ve Siber Güvenlik | — | Onaylı; yarım günler |

Ders programları yalnız Elif, Mert ve Zeynep için örneklenmiştir; Mert'in Pazartesi dersi çalışma saatine denk gelir.

## 2.8 Şema betiği ve örnek sorgular

- [veritabani/sema.sql](veritabani/sema.sql): son şemanın tamamı. `dotnet ef dbcontext script` ile üretildi; boş bir veritabanında çalıştırılırsa bütün tabloları, anahtarları ve indeksleri kurar. Uygulamanın kendisi kurulumu migration'larla yapar (`dotnet ef database update`).
- [veritabani/ornek-sorgular.sql](veritabani/ornek-sorgular.sql): sunumda SQL Server Management Studio'da çalıştırılacak sorgular:
  - öğrenci listesi, bölüm ve danışmana göre süzme,
  - bir öğrencinin aylara göre planları,
  - plan günleri ve devam kayıtları,
  - bu ayın sayıları,
  - arayüzden eklenen son kayıt ve işlem kayıtları,
  - bekleyen talepler.
