using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Aylık planlar listesindeki haftalık düzen metni: planın günleri tek tek yazılmaz, hangi hafta günlerinde çalışıldığı özetlenir.
// Günlerin kendisi "Çalışma tablosunu göster" ile açılan takvimde görünür (StaffPlanViewController). Veritabanına bağlı değildir.
public static class PlanPattern
{
    private static readonly string[] DayNames = { "Pzt", "Sal", "Çar", "Per", "Cum" };

    // Tam günlerde yalnız gün adı, yarım günde vardiya ("Per (ös)"); bütün günler tam günse "· tam gün", dersli gün varsa
    // sayısı eklenir. Örnek: "Sal, Per · tam gün", "Pzt (öö), Sal, Per (ös) · 1 dersli gün"
    public static string Text(List<PlanDay> planDays)
    {
        if (planDays.Count == 0) return "";
        var parts = new List<string>();
        foreach (var group in planDays.GroupBy(d => Column(d.WorkDate)).OrderBy(g => g.Key))
        {
            var shifts = group.Select(d => d.Shift).Distinct().OrderBy(s => s).ToList();
            var name = DayNames[group.Key];
            parts.Add(shifts.Count == 1 && shifts[0] == WorkShift.Full ? name : $"{name} ({string.Join("/", shifts.Select(Short))})");
        }
        var text = string.Join(", ", parts);
        if (planDays.All(d => d.Shift == WorkShift.Full)) text += " · tam gün";
        var lessonDays = planDays.Count(d => d.HasLessonConflict);
        if (lessonDays > 0) text += $" · {lessonDays} dersli gün";
        return text;
    }

    // Pazartesi 0 … Cuma 4
    private static int Column(DateOnly date) => ((int)date.DayOfWeek + 6) % 7;

    private static string Short(WorkShift shift)
    {
        if (shift == WorkShift.Morning) return "öö";
        if (shift == WorkShift.Afternoon) return "ös";
        return "tam";
    }
}
