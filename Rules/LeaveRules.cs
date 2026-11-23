using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// İzin kuralları (19 Kasım toplantısı). İzin tek türdür, onaylı plandaki bir çalışma günü için alınır; gerekçe ve onay yoktur,
// hemen haktan düşer (tam gün 1, yarım gün 0,5). Bugün ve sonraki günler için alınır, gün gelmeden geri alınabilir
// (kullanıcı kararları, 23 Kasım). Hak katılım dönemi başınadır; geri alınan izin haktan düşmez.
public static class LeaveRules
{
    // İzin alınabilir mi? Hata varsa mesajı, yoksa null. planDay: o tarihteki onaylı plan günü (yoksa null), Attendance yüklü
    // olmalı. activeLeaves: öğrencinin geri alınmamış izinleri.
    public static string? CanTake(PlanDay? planDay, List<Holiday> holidays, List<Leave> activeLeaves, LeaveSummary summary, DateOnly today)
    {
        if (planDay == null) return "İzin yalnız onaylı planınızdaki bir çalışma günü için alınabilir.";
        var date = planDay.WorkDate;
        if (date < today) return "Geçmiş bir gün için izin alınamaz.";
        if (activeLeaves.Any(l => l.Date == date)) return "Bu gün için zaten izin aldınız.";
        if (WorkDayRules.FindHoliday(date, holidays) != null) return "Bu gün tatil; izin almanıza gerek yok.";
        if (planDay.Attendance != null) return "Giriş yaptığınız gün için izin alınamaz.";
        var weight = PlanRules.Weight(planDay.Shift);
        if (summary.Remaining < weight) return $"İzin hakkınız yetmiyor: kalan {summary.Remaining:0.#} gün, bu gün {weight:0.#} gün.";
        return null;
    }

    // Geri alma: yalnız gün gelmeden, yani yarından sonraki izinler
    public static string? CanCancel(Leave? leave, DateOnly today)
    {
        if (leave == null || leave.CancelledAt != null) return "Bu gün için geçerli bir izniniz yok.";
        if (leave.Date <= today) return "Günü gelen izin geri alınamaz.";
        return null;
    }

    // periodLeaves: öğrencinin bu katılım dönemindeki izinleri (geri alınanlar dahil; onlar sayılmaz)
    public static LeaveSummary Summarize(List<Leave> periodLeaves, WorkDayRules rules)
    {
        var summary = new LeaveSummary { Allowance = rules.LeaveAllowanceDays };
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
