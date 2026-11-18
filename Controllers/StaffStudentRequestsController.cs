using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin izin talepleri (/Staff/Students/{id}/Requests), salt okunur. Tasarımda yok (gereksinim §2.1–2.3: izin bilgilerini,
// talepleri ve kullanılan izinleri görüntüleme). Üç personel rolü açar, her rol kendi kapsamındaki öğrenciyi görür (StudentScope).
// Karar Onaylar sayfasında verilir; burada izin hakkı özeti ve geçmiş kararlar dahil bütün talepler listelenir.
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Students/{id:int}/Requests")]
public class StaffStudentRequestsController : Controller
{
    private readonly AppDbContext _db;

    public StaffStudentRequestsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int id)
    {
        var visible = await StudentScope.ForAsync(_db, User);
        var student = await visible.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();   // kapsam dışı öğrenci adresle de açılamaz

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var requests = await _db.AbsenceRequests.Include(r => r.DecidedByUser)
            .Where(r => r.StudentId == id)
            .OrderByDescending(r => r.StartDate).ThenByDescending(r => r.Id)
            .ToListAsync();
        await LeaveData.RefreshPendingAsync(_db, requests);   // bekleyen talebin süresi güncel plandan

        var model = new StaffStudentRequestsViewModel
        {
            StudentId = student.Id,
            StudentName = student.User.FullName,
            Leave = await LeaveData.SummaryAsync(_db, id, rules),
            CanOpenAttachment = User.IsInRole("Staff")
        };
        foreach (var request in requests)
        {
            var status = LeaveRules.StatusChip(request.Status);
            var row = new StaffRequestRow
            {
                Id = request.Id,
                Type = LeaveRules.TypeName(request.Type),
                DateText = $"{DateText.Range(request.StartDate, request.EndDate)} {request.EndDate.Year}",
                Duration = $"{request.DurationDays:0.#} gün",
                DurationNote = LeaveRules.ZeroDurationNote(request.Type, request.Status, request.DurationDays),
                Reason = request.Reason,
                Description = request.Description,
                HasAttachment = request.AttachmentPath != null,
                AppliedAt = request.CreatedAt.ToLocalTime().ToString("d MMM yyyy"),
                StatusLabel = status.Label,
                ChipClass = status.ChipClass
            };
            if (request.DecidedAt != null)
            {
                var decidedBy = request.DecidedByUser?.FullName ?? "Sistem";
                row.Decision = $"{decidedBy} · {request.DecidedAt.Value.ToLocalTime():d MMM yyyy}";
            }
            model.Rows.Add(row);
        }
        return View(model);
    }
}
