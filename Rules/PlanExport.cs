using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Aylık planlar dışa aktarımı (5 Kasım, kullanıcı isteği; CSV ve Excel aynı tabloyu kullanır): her öğrenci tek satır. Öğrenci bilgileri, durum, gün ve saat; sonra ayın
// her iş günü için bir sütun (Tam gün / Ö. önce / Ö. sonra, çalışılmayan gün boş). Satırlar ekrandakilerle aynıdır.
public static class PlanExport
{
    public static (string[] Columns, List<string[]> Rows) Build(StaffPlansViewModel model)
    {
        var dates = PlanRules.WorkDaysOfMonth(model.Year, model.Month);
        var columns = new List<string> { "Öğrenci no", "Ad soyad", "Bölüm", "Birim", "Durum", "Gün", "Saat" };
        foreach (var date in dates)
        {
            columns.Add(date.ToString("d MMM ddd"));   // "2 Kas Pzt"
        }

        var rows = new List<string[]>();
        foreach (var row in model.Rows)
        {
            var hasPlan = row.Status != null;
            var cells = new List<string>
            {
                row.StudentNo, row.Name, row.Department, row.Unit, row.StatusText,
                hasPlan ? row.DayCount.ToString("0.#") : "",
                hasPlan ? row.Hours.ToString("0.#") : ""
            };
            foreach (var date in dates)
            {
                var day = row.Days.FirstOrDefault(d => d.WorkDate == date);
                cells.Add(day == null ? "" : ShortName(day.Shift));
            }
            rows.Add(cells.ToArray());
        }
        return (columns.ToArray(), rows);
    }

    // Kısa vardiya adı (kullanıcı isteği): takvimdeki "Ö. önce" / "Ö. sonra" kısaltmaları, sütunlar uzamasın
    private static string ShortName(WorkShift shift)
    {
        if (shift == WorkShift.Morning) return "Ö. önce";
        if (shift == WorkShift.Afternoon) return "Ö. sonra";
        return "Tam gün";
    }
}
