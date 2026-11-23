using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Aylık planlar dışa aktarımı (5 Kasım, kullanıcı isteği; CSV ve Excel aynı tabloyu kullanır): her öğrenci tek satır. Öğrenci bilgileri, durum, gün ve saat; sonra ayın
// her iş günü için bir sütun (çalışılan gün "Çalışma", çalışılmayan gün boş; her gün tam gün). Satırlar ekrandakilerle aynıdır.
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
                hasPlan ? row.DayCount.ToString() : "",
                hasPlan ? row.Hours.ToString("0.#") : ""
            };
            foreach (var date in dates)
            {
                cells.Add(row.Days.Any(d => d.WorkDate == date) ? "Çalışma" : "");
            }
            rows.Add(cells.ToArray());
        }
        return (columns.ToArray(), rows);
    }
}
