using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// İzin kuralları (19 Kasım toplantısı). İzin tek türdür, onaylı plandaki bir çalışma günü için alınır; gerekçe ve onay yoktur,
// hemen haktan düşer (tam gün 1, yarım gün 0,5). Bugün ve sonraki günler için alınır, gün gelmeden geri alınabilir
// (kullanıcı kararları, 23 Kasım). Hak katılım dönemi başınadır; geri alınan izin haktan düşmez. Sigorta için ayda en az
// 1 gün çalışılır: ayın izinsiz kalan son çalışma günü için izin alınamaz (sınav döneminde de).
public static class LeaveRules
{
    // İzin alınabilir mi? Hata varsa mesajı, yoksa null. planDay: o tarihteki onaylı plan günü (yoksa null), Attendance yüklü
    // olmalı. monthDays: öğrencinin o ayki onaylı plan günleri (Attendance yüklü). activeLeaves: öğrencinin geri alınmamış izinleri.
    public static string? CanTake(PlanDay? planDay, List<PlanDay> monthDays, List<Holiday> holidays, List<Leave> activeLeaves, LeaveSummary summary, DateOnly today)
    {
        if (planDay == null) return "İzin yalnız onaylı planınızdaki bir çalışma günü için alınabilir.";
        var date = planDay.WorkDate;
        if (date < today) return "Geçmiş bir gün için izin alınamaz.";
        if (activeLeaves.Any(l => l.Date == date)) return "Bu gün için zaten izin aldınız.";
        if (WorkDayRules.FindHoliday(date, holidays) != null) return "Bu gün tatil; izin almanıza gerek yok.";
        if (planDay.Attendance != null) return "Giriş yaptığınız gün için izin alınamaz.";
        var weight = PlanRules.Weight(planDay.Shift);
        if (summary.Remaining < weight) return $"İzin hakkınız yetmiyor: kalan {summary.Remaining:0.#} gün, bu gün {weight:0.#} gün.";
        if (WorkingDaysLeft(monthDays, holidays, activeLeaves, date, today) == 0) return "Ayın son çalışma gününe izin alınamaz: sigorta için her ay en az 1 gün çalışılır.";
        return null;
    }

    // Bu gün izinli olursa ayda kaç çalışma günü kalır: plandaki, tatil ve izinli olmayan diğer günler. Geçmiş gün ancak
    // giriş yapılmışsa sayılır (gelinmeyen gün çalışılmış sayılmaz). monthDays'in Attendance bilgisi yüklü olmalı.
    public static int WorkingDaysLeft(List<PlanDay> monthDays, List<Holiday> holidays, List<Leave> activeLeaves, DateOnly date, DateOnly today)
    {
        var count = 0;
        foreach (var day in monthDays)
        {
            if (day.WorkDate == date) continue;
            if (WorkDayRules.FindHoliday(day.WorkDate, holidays) != null) continue;
            if (activeLeaves.Any(l => l.Date == day.WorkDate)) continue;
            if (day.WorkDate < today && day.Attendance == null) continue;
            count++;
        }
        return count;
    }

    // Geri alma: yalnız gün gelmeden, yani yarından sonraki izinler
    public static string? CanCancel(Leave? leave, DateOnly today)
    {
        if (leave == null || leave.CancelledAt != null) return "Bu gün için geçerli bir izniniz yok.";
        if (leave.Date <= today) return "Günü gelen izin geri alınamaz.";
        return null;
    }

    // İzin hakkı katılım döneminin uzunluğuna göre (19 Kasım, madde 4): dönem 4 aydan (Ayarlar) kısaysa 6, değilse 10 gün.
    // Açık dönemin bitişi başladığı akademik dönemin sonudur (yoksa aktif dönemin). Dönem yoksa (eski kayıt) uzun dönem hakkı.
    // Örnek: 21 Eylül–31 Ocak 10 gün; geçen yıl çalışıp 140 günden azı kalan öğrenciye açılan 2 aylık dönem 6 gün.
    public static int Allowance(ProgramPeriod? period, List<Term> terms, WorkDayRules rules)
    {
        if (period == null) return rules.LeaveAllowanceDays;
        var end = period.EndDate
            ?? terms.FirstOrDefault(t => t.StartDate <= period.StartDate && period.StartDate <= t.EndDate)?.EndDate
            ?? terms.FirstOrDefault(t => t.IsActive)?.EndDate;
        if (end == null) return rules.LeaveAllowanceDays;
        // Bitiş günü dahil: 1 Eylül–31 Aralık tam 4 aydır
        var isShort = end.Value.AddDays(1) < period.StartDate.AddMonths(rules.LeaveLongPeriodMonths);
        return isShort ? rules.LeaveAllowanceShortDays : rules.LeaveAllowanceDays;
    }

    // periodLeaves: öğrencinin bu katılım dönemindeki izinleri (geri alınanlar dahil; onlar sayılmaz); allowance: Allowance'tan
    public static LeaveSummary Summarize(List<Leave> periodLeaves, int allowance, WorkDayRules rules)
    {
        var summary = new LeaveSummary { Allowance = allowance };
        summary.Used = periodLeaves.Where(l => l.CancelledAt == null).Sum(l => l.Days);
        summary.Remaining = summary.Allowance - summary.Used;
        summary.IsExceeded = summary.Remaining < 0;
        summary.IsNear = !summary.IsExceeded && summary.Remaining <= rules.LeaveWarningDays;
        return summary;
    }
}

// İzin hakkının özeti (öğrencinin İzinler sayfası, Çalışma Planı'ndaki gün kartı, personel ekranları ve uyarılar)
public class LeaveSummary
{
    public int Allowance { get; set; }
    public decimal Used { get; set; }          // geri alınmamış izinler
    public decimal Remaining { get; set; }
    public bool IsNear { get; set; }           // kalan hak uyarı eşiğinde ya da altında
    public bool IsExceeded { get; set; }       // hak aşıldı (ör. hak sonradan azaldıysa)
}
