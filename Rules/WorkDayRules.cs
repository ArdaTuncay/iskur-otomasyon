using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Çalışma günü kuralları, Settings tablosundaki değerlerle çalışır. Ana Sayfa ve Gün Seçimi aynı kuralları kullanır.
public class WorkDayRules
{
    public int MinDaysPerWeek { get; }
    public int MaxDaysPerWeek { get; }
    public TimeOnly WorkStart { get; }
    public TimeOnly WorkEnd { get; }
    public TimeOnly HalfDaySplit { get; }      // öğleden önce / öğleden sonra ayrımı
    public int PlanOpenDay { get; }            // sonraki ayın planı her ayın bu gününden...
    public int PlanCloseDay { get; }           // ...bu gününe kadar (ikisi de dahil) girilir ve düzeltilir
    public int QrRefreshSeconds { get; }
    public int LateToleranceMinutes { get; }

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
        HalfDaySplit = TimeOnly.Parse(GetValue(settings, SettingKeys.HalfDaySplit));
        PlanOpenDay = int.Parse(GetValue(settings, SettingKeys.PlanOpenDay));
        PlanCloseDay = int.Parse(GetValue(settings, SettingKeys.PlanCloseDay));
        QrRefreshSeconds = int.Parse(GetValue(settings, SettingKeys.QrRefreshSeconds));
        LateToleranceMinutes = int.Parse(GetValue(settings, SettingKeys.LateToleranceMinutes));
        EmailNotifications = bool.Parse(GetValue(settings, SettingKeys.EmailNotifications));
        WorkDayReminders = bool.Parse(GetValue(settings, SettingKeys.WorkDayReminders));
    }

    // Geç giriş: çalışma başlangıcına tolerans eklenir (09:00 + 15 dk), giriş saati bundan sonraysa geçtir
    public bool IsLate(TimeOnly checkInTime)
    {
        return checkInTime > WorkStart.AddMinutes(LateToleranceMinutes);
    }

    // Giriş anı bir dersin saat aralığına düşüyor mu (QR girişinde uyarı için)
    public bool IsDuringLesson(IEnumerable<Lesson> lessonsOfTheDay, TimeOnly time)
    {
        return lessonsOfTheDay.Any(l => l.StartTime <= time && time < l.EndTime);
    }

    // Günde kaç saat çalışılır (09:00–16:00 için 7)
    public int HoursPerDay => (int)(WorkEnd - WorkStart).TotalHours;

    // Verilen günün dersleri çalışma saatleriyle bir dakika bile çakışıyorsa o gün "yoğun"dur ve seçilemez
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

    // O tarihi kapsayan tatil/muafiyet kaydı varsa onu verir, yoksa null
    public static Holiday? FindHoliday(DateOnly date, List<Holiday> holidays)
    {
        return holidays.FirstOrDefault(h => h.StartDate <= date && date <= h.EndDate);
    }

    // Bir günün temel durumu. Sıra önemli: önce onay, sonra dönem dışı, tatil, ders çakışması, kontenjan.
    // othersCount: aynı birimdeki DİĞER öğrencilerin o güne bekleyen + onaylı seçimi (öğrencinin kendisi sayılmaz).
    public SelectionDayStatus GetDayStatus(
        DateOnly date, Term term, List<Lesson> lessons, List<Holiday> holidays,
        WorkDaySelection? ownSelection, int othersCount, int dailyQuota)
    {
        if (ownSelection?.Status == ApprovalStatus.Approved) return SelectionDayStatus.Approved;
        if (date < term.StartDate || date > term.EndDate) return SelectionDayStatus.OutOfTerm;

        var holiday = FindHoliday(date, holidays);
        if (holiday != null)
        {
            return holiday.Kind == HolidayKind.Exemption ? SelectionDayStatus.Exempt : SelectionDayStatus.OfficialHoliday;
        }

        if (HasLessonConflict(lessons.Where(l => l.DayOfWeek == date.DayOfWeek))) return SelectionDayStatus.Busy;
        // Kontenjan sonradan düşürülse de öğrencinin mevcut bekleyen seçimi korunur; sadece yeni seçim engellenir
        if (othersCount >= dailyQuota && ownSelection?.Status != ApprovalStatus.Pending) return SelectionDayStatus.QuotaFull;
        return SelectionDayStatus.Open;
    }

    // Bir birimin bir gündeki dolu kontenjanı: o birimdeki bekleyen + onaylı seçimler (reddedilenler yer tutmaz)
    public int CountQuotaUsed(List<WorkDaySelection> selections, int unitId, DateOnly date)
    {
        return selections.Count(s => s.UnitId == unitId && s.WorkDate == date &&
                                     (s.Status == ApprovalStatus.Pending || s.Status == ApprovalStatus.Approved));
    }

    // Kayıttan önce sunucuda yapılan kontrol (ekrandaki kontroller sadece kolaylık içindir).
    // Hata varsa mesajı, yoksa null verir.
    public string? ValidateSelection(List<DateOnly> requested, List<SelectionDay> days, DateOnly today)
    {
        foreach (var date in requested)
        {
            if (date < today) return "Geçmiş bir tarih seçilemez.";

            var day = days.FirstOrDefault(d => d.Date == date);
            if (day == null) return "Seçilen gün bu haftanın çalışma günlerinden biri değil.";

            var name = date.ToString("dddd");
            if (day.Status == SelectionDayStatus.Busy) return $"{name}: ders yoğunluğu nedeniyle seçilemez.";
            if (day.Status == SelectionDayStatus.OfficialHoliday || day.Status == SelectionDayStatus.Exempt)
            {
                return $"{name}: tatil ya da muafiyet günü olduğu için seçilemez.";
            }
            if (day.Status == SelectionDayStatus.QuotaFull) return $"{name}: birim kontenjanı doldu.";
            if (day.Status == SelectionDayStatus.OutOfTerm) return $"{name}: dönem dışında olduğu için seçilemez.";
        }

        // Onaylı günler öğrenci işaretlemese de haftanın toplamına sayılır
        var approvedCount = days.Count(d => d.Status == SelectionDayStatus.Approved);
        var newCount = requested.Count(date => days.Any(d => d.Date == date && d.Status != SelectionDayStatus.Approved));
        var total = approvedCount + newCount;
        if (total < MinDaysPerWeek || total > MaxDaysPerWeek)
        {
            return $"En az {MinDaysPerWeek}, en fazla {MaxDaysPerWeek} gün seçilebilir.";
        }
        return null;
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
