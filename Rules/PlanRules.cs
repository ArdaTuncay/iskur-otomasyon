using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Aylık çalışma planının kuralları (günlük saat, geç giriş, haftalık sınır, plan girme dönemi). Her gün tam gündür.
// Sayılar Settings'ten gelir (WorkDayRules okur). Kayıt öncesi kontrol sunucuda burada yapılır; ekran sadece kolaylıktır.
public static class PlanRules
{
    // Günlük çalışma saati: 09:00–16:00 = 7 saat (Ayarlar'dan). Yarım gün yok, her gün tam gündür (toplantı kararı, 23 Kasım).
    public static decimal Hours(WorkDayRules rules)
    {
        return (decimal)(rules.WorkEnd - rules.WorkStart).TotalHours;
    }

    // Geç giriş: çalışma başlangıcına tolerans eklenir (09:00 + 15 dk)
    public static bool IsLate(TimeOnly checkInTime, WorkDayRules rules)
    {
        return checkInTime > rules.WorkStart.AddMinutes(rules.LateToleranceMinutes);
    }

    // Plan girme dönemi: bugün ayın PlanOpenDay–PlanCloseDay günleri arasındaysa sonraki ayın planı girilip düzeltilir
    public static bool IsWindowOpen(DateOnly today, WorkDayRules rules)
    {
        return today.Day >= rules.PlanOpenDay && today.Day <= rules.PlanCloseDay;
    }

    // Plan düzenlenebilir mi: reddedilen plan her zaman düzeltilip yeniden gönderilir (31 Ekim, kullanıcı kararı); gelecek ayın
    // planı plan girme döneminde; bu ayın planı yalnız hiç planı olmayan öğrenci için (ay ortasında katılan, kalan günlere)
    public static bool CanEdit(ApprovalStatus? currentStatus, bool isNextMonth, DateOnly today, WorkDayRules rules)
    {
        if (currentStatus == ApprovalStatus.Rejected) return true;
        return isNextMonth ? IsWindowOpen(today, rules) : currentStatus == null;
    }

    // Formda işaretlenen tarihler takvim günlerine yazılır; geçmiş ve bugünkü günler plana giremez
    public static void ApplyChoices(List<PlanCalendarDay> days, List<DateOnly>? chosen)
    {
        foreach (var day in days)
        {
            day.IsChosen = day.Status != PlanDayStatus.Past && chosen != null && chosen.Contains(day.Date);
        }
    }

    // Ayın hafta içi günleri (Pazartesi–Cuma)
    public static List<DateOnly> WorkDaysOfMonth(int year, int month)
    {
        var days = new List<DateOnly>();
        for (var date = new DateOnly(year, month, 1); date.Month == month; date = date.AddDays(1))
        {
            if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday) days.Add(date);
        }
        return days;
    }

    // Vize ya da final dönemindeki gün: öğrenci planı boş bırakabilir, o haftada en az gün kuralı aranmaz
    public static bool IsExamDay(DateOnly date, Term? term)
    {
        if (term == null) return false;
        var midterm = term.MidtermStart <= date && date <= term.MidtermEnd;
        var final = term.FinalStart <= date && date <= term.FinalEnd;
        return midterm || final;
    }

    // Kayıttan önceki kontrol. days: takvimdeki günler (durumu ve seçim dolu); fixedDays: aynı haftaya düşen, bu formda
    // değişmeyen günler (komşu ayın günleri; personel düzenlemesinde geçmiş günler) haftalık sınırda sayılır.
    // allowEmpty: personel düzenlemesinde geçmiş günler kaldıysa ileri günlerin hepsi çıkarılabilir.
    public static string? Validate(List<PlanCalendarDay> days, string? note, List<DateOnly> fixedDays, WorkDayRules rules, bool allowEmpty = false)
    {
        var chosen = days.Where(d => d.IsChosen).ToList();
        if (chosen.Count == 0 && !allowEmpty) return "En az bir çalışma günü seçin: sigorta için her ay en az 1 gün çalışılır.";   // sınav döneminde de (19 Kasım)

        foreach (var day in chosen)
        {
            var name = day.Date.ToString("d MMMM dddd");
            if (day.Status == PlanDayStatus.Holiday) return $"{name}: tatil ya da muafiyet günü seçilemez.";
            if (day.Status == PlanDayStatus.OutOfTerm) return $"{name}: dönem dışında olduğu için seçilemez.";
            if (day.Status == PlanDayStatus.Past) return $"{name}: geçmiş ya da bugünkü gün plana eklenemez.";
            if (day.Status == PlanDayStatus.QuotaFull) return $"{name}: birim kontenjanı doldu.";
        }

        if (chosen.Any(d => d.HasConflict) && string.IsNullOrWhiteSpace(note))
        {
            return "Dersinizin olduğu bir gün seçtiniz; neden seçtiğinizi açıklama alanına yazın.";
        }
        if (note != null && note.Trim().Length > 500) return "Açıklama en fazla 500 karakter olabilir.";

        return ValidateWeeks(days, fixedDays, rules);
    }

    // Her hafta (Pzt–Cum) en fazla MaxDays; en az MinDays yalnız ayın içinde tam kalan, sınav günü olmayan ve en az bir
    // seçilebilir günü olan haftalarda aranır (ay başı/sonu yarım haftalar, sınav ve tamamen tatil haftaları hariç)
    private static string? ValidateWeeks(List<PlanCalendarDay> days, List<DateOnly> fixedDays, WorkDayRules rules)
    {
        foreach (var week in days.GroupBy(d => WorkDayRules.StartOfWeek(d.Date)))
        {
            var count = week.Count(d => d.IsChosen) + fixedDays.Count(d => WorkDayRules.StartOfWeek(d) == week.Key);
            var title = DateText.WeekTitle(week.Key);
            if (count > rules.MaxDaysPerWeek) return $"{title}: haftada en fazla {rules.MaxDaysPerWeek} gün çalışılabilir.";

            var isFullWeek = week.Count() == 5;
            var hasExam = week.Any(d => d.IsExamDay);
            var hasSelectable = week.Any(d => d.Status == PlanDayStatus.Open || d.Status == PlanDayStatus.LessonDay);
            if (isFullWeek && !hasExam && hasSelectable && count < rules.MinDaysPerWeek)
            {
                return $"{title}: haftada en az {rules.MinDaysPerWeek} gün çalışılmalı.";
            }
        }
        return null;
    }
}
