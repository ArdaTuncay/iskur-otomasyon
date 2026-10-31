using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Aylık planlar listesindeki mini takvim ve haftalık düzen metni (31 Ekim, kullanıcı isteği: günler çip yerine küçük takvim).
// Takvim ayın Pzt–Cum günleridir; ilk haftanın baştaki boşlukları "is-blank" karelerdir. Veritabanına bağlı değildir.
public static class MiniCalendar
{
    private static readonly string[] DayNames = { "Pzt", "Sal", "Çar", "Per", "Cum" };

    public static List<MiniDay> Build(int year, int month, List<PlanDay> planDays)
    {
        var workDays = PlanRules.WorkDaysOfMonth(year, month);
        var cells = new List<MiniDay>();
        for (var i = 0; i < Column(workDays[0]); i++) cells.Add(new MiniDay { CssClass = "is-blank" });

        foreach (var date in workDays)
        {
            var day = planDays.FirstOrDefault(d => d.WorkDate == date);
            var cell = new MiniDay { Date = date, Title = date.ToString("d MMMM dddd") };
            if (day != null)
            {
                cell.Shift = day.Shift;
                cell.HasLesson = day.HasLessonConflict;
                cell.Title += " · " + PlanRules.ShiftName(day.Shift) + (day.HasLessonConflict ? " · dersli" : "");
                cell.CssClass = ShiftClass(day.Shift) + (day.HasLessonConflict ? " is-lesson" : "");
            }
            cells.Add(cell);
        }
        return cells;
    }

    // Haftanın hangi günleri çalışıldığı: tam günlerde yalnız gün adı, yarım günde vardiya ("Per (ös)");
    // bütün günler tam günse sonuna "· tam gün" eklenir. Örnek: "Sal, Per · tam gün", "Pzt (öö), Sal, Per (ös)"
    public static string Pattern(List<PlanDay> planDays)
    {
        if (planDays.Count == 0) return "";
        var parts = new List<string>();
        foreach (var group in planDays.GroupBy(d => Column(d.WorkDate)).OrderBy(g => g.Key))
        {
            var shifts = group.Select(d => d.Shift).Distinct().OrderBy(s => s).ToList();
            var name = DayNames[group.Key];
            parts.Add(shifts.Count == 1 && shifts[0] == WorkShift.Full ? name : $"{name} ({string.Join("/", shifts.Select(Short))})");
        }
        var allFull = planDays.All(d => d.Shift == WorkShift.Full);
        return string.Join(", ", parts) + (allFull ? " · tam gün" : "");
    }

    // Pazartesi 0 … Cuma 4
    private static int Column(DateOnly date) => ((int)date.DayOfWeek + 6) % 7;

    private static string ShiftClass(WorkShift shift)
    {
        if (shift == WorkShift.Morning) return "is-morning";
        if (shift == WorkShift.Afternoon) return "is-afternoon";
        return "is-full";
    }

    private static string Short(WorkShift shift)
    {
        if (shift == WorkShift.Morning) return "öö";
        if (shift == WorkShift.Afternoon) return "ös";
        return "tam";
    }
}
