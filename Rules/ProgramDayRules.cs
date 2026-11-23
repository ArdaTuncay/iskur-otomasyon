using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// İŞKUR boyunca en fazla 140 iş günü (19 Kasım toplantısı, madde 5; sınır Ayarlar'dan: ProgramMaxDays). Önceki yıllar dahil sistemdeki bütün planlar sayılır
// (kullanıcı kararı: elle giriş yok). Sayılan gün (yarım gün 0,5): bekleyen ya da onaylı plandaki geçmiş gün ancak giriş
// yapılmışsa (gerçekleşen), bugünkü ve ileri gün izinli değilse (planlı). Plan bu sınırı aşamaz (kullanıcı kararı, 23 Kasım).
public static class ProgramDayRules
{
    // days: bekleyen ya da onaylı planların günleri (Attendance yüklü); leaveDates: geri alınmamış izinlerin tarihleri
    public static decimal Count(IEnumerable<PlanDay> days, List<DateOnly> leaveDates, DateOnly today)
    {
        decimal total = 0;
        foreach (var day in days)
        {
            if (day.WorkDate < today)
            {
                if (day.Attendance != null) total += PlanRules.Weight(day.Shift);
            }
            else if (!leaveDates.Contains(day.WorkDate))
            {
                total += PlanRules.Weight(day.Shift);
            }
        }
        return total;
    }

    // otherDays: bu plan dışındaki sayılan günler; planDays: bu planın (gönderilen ya da düzenlenen) sayılan günleri;
    // maxDays: Ayarlar'daki sınır (WorkDayRules.ProgramMaxDays)
    public static string? Check(decimal otherDays, decimal planDays, int maxDays)
    {
        if (otherDays + planDays <= maxDays) return null;
        var remaining = Math.Max(0, maxDays - otherDays);
        return $"İŞKUR boyunca en fazla {maxDays} gün çalışılabilir: kalan {remaining:0.#} gün, bu plan {planDays:0.#} gün.";
    }
}
