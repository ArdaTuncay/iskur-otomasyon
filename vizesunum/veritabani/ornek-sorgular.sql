-- İŞKUR Öğrenci Çalışma Takip Otomasyonu · sunumda veritabanını göstermek için örnek sorgular (SQL Server)
-- Sunucu: (localdb)\MSSQLLocalDB · Veritabanı: IskurOtomasyon (sunum, kurulum.ps1 kurar) ya da IskurOtomasyon_Dev (geliştirme)
-- Sayısal alanlar: Status 0 Bekliyor, 1 Onaylandı, 2 Reddedildi · Shift 0 tam gün, 1 öğleden önce, 2 öğleden sonra
--                  Role 0 Öğrenci, 1 Fakülte Yönetimi, 2 Bölüm Başkanı, 3 Danışman · Saatler UTC olarak saklanır (Türkiye = UTC+3)

USE IskurOtomasyon;

-- Ay ve yıl çalıştırıldığı güne göre alınır
DECLARE @Yil int = YEAR(GETDATE());
DECLARE @Ay int = MONTH(GETDATE());

-- 1. Öğrenciler, bölümleri, güncel birimleri ve danışmanları (bitişi boş atama = güncel)
SELECT u.LoginNo AS Numara, u.FullName AS AdSoyad, d.Name AS Bolum, un.Name AS Birim, adv.FullName AS Danisman
FROM Students s
JOIN Users u ON u.Id = s.UserId
JOIN Departments d ON d.Id = s.DepartmentId
LEFT JOIN UnitAssignments ua ON ua.StudentId = s.Id AND ua.EndDate IS NULL
LEFT JOIN Units un ON un.Id = ua.UnitId
LEFT JOIN AdvisorAssignments aa ON aa.StudentId = s.Id AND aa.EndDate IS NULL
LEFT JOIN Users adv ON adv.Id = aa.AdvisorUserId
ORDER BY u.LoginNo;

-- 2. Bölüme ve danışmana göre süzme (ekrandaki Öğrenciler filtresiyle aynı sonuç)
SELECT u.LoginNo, u.FullName, d.Name AS Bolum
FROM Students s
JOIN Users u ON u.Id = s.UserId
JOIN Departments d ON d.Id = s.DepartmentId
WHERE d.Name = N'Bilgisayar Mühendisliği'
  AND EXISTS (SELECT 1 FROM AdvisorAssignments aa JOIN Users adv ON adv.Id = aa.AdvisorUserId
              WHERE aa.StudentId = s.Id AND aa.EndDate IS NULL AND adv.LoginNo = '2002')
ORDER BY u.LoginNo;

-- 3. Aynı öğrencinin farklı ayları ayrı satırlarda (StudentId + Year + Month benzersiz): 104 Ali Yılmaz
SELECT u.LoginNo, p.Year AS Yil, p.Month AS Ay, p.Status AS Durum, COUNT(pd.Id) AS GunSayisi, p.CreatedAt AS Gonderildi, p.DecidedAt AS KararTarihi
FROM MonthlyPlans p
JOIN Students s ON s.Id = p.StudentId
JOIN Users u ON u.Id = s.UserId
LEFT JOIN PlanDays pd ON pd.MonthlyPlanId = p.Id
WHERE u.LoginNo = '104'
GROUP BY u.LoginNo, p.Year, p.Month, p.Status, p.CreatedAt, p.DecidedAt
ORDER BY p.Year, p.Month;

-- 4. Bir planın günleri gerçek tarihlerle ve devam kaydıyla: 101 Elif Kaya
SELECT pd.WorkDate AS Tarih, pd.Shift AS Vardiya, un.Name AS Birim, a.CheckInAt AS GirisUtc, a.CheckOutAt AS CikisUtc, a.Hours AS Saat, a.IsLate AS GecGiris
FROM PlanDays pd
JOIN MonthlyPlans p ON p.Id = pd.MonthlyPlanId
JOIN Students s ON s.Id = p.StudentId
JOIN Users u ON u.Id = s.UserId
JOIN Units un ON un.Id = pd.UnitId
LEFT JOIN Attendances a ON a.PlanDayId = pd.Id
WHERE u.LoginNo = '101'
ORDER BY pd.WorkDate;

-- 5. Ay ve yıla göre süzme: bu ayın onaylı planlı günleri ve gerçekleşen saat (Filtreli raporlar ile aynı sayılar)
SELECT u.LoginNo, u.FullName, COUNT(pd.Id) AS PlanliGun, COUNT(a.CheckOutAt) AS GerceklesenGun, ISNULL(SUM(a.Hours), 0) AS Saat
FROM MonthlyPlans p
JOIN Students s ON s.Id = p.StudentId
JOIN Users u ON u.Id = s.UserId
JOIN PlanDays pd ON pd.MonthlyPlanId = p.Id
LEFT JOIN Attendances a ON a.PlanDayId = pd.Id
WHERE p.Year = @Yil AND p.Month = @Ay AND p.Status = 1
GROUP BY u.LoginNo, u.FullName
ORDER BY u.LoginNo;

-- 6. Arayüzden eklenen ya da güncellenen kayıt: sunumda "Yeni öğrenci" ile eklenen en yeni öğrenci ve son işlem kayıtları
SELECT TOP 5 u.LoginNo, u.FullName, u.Email, s.NationalId, s.RegisteredAt
FROM Students s JOIN Users u ON u.Id = s.UserId
ORDER BY s.Id DESC;

SELECT TOP 10 a.CreatedAt AS ZamanUtc, ISNULL(u.FullName, N'Sistem') AS Kullanici, a.Action AS Islem, a.Detail AS Ayrinti
FROM AuditLogs a LEFT JOIN Users u ON u.Id = a.UserId
ORDER BY a.Id DESC;

-- 7. Bekleyen izin talepleri ve aylık planlar (Onaylar sayfasıyla aynı)
SELECT u.FullName, r.Type AS Tur, r.StartDate, r.EndDate, r.DurationDays AS Gun, r.Reason AS Gerekce
FROM AbsenceRequests r JOIN Students s ON s.Id = r.StudentId JOIN Users u ON u.Id = s.UserId
WHERE r.Status = 0;

SELECT u.FullName, p.Year, p.Month, p.StudentNote AS OgrenciAciklamasi
FROM MonthlyPlans p JOIN Students s ON s.Id = p.StudentId JOIN Users u ON u.Id = s.UserId
WHERE p.Status = 0
ORDER BY u.FullName;
