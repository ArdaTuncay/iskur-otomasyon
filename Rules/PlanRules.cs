using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Aylık çalışma planının kuralları (takvim durumu, vardiya saatleri, haftalık sınır, plan girme dönemi).
// Sayılar Settings'ten gelir (WorkDayRules okur). Kayıt öncesi kontrol sunucuda burada yapılır; ekran sadece kolaylıktır.
public static class PlanRules
{
    // Haftalık sınırda tam gün 1, yarım gün 0,5 sayılır (kullanıcı kararı)
    public static decimal Weight(WorkShift shift) => shift == WorkShift.Full ? 1m : 0.5m;

    public static string ShiftName(WorkShift shift)
    {
        if (shift == WorkShift.Morning) return "Öğleden önce";
        if (shift == WorkShift.Afternoon) return "Öğleden sonra";
        return "Tam gün";
    }

    // Vardiyanın saatleri: tam gün 09:00–16:00, öğleden önce 09:00–12:30, öğleden sonra 12:30–16:00 (Ayarlar'dan)
    public static (TimeOnly Start, TimeOnly End) Times(WorkShift shift, WorkDayRules rules)
    {
        if (shift == WorkShift.Morning) return (rules.WorkStart, rules.HalfDaySplit);
        if (shift == WorkShift.Afternoon) return (rules.HalfDaySplit, rules.WorkEnd);
        return (rules.WorkStart, rules.WorkEnd);
    }

    public static decimal Hours(WorkShift shift, WorkDayRules rules)
    {
        var (start, end) = Times(shift, rules);
        return (decimal)(end - start).TotalHours;
    }

    // Geç giriş: vardiya başlangıcına tolerans eklenir (09:00 + 15 dk; öğleden sonra 12:30 + 15 dk)
    public static bool IsLate(WorkShift shift, TimeOnly checkInTime, WorkDayRules rules)
    {
        return checkInTime > Times(shift, rules).Start.AddMinutes(rules.LateToleranceMinutes);
    }

    // Vardiyanın saatleri o günün bir dersiyle bir dakika bile çakışıyor mu
    public static bool HasLessonConflict(WorkShift shift, IEnumerable<Lesson> lessonsOfTheDay, WorkDayRules rules)
    {
        var (start, end) = Times(shift, rules);
        return lessonsOfTheDay.Any(l => l.StartTime < end && l.EndTime > start);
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

    // Formdaki seçimler ("yyyy-MM-dd" -> "Full" / "Morning" / "Afternoon") takvim günlerine yazılır; geçmiş ve bugünkü
    // günler plana giremez, boş ya da tanınmayan değer "seçilmedi" sayılır
    public static void ApplyChoices(List<PlanCalendarDay> days, Dictionary<string, string>? form)
    {
        foreach (var day in days)
        {
            day.Shift = null;
            if (day.Status == PlanDayStatus.Past || form == null) continue;
            if (form.TryGetValue(day.Date.ToString("yyyy-MM-dd"), out var value) && Enum.TryParse<WorkShift>(value, out var shift))
            {
                day.Shift = shift;
            }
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

    // Kayıttan önceki kontrol. days: takvimdeki günler (durumu ve seçim dolu); fixedWeights: aynı haftaya düşen, bu formda
    // değişmeyen günlerin ağırlığı (komşu ayın günleri; personel düzenlemesinde geçmiş günler) haftalık sınırda sayılır.
    // allowEmpty: personel düzenlemesinde geçmiş günler kaldıysa ileri günlerin hepsi çıkarılabilir.
    public static string? Validate(List<PlanCalendarDay> days, string? note, Dictionary<DateOnly, decimal> fixedWeights, WorkDayRules rules, bool allowEmpty = false)
    {
        var chosen = days.Where(d => d.Shift != null).ToList();
        if (chosen.Count == 0 && !allowEmpty) return "En az bir çalışma günü seçin: sigorta için her ay en az 1 gün çalışılır.";   // sınav döneminde de (19 Kasım)

        foreach (var day in chosen)
        {
            var name = day.Date.ToString("d MMMM dddd");
            if (day.Status == PlanDayStatus.Holiday) return $"{name}: tatil ya da muafiyet günü seçilemez.";
            if (day.Status == PlanDayStatus.OutOfTerm) return $"{name}: dönem dışında olduğu için seçilemez.";
            if (day.Status == PlanDayStatus.Past) return $"{name}: geçmiş ya da bugünkü gün plana eklenemez.";
            if (day.Status == PlanDayStatus.QuotaFull) return $"{name}: birim kontenjanı doldu.";
        }

        if (chosen.Any(IsConflicting) && string.IsNullOrWhiteSpace(note))
        {
            return "Dersinizin olduğu bir gün seçtiniz; neden seçtiğinizi açıklama alanına yazın.";
        }
        if (note != null && note.Trim().Length > 500) return "Açıklama en fazla 500 karakter olabilir.";

        return ValidateWeeks(days, fixedWeights, rules);
    }

    // Seçilen vardiya dersle çakışıyor mu (sarı gün)
    public static bool IsConflicting(PlanCalendarDay day)
    {
        if (day.Shift == WorkShift.Morning) return day.MorningConflict;
        if (day.Shift == WorkShift.Afternoon) return day.AfternoonConflict;
        return day.Shift == WorkShift.Full && day.FullConflict;
    }

    // Her hafta (Pzt–Cum) en fazla MaxDays; en az MinDays yalnız ayın içinde tam kalan, sınav günü olmayan ve en az bir
    // seçilebilir günü olan haftalarda aranır (ay başı/sonu yarım haftalar, sınav ve tamamen tatil haftaları hariç)
    private static string? ValidateWeeks(List<PlanCalendarDay> days, Dictionary<DateOnly, decimal> fixedWeights, WorkDayRules rules)
    {
        foreach (var week in days.GroupBy(d => WorkDayRules.StartOfWeek(d.Date)))
        {
            var weight = week.Where(d => d.Shift != null).Sum(d => Weight(d.Shift!.Value));
            var other = fixedWeights.Where(o => WorkDayRules.StartOfWeek(o.Key) == week.Key).Sum(o => o.Value);
            var title = DateText.WeekTitle(week.Key);
            if (weight + other > rules.MaxDaysPerWeek) return $"{title}: haftada en fazla {rules.MaxDaysPerWeek} gün çalışılabilir.";

            var isFullWeek = week.Count() == 5;
            var hasExam = week.Any(d => d.IsExamDay);
            var hasSelectable = week.Any(d => d.Status == PlanDayStatus.Open || d.Status == PlanDayStatus.LessonDay);
            if (isFullWeek && !hasExam && hasSelectable && weight + other < rules.MinDaysPerWeek)
            {
                return $"{title}: haftada en az {rules.MinDaysPerWeek} gün çalışılmalı.";
            }
        }
        return null;
    }
}
