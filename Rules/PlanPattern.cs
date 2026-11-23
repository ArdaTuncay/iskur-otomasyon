using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Çalışma tablosu sayfasındaki "Haftalık düzen" satırı (StaffPlanViewController): planın günleri tek tek yazılmaz, hangi hafta
// günlerinde çalışıldığı özetlenir. Veritabanına bağlı değildir.
public static class PlanPattern
{
    private static readonly string[] DayNames = { "Pzt", "Sal", "Çar", "Per", "Cum" };

    // Çalışılan hafta günlerinin adları; dersli gün varsa sayısı eklenir. Örnek: "Sal, Per", "Pzt, Sal, Per · 1 dersli gün"
    public static string Text(List<PlanDay> planDays)
    {
        if (planDays.Count == 0) return "";
        var columns = planDays.Select(d => Column(d.WorkDate)).Distinct().OrderBy(c => c);
        var text = string.Join(", ", columns.Select(c => DayNames[c]));
        var lessonDays = planDays.Count(d => d.HasLessonConflict);
        if (lessonDays > 0) text += $" · {lessonDays} dersli gün";
        return text;
    }

    // Pazartesi 0 … Cuma 4
    private static int Column(DateOnly date) => ((int)date.DayOfWeek + 6) % 7;
}
