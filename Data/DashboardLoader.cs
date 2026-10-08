using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Personel Genel Bakış'ın sayılarını ve bugünün çalışma listesini hazırlar.
// Bekleyen onay sayıları Onaylar sayfasıyla aynı olsun diye ApprovalRowLoader'dan alınır.
public class DashboardLoader
{
    private const int MaxRows = 20;
    private readonly AppDbContext _db;

    public DashboardLoader(AppDbContext db)
    {
        _db = db;
    }

    public async Task<StaffDashboardViewModel> LoadAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var model = new StaffDashboardViewModel { Today = today };

        // Bugün onaylı seçimi olanlar, bugünkü girişler ve bugüne denk gelen mazeretler
        var selections = await _db.WorkDaySelections
            .Include(s => s.Student.User)
            .Include(s => s.Student.Department)
            .Include(s => s.Unit)
            .Where(s => s.WorkDate == today && s.Status == ApprovalStatus.Approved)
            .ToListAsync();
        var attendances = await _db.Attendances.Where(a => a.WorkDate == today).ToListAsync();
        var excuses = await _db.AbsenceRequests
            .Where(r => r.Type == RequestType.Excuse && r.StartDate <= today && today <= r.EndDate)
            .Where(r => r.Status == ApprovalStatus.Pending || r.Status == ApprovalStatus.Approved)
            .ToListAsync();

        var rows = new List<DashboardRow>();
        foreach (var selection in selections)
        {
            var attendance = attendances.FirstOrDefault(a => a.StudentId == selection.StudentId);
            var row = new DashboardRow
            {
                StudentName = selection.Student.User.FullName,
                Department = selection.Student.Department.Name,
                Unit = selection.Unit.Name,
                Status = "Bekleniyor",
                ChipClass = "chip--warning",
                SortOrder = 0
            };

            if (attendance == null && excuses.Any(e => e.StudentId == selection.StudentId))
            {
                row.Status = "Mazeret bildirdi";
                row.ChipClass = "chip--error";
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
        // Sadece bugün onaylı çalışma günü olan öğrencilerin mazeretleri; diğerleri Onaylar sayfasında kalır
        model.ExcuseCount = excuses.Count(e => selections.Any(s => s.StudentId == e.StudentId));
        model.TotalQuota = await _db.Units.SumAsync(u => u.DailyQuota);

        // Önce gelmeyenler, sonra çalışanlar, en son tamamlayanlar; ilk 20 satır
        model.TotalRowCount = rows.Count;
        model.Rows = rows.OrderBy(r => r.SortOrder).ThenBy(r => r.StudentName).Take(MaxRows).ToList();

        // Bekleyen onaylar: Onaylar sayfasıyla aynı satırlar
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var startOfToday = DateTime.Today.ToUniversalTime();
        var approvals = new ApprovalRowLoader(_db);
        var dayRows = await approvals.GetDayRowsAsync(rules, startOfToday);
        var requestRows = await approvals.GetRequestRowsAsync(startOfToday);
        model.PendingDayCount = dayRows.Count(r => r.Status == ApprovalStatus.Pending);
        model.PendingLeaveCount = requestRows.Count(r => r.Status == ApprovalStatus.Pending && r.RequestType == RequestType.Leave);
        model.PendingExcuseCount = requestRows.Count(r => r.Status == ApprovalStatus.Pending && r.RequestType == RequestType.Excuse);
        return model;
    }
}
