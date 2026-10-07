using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Çalışma günü kuralları, Settings tablosundaki değerlerle çalışır. Ana Sayfa ve Gün Seçimi aynı kuralları kullanır.
public class WorkDayRules
{
    public int MaxDaysPerWeek { get; }
    public TimeOnly WorkStart { get; }
    public TimeOnly WorkEnd { get; }

    // Controller, Settings tablosunun satırlarını okuyup verir; değerler burada sayıya/saate çevrilir
    public WorkDayRules(List<Setting> settings)
    {
        MaxDaysPerWeek = int.Parse(GetValue(settings, SettingKeys.MaxDaysPerWeek));
        WorkStart = TimeOnly.Parse(GetValue(settings, SettingKeys.WorkStart));
        WorkEnd = TimeOnly.Parse(GetValue(settings, SettingKeys.WorkEnd));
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
