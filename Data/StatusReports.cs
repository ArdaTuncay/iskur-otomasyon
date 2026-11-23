using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Durum raporları (gereksinim §7): izin ve devamsızlık, danışman bazında görevler, aktif/pasif öğrenciler, izin hakkına
// yaklaşanlar ve ilişik kesme değerlendirmesi gerekenler. Devamsızlık ve izin hakkı katılım dönemine göredir (StudentStandings).
public static class StatusReports
{
    public static async Task<ReportTable> LeaveAbsenceAsync(AppDbContext db, ReportData data)
    {
        var standings = await StudentStandings.LoadAsync(db, Ids(data), data.Rules);
        var table = new ReportTable { Columns = new[] { "Öğrenci", "Bölüm", "İzin hakkı", "Kullanılan", "Bekleyen", "Kalan", "Sağlık raporu", "Devamsızlık (dönem)", "Uyarı" } };
        foreach (var s in data.Students)
        {
            var st = standings[s.Id];
            table.Rows.Add(new[] { s.User.FullName, s.Department.Name, st.Leave.Allowance.ToString(), N(st.Leave.Used), N(st.Leave.Pending), N(st.Leave.Remaining), N(st.Leave.HealthReport), $"{N(st.Absences)} / {st.AbsenceLimit}", st.Warning ?? "—" });
        }
        table.Note = "Katılım dönemi başına; yıl ve ay filtresi bu raporu etkilemez.";
        return table;
    }

    public static async Task<ReportTable> AdvisorTasksAsync(AppDbContext db, ReportData data)
    {
        var ids = Ids(data);
        var tasks = await db.StudentTasks.Include(t => t.AdvisorUser).Include(t => t.Student.User)
            .Where(t => ids.Contains(t.StudentId)).ToListAsync();
        if (data.Filter.Task == 1) tasks = tasks.Where(t => t.CompletedAt == null).ToList();
        if (data.Filter.Task == 2) tasks = tasks.Where(t => t.CompletedAt != null).ToList();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var table = new ReportTable { Columns = new[] { "Sorumlu personel", "Öğrenci", "Görev", "Atandı", "Hedef", "Durum" } };
        foreach (var t in tasks.OrderBy(t => t.AdvisorUser.FullName, TurkishText.Comparer).ThenBy(t => t.Student.User.FullName, TurkishText.Comparer))
        {
            table.Rows.Add(new[] { t.AdvisorUser.FullName, t.Student.User.FullName, t.Title, t.AssignedAt.ToString("d MMM yyyy"), t.DueDate?.ToString("d MMM yyyy") ?? "—", TaskRules.Status(t, today).Text });
        }
        table.Note = "Görev durumu filtresiyle tamamlanan ya da tamamlanmayan görevler ayrılabilir.";
        return table;
    }

    public static async Task<ReportTable> ActivePassiveAsync(AppDbContext db, ReportData data)
    {
        var ids = Ids(data);
        var periods = await db.ProgramPeriods.Where(p => ids.Contains(p.StudentId)).ToListAsync();
        var table = new ReportTable { Columns = new[] { "Öğrenci", "No", "Bölüm", "Birim", "Sorumlu personel", "Program başlangıcı", "Bitiş", "Durum" } };
        foreach (var s in data.Students)
        {
            var last = periods.Where(p => p.StudentId == s.Id).OrderByDescending(p => p.StartDate).FirstOrDefault();
            var status = last == null || last.EndDate != null ? "Pasif" + (last?.EndKind == null ? "" : $" · {ProgramPeriodRules.EndKindName(last.EndKind)}") : "Aktif";
            table.Rows.Add(new[] { s.User.FullName, s.User.LoginNo, s.Department.Name, data.Unit(s.Id), data.Advisor(s.Id), last?.StartDate.ToString("d MMM yyyy") ?? "—", last?.EndDate?.ToString("d MMM yyyy") ?? "—", status });
        }
        return table;
    }

    public static async Task<ReportTable> LeaveNearAsync(AppDbContext db, ReportData data)
    {
        var standings = await StudentStandings.LoadAsync(db, Ids(data), data.Rules);
        var table = new ReportTable { Columns = new[] { "Öğrenci", "Bölüm", "İzin hakkı", "Kullanılan", "Bekleyen", "Kalan", "Durum" } };
        foreach (var s in data.Students)
        {
            var leave = standings[s.Id].Leave;
            if (!leave.IsNear && !leave.IsExceeded) continue;
            table.Rows.Add(new[] { s.User.FullName, s.Department.Name, leave.Allowance.ToString(), N(leave.Used), N(leave.Pending), N(leave.Remaining), leave.IsExceeded ? "Hak aşıldı" : "Hakkı azaldı" });
        }
        table.Note = $"Kalan hakkı {data.Rules.LeaveWarningDays} gün ya da daha az olanlar (Ayarlar).";
        return table;
    }

    // Devamsızlık sınırına ulaşan/aşan, izin hakkını aşan ya da dekanlıkta açık bildirimi olan öğrenciler. Karar Fakülte Yönetimi'nin.
    public static async Task<ReportTable> DismissalAsync(AppDbContext db, ReportData data)
    {
        var ids = Ids(data);
        var standings = await StudentStandings.LoadAsync(db, ids, data.Rules);
        var atDean = await db.AbsenceReports.Where(r => ids.Contains(r.StudentId) && r.Status == ReportStatus.AtDean).Select(r => r.StudentId).ToListAsync();
        var table = new ReportTable { Columns = new[] { "Öğrenci", "Bölüm", "Devamsızlık (dönem)", "İzin kalan", "Dekanlıkta bildirim", "Neden" } };
        foreach (var s in data.Students)
        {
            var st = standings[s.Id];
            var reasons = new List<string>();
            if (st.Absences >= st.AbsenceLimit) reasons.Add("devamsızlık sınırı");
            if (st.Leave.IsExceeded) reasons.Add("izin hakkı aşıldı");
            if (atDean.Contains(s.Id)) reasons.Add("dekanlığa iletilen bildirim");
            if (reasons.Count == 0) continue;
            table.Rows.Add(new[] { s.User.FullName, s.Department.Name, $"{N(st.Absences)} / {st.AbsenceLimit}", N(st.Leave.Remaining), atDean.Contains(s.Id) ? "Var" : "Yok", string.Join(", ", reasons) });
        }
        table.Note = "Sistem yalnızca listeler; ilişik kesme kararı öğrencinin Katılım durumu sayfasından Fakülte Yönetimi'nce kaydedilir.";
        return table;
    }

    private static List<int> Ids(ReportData data) => data.Students.Select(s => s.Id).ToList();
    private static string N(decimal value) => value.ToString("0.#");
}
