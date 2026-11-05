using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Aylık planlar sayfası (/Staff/Plans): seçilen ayda kapsamdaki öğrencilerin planları, öğrenci başına bir satır ve günleri.
// O ay planı olmayan aktif öğrenci "Plan yok" satırıyla görünür; pasif öğrenci yalnız planı varsa görünür.
// Başlıktaki sayılar durum filtresinden önce sayılır, böylece ayın özeti filtreyle değişmez.
public class PlanListLoader
{
    private readonly AppDbContext _db;

    public PlanListLoader(AppDbContext db)
    {
        _db = db;
    }

    // visible: giriş yapan personelin görebileceği öğrenciler (StudentScope); model: adresteki filtreler (controller doldurur)
    public async Task<StaffPlansViewModel> LoadAsync(IQueryable<Student> visible, StaffPlansViewModel model)
    {
        var students = visible.Include(s => s.User).Include(s => s.Department).AsQueryable();
        if (model.DepartmentId != null) students = students.Where(s => s.DepartmentId == model.DepartmentId);
        if (!string.IsNullOrWhiteSpace(model.Query))
        {
            var text = model.Query.Trim();
            students = students.Where(s => s.User.FullName.Contains(text) || s.User.LoginNo.Contains(text));
        }
        var list = (await students.ToListAsync()).OrderBy(s => s.User.FullName, TurkishText.Comparer).ToList();
        var ids = list.Select(s => s.Id).ToList();

        var plans = await _db.MonthlyPlans.Include(p => p.Days).ThenInclude(d => d.Unit)
            .Where(p => ids.Contains(p.StudentId) && p.Year == model.Year && p.Month == model.Month)
            .ToListAsync();
        var activeIds = await _db.ProgramPeriods.Where(p => p.EndDate == null).Select(p => p.StudentId).ToListAsync();
        var currentUnits = await _db.UnitAssignments.Include(a => a.Unit).Where(a => a.EndDate == null)
            .ToDictionaryAsync(a => a.StudentId, a => a.Unit);
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());

        var rows = new List<PlanListRow>();
        foreach (var student in list)
        {
            var plan = plans.FirstOrDefault(p => p.StudentId == student.Id);
            if (plan == null && !activeIds.Contains(student.Id)) continue;
            rows.Add(NewRow(student, plan, currentUnits.GetValueOrDefault(student.Id), rules));
        }

        // Birim filtresi tabloda görünen birime göredir (planın birimi, plan yoksa güncel birim); özetten önce uygulanır
        if (model.UnitId != null) rows = rows.Where(r => r.UnitId == model.UnitId).ToList();

        model.Summary = Summary(rows);
        model.Rows = rows.Where(r => Matches(r, model.Status)).ToList();
        model.Legend = "Gün ve saat planlanandır; yarım gün 0,5 gün sayılır. Çalışma günleri “Çalışma tablosunu göster” ile açılan takvimdedir.";
        return model;
    }

    // Plan varsa durumu, gün ve saat toplamı ve planın birimi; yoksa güncel birim ve "Plan yok"
    private static PlanListRow NewRow(Student student, MonthlyPlan? plan, Unit? currentUnit, WorkDayRules rules)
    {
        var row = new PlanListRow
        {
            StudentId = student.Id,
            Name = student.User.FullName,
            StudentNo = student.User.LoginNo,
            Department = student.Department.Name,
            Unit = currentUnit?.Name ?? "Atanmadı",
            UnitId = currentUnit?.Id,
            StatusText = "Plan yok",
            ChipClass = "chip--muted"
        };
        if (plan == null) return row;

        row.Status = plan.Status;
        row.StatusText = "Bekliyor";
        row.ChipClass = "chip--warning";
        if (plan.Status == ApprovalStatus.Approved)
        {
            row.StatusText = "Onaylandı";
            row.ChipClass = "chip--success";
        }
        else if (plan.Status == ApprovalStatus.Rejected)
        {
            row.StatusText = "Reddedildi";
            row.ChipClass = "chip--error";
        }

        var days = plan.Days.OrderBy(d => d.WorkDate).ToList();
        row.Days = days;
        if (days.Count > 0)
        {
            row.Unit = days[0].Unit.Name;
            row.UnitId = days[0].UnitId;
        }
        foreach (var day in days)
        {
            row.DayCount += PlanRules.Weight(day.Shift);
            row.Hours += PlanRules.Hours(day.Shift, rules);
        }
        return row;
    }

    // Durum filtresi; boş ya da tanınmayan değer hepsini gösterir
    private static bool Matches(PlanListRow row, string? status)
    {
        if (status == "approved") return row.Status == ApprovalStatus.Approved;
        if (status == "pending") return row.Status == ApprovalStatus.Pending;
        if (status == "rejected") return row.Status == ApprovalStatus.Rejected;
        if (status == "none") return row.Status == null;
        return true;
    }

    // "3 öğrenci · 1 onaylı · 2 plan yok"; sıfır olan durum yazılmaz
    private static string Summary(List<PlanListRow> rows)
    {
        var parts = new List<string> { $"{rows.Count} öğrenci" };
        var approved = rows.Count(r => r.Status == ApprovalStatus.Approved);
        var pending = rows.Count(r => r.Status == ApprovalStatus.Pending);
        var rejected = rows.Count(r => r.Status == ApprovalStatus.Rejected);
        var none = rows.Count(r => r.Status == null);
        if (approved > 0) parts.Add($"{approved} onaylı");
        if (pending > 0) parts.Add($"{pending} bekliyor");
        if (rejected > 0) parts.Add($"{rejected} reddedildi");
        if (none > 0) parts.Add($"{none} plan yok");
        return string.Join(" · ", parts);
    }
}
