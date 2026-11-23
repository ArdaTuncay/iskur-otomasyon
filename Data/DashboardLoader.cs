using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Personel Genel Bakış'ın sayılarını, bugünün çalışma listesini ve devamsızlık / izin hakkı uyarılarını hazırlar.
// Bekleyen onay sayıları Onaylar sayfasıyla aynı olsun diye ApprovalRowLoader'dan alınır.
public class DashboardLoader
{
    private const int MaxRows = 20;
    private const int MaxWarnings = 8;
    private readonly AppDbContext _db;

    public DashboardLoader(AppDbContext db)
    {
        _db = db;
    }

    public async Task<StaffDashboardViewModel> LoadAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var model = new StaffDashboardViewModel { Today = today };

        // Bugün onaylı plan günü olanlar (girişleriyle birlikte) ve bugün izinli olanlar
        var planDays = await PlanDayQueries.Approved(_db)
            .Include(d => d.MonthlyPlan.Student.User)
            .Include(d => d.MonthlyPlan.Student.Department)
            .Include(d => d.Unit)
            .Include(d => d.Attendance)
            .Where(d => d.WorkDate == today)
            .ToListAsync();
        var onLeave = await LeaveData.Active(_db).Where(l => l.Date == today).Select(l => l.StudentId).ToListAsync();

        var rows = new List<DashboardRow>();
        foreach (var planDay in planDays)
        {
            var student = planDay.MonthlyPlan.Student;
            var attendance = planDay.Attendance;
            var row = new DashboardRow
            {
                StudentName = student.User.FullName,
                Department = student.Department.Name,
                Unit = planDay.Unit.Name + (planDay.Shift == WorkShift.Full ? "" : $" ({PlanRules.ShiftName(planDay.Shift).ToLower()})"),
                Status = "Bekleniyor",
                ChipClass = "chip--warning",
                SortOrder = 0
            };

            if (attendance == null && onLeave.Contains(student.Id))
            {
                row.Status = "İzinli";
                row.ChipClass = "";      // nötr gri çip; "Henüz gelmedi" sayısına girmez
                row.SortOrder = 3;
            }
            else if (attendance != null)
            {
                row.CheckInText = attendance.CheckInAt.ToLocalTime().ToString("HH:mm");
                row.Status = "Çalışıyor";
                row.ChipClass = "chip--success";
                row.SortOrder = 1;
                if (attendance.CheckOutAt != null)
                {
                    row.Status = "Tamamladı";
                    row.ChipClass = "";      // nötr gri çip
                    row.SortOrder = 2;
                }
            }
            rows.Add(row);
        }

        model.ExpectedCount = rows.Count;
        model.WorkingCount = rows.Count(r => r.SortOrder == 1);
        model.NotArrivedCount = rows.Count(r => r.SortOrder == 0);
        model.LeaveTodayCount = rows.Count(r => r.SortOrder == 3);
        model.TotalQuota = await _db.Units.SumAsync(u => u.DailyQuota);

        // Önce gelmeyenler, sonra çalışanlar, tamamlayanlar, en son izinliler; ilk 20 satır
        model.TotalRowCount = rows.Count;
        model.Rows = rows.OrderBy(r => r.SortOrder).ThenBy(r => r.StudentName).Take(MaxRows).ToList();

        // Bekleyen onaylar: Onaylar sayfasıyla aynı satırlar
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var startOfToday = DateTime.Today.ToUniversalTime();
        var planRows = await new ApprovalRowLoader(_db).GetPlanRowsAsync(rules, startOfToday);
        model.PendingPlanCount = planRows.Count(r => r.Status == ApprovalStatus.Pending);
        model.Warnings = await LoadWarningsAsync(rules);
        return model;
    }

    // Devamsızlık sınırına ya da izin hakkına yaklaşan/aşan aktif öğrenciler, önce kırmızılar, en fazla 8 satır
    private async Task<List<DashboardWarning>> LoadWarningsAsync(WorkDayRules rules)
    {
        var active = await _db.Students.Include(s => s.User)
            .Where(s => _db.ProgramPeriods.Any(p => p.StudentId == s.Id && p.EndDate == null)).ToListAsync();
        var standings = await StudentStandings.LoadAsync(_db, active.Select(s => s.Id).ToList(), rules);

        var warnings = new List<DashboardWarning>();
        foreach (var student in active)
        {
            var standing = standings[student.Id];
            if (standing.Warning == null) continue;
            warnings.Add(new DashboardWarning
            {
                StudentId = student.Id,
                StudentName = student.User.FullName,
                Text = standing.Warning,
                Detail = $"Devamsızlık {standing.Absences:0.#} / {standing.AbsenceLimit} · izin kalan {standing.Leave.Remaining:0.#} gün",
                ChipClass = standing.ChipClass,
                IsSevere = standing.IsSevere
            });
        }
        return warnings.OrderByDescending(w => w.IsSevere).ThenBy(w => w.StudentName).Take(MaxWarnings).ToList();
    }
}
