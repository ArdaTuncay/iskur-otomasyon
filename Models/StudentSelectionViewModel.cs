namespace IskurOtomasyon.Models;

// Gün Seçimi sayfasının göstereceği veriler: controller doldurur, view sadece gösterir. Tablo değildir.
public class StudentSelectionViewModel
{
    public DateOnly Monday { get; set; }     // gösterilen haftanın Pazartesi'si
    public string WorkHours { get; set; } = "";
    public int MinDays { get; set; }
    public int MaxDays { get; set; }
    public List<SelectionDay> Days { get; set; } = new();

    public int CheckedCount => Days.Count(d => d.IsChecked);

    // "19 – 23 Ekim haftası" (ay değişiyorsa "28 Eylül – 2 Ekim haftası")
    public string WeekTitle
    {
        get
        {
            var friday = Monday.AddDays(4);
            if (Monday.Month == friday.Month)
            {
                return $"{Monday.Day} – {friday.Day} {friday:MMMM} haftası";
            }
            return $"{Monday:d MMMM} – {friday:d MMMM} haftası";
        }
    }

    public bool Saved { get; set; }          // az önce başarıyla kaydedildi
    public string? ErrorMessage { get; set; } // kayıt reddedildi
}

// Bir günün temel durumu (seçim sınırı olan "Limit doldu" ekranda ayrıca hesaplanır)
public enum SelectionDayStatus
{
    Open,             // Seçilebilir
    Approved,         // Personel onayladı, öğrenci değiştiremez
    Busy,             // Dersi çalışma saatiyle çakışıyor
    OfficialHoliday,  // Resmi tatil
    Exempt,           // Muafiyet günü
    QuotaFull         // Birimin günlük kontenjanı doldu
}

// Sayfadaki bir gün kartı
public class SelectionDay
{
    public DateOnly Date { get; set; }
    public List<Lesson> Lessons { get; set; } = new();
    public SelectionDayStatus Status { get; set; }
    public bool IsChecked { get; set; }      // kutu işaretli mi (onaylı ya da bekleyen seçim)
    public string? HolidayName { get; set; }

    // "Ders: 09:00–16:00 · 7 saat" ya da "Ders yok". Ardışık dersler tek aralık olarak birleştirilir.
    public string LessonText
    {
        get
        {
            if (Lessons.Count == 0) return "Ders yok";

            var starts = new List<TimeOnly>();
            var ends = new List<TimeOnly>();
            foreach (var lesson in Lessons.OrderBy(l => l.StartTime))
            {
                var last = ends.Count - 1;
                if (last >= 0 && lesson.StartTime <= ends[last])
                {
                    if (lesson.EndTime > ends[last]) ends[last] = lesson.EndTime;   // önceki aralığı uzat
                }
                else
                {
                    starts.Add(lesson.StartTime);
                    ends.Add(lesson.EndTime);
                }
            }

            var ranges = new List<string>();
            double totalMinutes = 0;
            for (var i = 0; i < starts.Count; i++)
            {
                ranges.Add($"{starts[i]:HH:mm}–{ends[i]:HH:mm}");
                totalMinutes += (ends[i] - starts[i]).TotalMinutes;
            }
            return $"Ders: {string.Join(", ", ranges)} · {totalMinutes / 60:0.#} saat";
        }
    }
}
