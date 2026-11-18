using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// İzin hakkı kuralları. Hak katılım dönemi başınadır (Ayarlar'da, varsayılan 10 gün). Talebin süresi aralıktaki planlı
// çalışma günleridir (yarım gün 0,5); tatil ve plansız gün düşmez. Sağlık raporu haktan düşmez, ayrı gösterilir.
public static class LeaveRules
{
    public static string TypeName(RequestType type)
    {
        if (type == RequestType.Excuse) return "Mazeret";
        if (type == RequestType.HealthReport) return "Sağlık raporu";
        return "İzin";
    }

    // Cümle içinde: "izin talebi", "sağlık raporu talebi"
    public static string TypeNameLower(RequestType type)
    {
        if (type == RequestType.Excuse) return "mazeret";
        if (type == RequestType.HealthReport) return "sağlık raporu";
        return "izin";
    }

    // Talep durumunun ekrandaki adı ve çip rengi (öğrencinin Taleplerim listesi ve personelin İzin talepleri sayfası)
    public static (string Label, string ChipClass) StatusChip(ApprovalStatus status)
    {
        if (status == ApprovalStatus.Approved) return ("Onaylandı", "chip--success");
        if (status == ApprovalStatus.Rejected) return ("Reddedildi", "chip--error");
        return ("Bekliyor", "chip--warning");
    }

    // planDays: öğrencinin gönderilmiş ya da onaylı planlarındaki günler
    public static decimal Duration(DateOnly start, DateOnly end, List<PlanDay> planDays, List<Holiday> holidays)
    {
        decimal total = 0;
        foreach (var day in planDays)
        {
            if (day.WorkDate < start || day.WorkDate > end) continue;
            if (WorkDayRules.FindHoliday(day.WorkDate, holidays) != null) continue;
            total += PlanRules.Weight(day.Shift);
        }
        return total;
    }

    // İzin ya da mazeret haktan 0 gün düşüyorsa nedeni (aralıkta planlı gün yok). Sağlık raporu zaten haktan düşmez,
    // reddedilen talep de düşmez; onlar için not yok. Öğrencinin Taleplerim'i, Onaylar ve personelin İzin talepleri gösterir.
    public static string? ZeroDurationNote(RequestType type, ApprovalStatus status, decimal durationDays)
    {
        if (type == RequestType.HealthReport || status == ApprovalStatus.Rejected || durationDays > 0) return null;
        if (status == ApprovalStatus.Pending) return "Seçilen tarihlerde planlı çalışma günü yok; plan girilirse süre yeniden hesaplanır.";
        return "Seçilen tarihlerde planlı çalışma günü yoktu; izin hakkından gün düşmedi.";
    }

    // requests: öğrencinin bu katılım dönemindeki talepleri
    public static LeaveSummary Summarize(List<AbsenceRequest> requests, WorkDayRules rules)
    {
        var summary = new LeaveSummary { Allowance = rules.LeaveAllowanceDays };
        foreach (var request in requests)
        {
            if (request.Type == RequestType.HealthReport)
            {
                if (request.Status == ApprovalStatus.Approved) summary.HealthReport += request.DurationDays;
                continue;
            }
            if (request.Status == ApprovalStatus.Approved) summary.Used += request.DurationDays;
            if (request.Status == ApprovalStatus.Pending) summary.Pending += request.DurationDays;
        }
        summary.Remaining = summary.Allowance - summary.Used;
        summary.IsExceeded = summary.Remaining < 0;
        summary.IsNear = !summary.IsExceeded && summary.Remaining <= rules.LeaveWarningDays;
        return summary;
    }
}

// İzin hakkının özeti (öğrencinin formu, Onaylar ve uyarılar)
public class LeaveSummary
{
    public int Allowance { get; set; }
    public decimal Used { get; set; }          // onaylı izin + mazeret
    public decimal Pending { get; set; }       // bekleyen izin + mazeret
    public decimal Remaining { get; set; }
    public decimal HealthReport { get; set; }  // onaylı sağlık raporu, haktan düşmez
    public bool IsNear { get; set; }           // kalan hak uyarı eşiğinde ya da altında
    public bool IsExceeded { get; set; }       // hak aşıldı
}
