using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Settings tablosundaki ayarları okuyan tek yer ve genel gün kuralları (ders çakışması, tatil, haftanın Pazartesi'si).
// Aylık plana özel kurallar PlanRules'ta.
public class WorkDayRules
{
    public int MinDaysPerWeek { get; }
    public int MaxDaysPerWeek { get; }
    public TimeOnly WorkStart { get; }
    public TimeOnly WorkEnd { get; }
    public int PlanOpenDay { get; }            // sonraki ayın planı her ayın bu gününden...
    public int PlanCloseDay { get; }           // ...bu gününe kadar (ikisi de dahil) girilir ve düzeltilir
    public int QrRefreshSeconds { get; }
    public int LateToleranceMinutes { get; }
    public int LeaveAllowanceDays { get; }        // katılım dönemi LeaveLongPeriodMonths ay ya da daha uzunsa (10)
    public int LeaveAllowanceShortDays { get; }   // daha kısaysa (6)
    public int LeaveLongPeriodMonths { get; }     // 4
    public int LeaveWarningDays { get; }
    public int AbsenceLimitDays { get; }
    public int AbsenceWarningDays { get; }
    public int DailyWage { get; }              // tam gün ücreti, TL; ödeme listesindeki tutar = saat ÷ tam gün saati × bu değer

    // Ayarlar > Bildirimler'deki genel anahtarlar (Settings'i okuyan tek yer burası olsun diye burada)
    public bool EmailNotifications { get; }
    public bool WorkDayReminders { get; }

    // Controller, Settings tablosunun satırlarını okuyup verir; değerler burada sayıya/saate çevrilir
    public WorkDayRules(List<Setting> settings)
    {
        MinDaysPerWeek = int.Parse(GetValue(settings, SettingKeys.MinDaysPerWeek));
        MaxDaysPerWeek = int.Parse(GetValue(settings, SettingKeys.MaxDaysPerWeek));
        WorkStart = TimeOnly.Parse(GetValue(settings, SettingKeys.WorkStart));
        WorkEnd = TimeOnly.Parse(GetValue(settings, SettingKeys.WorkEnd));
        PlanOpenDay = int.Parse(GetValue(settings, SettingKeys.PlanOpenDay));
        PlanCloseDay = int.Parse(GetValue(settings, SettingKeys.PlanCloseDay));
        QrRefreshSeconds = int.Parse(GetValue(settings, SettingKeys.QrRefreshSeconds));
        LateToleranceMinutes = int.Parse(GetValue(settings, SettingKeys.LateToleranceMinutes));
        LeaveAllowanceDays = int.Parse(GetValue(settings, SettingKeys.LeaveAllowanceDays));
        LeaveAllowanceShortDays = int.Parse(GetValue(settings, SettingKeys.LeaveAllowanceShortDays));
        LeaveLongPeriodMonths = int.Parse(GetValue(settings, SettingKeys.LeaveLongPeriodMonths));
        LeaveWarningDays = int.Parse(GetValue(settings, SettingKeys.LeaveWarningDays));
        AbsenceLimitDays = int.Parse(GetValue(settings, SettingKeys.AbsenceLimitDays));
        AbsenceWarningDays = int.Parse(GetValue(settings, SettingKeys.AbsenceWarningDays));
        DailyWage = int.Parse(GetValue(settings, SettingKeys.DailyWage));
        EmailNotifications = bool.Parse(GetValue(settings, SettingKeys.EmailNotifications));
        WorkDayReminders = bool.Parse(GetValue(settings, SettingKeys.WorkDayReminders));
    }

    // Çalışma Planı sayfalarındaki saat satırı. Yarım gün yok, her gün tam gün (toplantı kararı, 23 Kasım).
    public string WorkHoursText => $"Çalışma saati {WorkStart:HH:mm}–{WorkEnd:HH:mm} (tam gün)";

    // Giriş anı bir dersin saat aralığına düşüyor mu (QR girişinde uyarı için)
    public bool IsDuringLesson(IEnumerable<Lesson> lessonsOfTheDay, TimeOnly time)
    {
        return lessonsOfTheDay.Any(l => l.StartTime <= time && time < l.EndTime);
    }

    // Verilen günün dersleri tam günlük çalışma saatleriyle bir dakika bile çakışıyorsa o gün "yoğun"dur
    // (Ana Sayfa ve Öğrenciler'deki haftalık şerit, Çalışma Planı takvimindeki sarı gün)
    public bool HasLessonConflict(IEnumerable<Lesson> lessonsOfTheDay)
    {
        foreach (var lesson in lessonsOfTheDay)
        {
            if (lesson.StartTime < WorkEnd && lesson.EndTime > WorkStart)
            {
                return true;
            }
        }
        return false;
    }

    // QR yalnızca çalışma günü (hafta içi, tatil değil) ve çalışma saatinde üretilir. Erken gelen ve bitişte çıkış
    // yapan öğrenci okutabilsin diye başta ve sonda 30 dakika pay bırakılır (08:30–16:30).
    public const int QrMarginMinutes = 30;

    public bool IsQrOpen(DateTime localNow, List<Holiday> holidays)
    {
        var date = DateOnly.FromDateTime(localNow);
        if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday) return false;
        if (FindHoliday(date, holidays) != null) return false;
        var time = TimeOnly.FromDateTime(localNow);
        return time >= WorkStart.AddMinutes(-QrMarginMinutes) && time <= WorkEnd.AddMinutes(QrMarginMinutes);
    }

    public string QrHoursText()
    {
        return $"{WorkStart.AddMinutes(-QrMarginMinutes):HH:mm}–{WorkEnd.AddMinutes(QrMarginMinutes):HH:mm}";
    }

    // O tarihi kapsayan tatil/muafiyet kaydı varsa onu verir, yoksa null
    public static Holiday? FindHoliday(DateOnly date, List<Holiday> holidays)
    {
        return holidays.FirstOrDefault(h => h.StartDate <= date && date <= h.EndDate);
    }

    // Haftanın Pazartesi'si. .NET'te Pazar = 0 olduğu için gün sayısı Pazartesi'ye göre kaydırılır.
    public static DateOnly StartOfWeek(DateOnly date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-daysSinceMonday);
    }

    private static string GetValue(List<Setting> settings, string key)
    {
        var setting = settings.FirstOrDefault(s => s.Key == key);
        return setting?.Value ?? throw new InvalidOperationException($"Settings tablosunda '{key}' ayarı yok.");
    }
}
