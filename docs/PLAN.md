# Plan

Tek geliştirici olduğun için sistem küçük adımlarla, her adımda çalışır durumda ilerler.

## Aşamalar

**Aşama 0 · Kurulum**
Proje iskeleti, git, veritabanı bağlantısı. Henüz özellik yok.

**Aşama 1 · Temel**
Veritabanı şeması + migration, örnek veri (bölümler, 22 birim, demo kullanıcılar), kimlik doğrulama ve roller, iki ana düzen (öğrenci: alt menü, personel: yan menü), Giriş sayfası.
Tasarım: `Main.dc.html`

**Aşama 2 · Çekirdek (bu aşama bitince sistem kullanılabilir)**
- Öğrenci Ana Sayfa, Gün Seçimi (kurallarıyla), QR Giriş/Çıkış
- Personel Onaylar, QR Ekranı
Tasarım: `Ogrenci-Ana`, `Ogrenci-Secim`, `Ogrenci-QR`, `Personel-Onay`, `Personel-QR`

**Aşama 3 · Yönetim**
Personel Genel Bakış, Öğrenciler, Birimler ve Kontenjan, Ayarlar.
Tasarım: `Personel-Dashboard`, `Personel-Ogrenciler`, `Personel-Birimler`, `Personel-Ayarlar`

**Aşama 4 · Öğrenci tarafı tamamlama**
İzin/Mazeret, Ders Programı, Profil.
Tasarım: `Ogrenci-Talep`, `Ogrenci-Program`, `Ogrenci-Profil`

**Aşama 5 · Raporlar**
Puantaj, doluluk, birim grafikleri, Excel/PDF indirme.
Tasarım: `Personel-Rapor`

**Aşama 6 · Cila**
Bildirimler (e-posta), işlem kayıtları, Excel'den içe aktarma, hata mesajları, temizlik.

## Veritabanı taslağı

İlişkisel; ilk adımda Claude Code bunu gözden geçirip iyileştirebilir.

- **Users:** Id, Role (Student/Staff), LoginNo (öğrenci no veya sicil no), PasswordHash, FullName, Email, Phone
- **Departments:** Id, Name
- **Units:** Id, Name, DailyQuota
- **Terms:** Id, Name (örn. 2026–2027 Güz), StartDate, EndDate, IsActive
- **Students:** Id, UserId, StudentNo, DepartmentId, EducationType (1 veya 2), UnitId
- **Lessons:** Id, StudentId, TermId, DayOfWeek, StartTime, EndTime, Title
- **WorkDaySelections:** Id, StudentId, TermId, WorkDate (gerçek tarih), Status (Pending/Approved/Rejected), CreatedAt, DecidedByUserId, DecidedAt
- **Attendance:** Id, StudentId, WorkDate, CheckInAt, CheckOutAt, IsLate, HasLessonConflict
- **QrTokens:** Id, UnitId, Token, ExpiresAt (veya imzalı/zamanlı token üretimi)
- **Requests:** Id, StudentId, Type (Leave/Excuse), StartDate, EndDate, Description, AttachmentPath, Status, DecidedByUserId, DecidedAt
- **Holidays:** Id, TermId, Name, StartDate, EndDate, Kind (Resmi tatil / Muafiyet)
- **Settings:** Key, Value (min/max gün, çalışma saatleri, QR süresi, geç giriş toleransı, bildirim anahtarları)
- **AuditLogs:** Id, UserId, Action, Detail, CreatedAt

## Dikkat edilecekler

- **QR güvenliği:** QR içindeki değer sunucuda üretilmeli ve kısa sürede geçersiz olmalı. Okutma isteğinde sunucu tokenin birime ait ve süresi dolmamış olduğunu, öğrencinin o gün için onaylı seçimi olduğunu kontrol etmeli.
- **Kurallar sunucuda da doğrulanmalı:** 1–3 gün sınırı, ders çakışması ve kontenjan kontrolü yalnızca ekranda değil, sunucuda da yapılmalı.
- **Yetki:** Öğrenci başka öğrencinin verisine, personel olmayan kullanıcı personel sayfalarına erişememeli.
- **Kişisel veri:** Gerçek öğrenci verisi repoya girmez. KVKK notu Ayarlar'da var.
