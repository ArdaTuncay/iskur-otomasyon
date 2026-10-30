using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Filtreli raporlarda gereksinim §10'un öğrenci listesini daraltan filtreleri (31 Ekim): çalışma günü, çalışma saati,
// devam durumu, izin durumu, izin hakkı ve devamsızlık sınırı. ReportData okunduktan sonra uygulanır; ekran ve CSV aynı
// veriyi kullandığı için ikisinde de aynıdır. Çalışma günü ya da saati seçilince yalnız o günler sayılır.
public static class ReportExtraFilters
{
    public static async Task ApplyAsync(AppDbContext db, ReportData data)
    {
        var filter = data.Filter;

        // Çalışma günü ve saati: günler daralır, o gün/vardiyada planı olmayan öğrenci listeden çıkar
        if (filter.Weekday != null || filter.Shift != null)
        {
            var days = data.Days.Where(d => MatchesDay(d, filter)).ToList();
            var withDay = days.Select(d => d.MonthlyPlan.StudentId).ToHashSet();
            data.Narrow(data.Students.Where(s => withDay.Contains(s.Id)).ToList(), days);
        }

        // Devam durumu: aralıktaki (daraltılmış) günlerden, raporlarla aynı hesap (ReportData.Stats)
        if (filter.Attendance != null)
        {
            data.Narrow(data.Students.Where(s => MatchesAttendance(data.Stats(s.Id), filter.Attendance.Value)).ToList(), data.Days);
        }

        var ids = data.Students.Select(s => s.Id).ToList();

        // İzin durumu: rapor aralığıyla kesişen, seçilen durumda talebi olan öğrenciler
        if (filter.Leave != null)
        {
            var status = filter.Leave == 1 ? ApprovalStatus.Pending : filter.Leave == 2 ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
            var from = filter.From();
            var to = filter.To();
            var withRequest = await db.AbsenceRequests
                .Where(r => ids.Contains(r.StudentId) && r.Status == status && r.StartDate <= to && r.EndDate >= from)
                .Select(r => r.StudentId).ToListAsync();
            data.Narrow(data.Students.Where(s => withRequest.Contains(s.Id)).ToList(), data.Days);
        }

        // İzin hakkı ve devamsızlık sınırı: güncel katılım dönemindeki uyarı (Genel Bakış ile aynı hesap)
        if (filter.Warning != null)
        {
            var standings = await StudentStandings.LoadAsync(db, ids, data.Rules);
            data.Narrow(data.Students.Where(s => MatchesWarning(standings[s.Id], filter.Warning.Value, data.Rules.AbsenceWarningDays)).ToList(), data.Days);
        }
    }

    public static bool MatchesDay(PlanDay day, ReportFilter filter)
    {
        if (filter.Weekday != null && (int)day.WorkDate.DayOfWeek != filter.Weekday) return false;
        return filter.Shift == null || day.Shift == filter.Shift;
    }

    // 1 devamsızlığı olan, 2 devamsızlığı olmayan, 3 geç girişi olan
    public static bool MatchesAttendance(StudentStats stats, int choice)
    {
        if (choice == 1) return stats.Absences > 0;
        if (choice == 2) return stats.Absences == 0;
        return stats.Late > 0;
    }

    // 1 izin hakkına yaklaşan ya da aşan, 2 devamsızlık sınırına yaklaşan ya da aşan (eşikler Ayarlar'da)
    public static bool MatchesWarning(StudentStanding standing, int choice, int absenceWarningDays)
    {
        if (choice == 1) return standing.Leave.IsNear || standing.Leave.IsExceeded;
        return standing.Absences >= absenceWarningDays;
    }
}
