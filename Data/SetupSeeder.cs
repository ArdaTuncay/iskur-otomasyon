using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Identity;

namespace IskurOtomasyon.Data;

// İlk kurulum verisi: ayarlar, bölümler, birimler, aktif dönem ve resmî tatilleri, ilk personel hesabı. Uygulama her açılışta çağırır,
// ama sadece eksik olanı ekler (eksik ayar anahtarları, bölüm yoksa temel veri, personel yoksa ilk personel), yani veri
// çiftlenmez. Yeni sürümde gelen ayar anahtarları da (örn. yarım gün saati) mevcut veritabanlarına böylece eklenir.
// Personelin numarası, adı ve şifresi koddan değil yapılandırmadan gelir (appsettings.{Ortam}.json > "Setup").
public static class SetupSeeder
{
    public static void Run(AppDbContext db, IConfiguration config, ILogger logger)
    {
        AddMissingSettings(db);
        db.SaveChanges();

        if (!db.Departments.Any())
        {
            AddBasics(db, config);
            db.SaveChanges();
            logger.LogInformation("Kurulum: ayarlar, bölümler, birimler ve aktif dönem eklendi.");
        }

        if (!db.Users.Any(u => u.Role == UserRole.Staff))
        {
            var error = AddFirstStaff(db, config);
            if (error != null)
            {
                logger.LogWarning("Kurulum: ilk personel hesabı oluşturulmadı. {Error}", error);
                return;
            }
            db.SaveChanges();
            logger.LogInformation("Kurulum: ilk personel hesabı oluşturuldu ({LoginNo}).", config["Setup:StaffLoginNo"] ?? "1001");
        }
    }

    // Ayarların varsayılanları; veritabanında olmayan anahtar varsayılanıyla eklenir, var olana dokunulmaz.
    // QR yenileme 30 sn (gereksinim dokümanı §6; Ayarlar'dan 15/30/60). Plan girme günleri: sonraki ayın planı
    // her ayın 15'i ile 25'i arasında girilir ve düzeltilir (Ayarlar'dan değişir). İzin hakkı 10 gün, 4 aydan kısa katılım döneminde 6 gün (19 Kasım; 2 gün kala uyarı),
    // devamsızlık sınırı 5 gün (4. günde uyarı); ikisi de katılım dönemi başına (kullanıcı kararı, 20 Ekim).
    // Günlük ücret 1375 TL: 7 saatlik tam gün; yarım gün 687,50 TL (ödeme listesi, kullanıcı kararı 4 Kasım).
    // İŞKUR boyunca en fazla 140 çalışma günü (19 Kasım). Yeni anahtarlar var olan veritabanlarına da açılışta eklenir.
    private static void AddMissingSettings(AppDbContext db)
    {
        var settings = new (string Key, string Value)[]
        {
            (SettingKeys.MinDaysPerWeek, "1"), (SettingKeys.MaxDaysPerWeek, "3"),
            (SettingKeys.WorkStart, "09:00"), (SettingKeys.WorkEnd, "16:00"), (SettingKeys.HalfDaySplit, "12:30"),
            (SettingKeys.PlanOpenDay, "15"), (SettingKeys.PlanCloseDay, "25"),
            (SettingKeys.QrRefreshSeconds, "30"), (SettingKeys.LateToleranceMinutes, "15"),
            (SettingKeys.LeaveAllowanceDays, "10"), (SettingKeys.LeaveAllowanceShortDays, "6"), (SettingKeys.LeaveLongPeriodMonths, "4"),
            (SettingKeys.LeaveWarningDays, "2"),
            (SettingKeys.AbsenceLimitDays, "5"), (SettingKeys.AbsenceWarningDays, "4"), (SettingKeys.DailyWage, "1375"),
            (SettingKeys.ProgramMaxDays, "140"),
            (SettingKeys.EmailNotifications, "true"), (SettingKeys.WorkDayReminders, "true"),
            (SettingKeys.LastReminderDate, "")
        };
        var existing = db.Settings.Select(s => s.Key).ToList();
        foreach (var setting in settings)
        {
            if (!existing.Contains(setting.Key)) db.Settings.Add(new Setting { Key = setting.Key, Value = setting.Value });
        }
    }

    // Tasarımdaki bölüm ve birimler (kontenjanlarıyla) ve aktif dönem
    private static void AddBasics(AppDbContext db, IConfiguration config)
    {

        var departments = new[]
        {
            "Bilgisayar Mühendisliği", "Mekatronik Mühendisliği", "Elektrik-Elektronik Mühendisliği",
            "Makine Mühendisliği", "Metalurji ve Malzeme Mühendisliği"
        };
        foreach (var name in departments)
        {
            db.Departments.Add(new Department { Name = name });
        }

        // Birimler ve günlük kontenjanlar (Personel-Birimler.dc.html'deki değerler)
        var units = new (string Name, int Quota)[]
        {
            ("Elektrik Elektronik Müh.", 14), ("Mekatronik Müh.", 12), ("Malzeme Müh.", 6),
            ("Bilgisayar Müh.", 13), ("Makina Müh.", 12), ("Bilgi İşlem", 7), ("Dekanlık", 10),
            ("Öğrenci İşleri", 8), ("TÜBİTAK", 7), ("İŞKUR", 4), ("Teknisyen", 5), ("Tahakkuk", 4),
            ("Taşınır", 3), ("Evrak Kayıt", 3), ("Personel", 4), ("Dijital Veri Merkezi", 6),
            ("Eğitim Komisyonu", 4), ("İş Sağlığı Güvenliği", 2), ("Sağlık Kültür", 4), ("ARDEK", 4),
            ("İLTEK", 2), ("Sosyal Medya ve Siber Güvenlik", 5)
        };
        foreach (var unit in units)
        {
            db.Units.Add(new Unit { Name = unit.Name, DailyQuota = unit.Quota });
        }

        // Aktif dönem: yapılandırmada yoksa 2026–2027 Güz. Tarihler sonra Ayarlar ekranından değişebilir.
        var term = new Term
        {
            Name = config["Setup:TermName"] ?? "2026–2027 Güz",
            StartDate = DateOnly.Parse(config["Setup:TermStart"] ?? "2026-09-21"),
            EndDate = DateOnly.Parse(config["Setup:TermEnd"] ?? "2027-01-31"),
            IsActive = true
        };
        db.Terms.Add(term);

        // Dönemin içine düşen sabit tarihli resmî tatiller (29 Ekim, 1 Ocak...); dini bayramlar Ayarlar'dan eklenir
        foreach (var holiday in OfficialHolidays.Between(term.StartDate, term.EndDate))
        {
            db.Holidays.Add(new Holiday { Term = term, Name = holiday.Name, StartDate = holiday.Date, EndDate = holiday.Date, Kind = HolidayKind.OfficialHoliday });
        }
    }

    // İlk personel: şifre zorunlu ve en az 4 karakter (Şifre değiştir ile aynı kural). Hata varsa mesajı döner.
    private static string? AddFirstStaff(AppDbContext db, IConfiguration config)
    {
        var password = config["Setup:StaffPassword"];
        if (string.IsNullOrEmpty(password)) return "Setup:StaffPassword ayarı yok.";
        var error = PasswordRules.ValidateNew(password, password);
        if (error != null) return "Setup:StaffPassword: " + error;

        var user = new User
        {
            Role = UserRole.Staff,
            LoginNo = config["Setup:StaffLoginNo"] ?? "1001",
            FullName = config["Setup:StaffName"] ?? "Personel",
            Email = config["Setup:StaffEmail"]
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        db.Users.Add(user);
        return null;
    }
}
