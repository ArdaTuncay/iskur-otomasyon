using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personelin gün seçimlerini ve izin/mazeret taleplerini onayladığı sayfa (/Staff/Approvals).
// Listede bekleyen kayıtlar ve bugün karar verilenler görünür; bugünkü karar "Geri al" ile değiştirilebilir.
[Authorize(Roles = "Staff")]
[Route("Staff/Approvals")]
public class StaffApprovalsController : Controller
{
    private readonly AppDbContext _db;

    public StaffApprovalsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string tab = "day")
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var startOfToday = DateTime.Today.ToUniversalTime();   // yerel gün başlangıcı, veritabanındaki gibi UTC

        var loader = new ApprovalRowLoader(_db);
        var dayRows = await loader.GetDayRowsAsync(rules, startOfToday);
        var requestRows = await loader.GetRequestRowsAsync(startOfToday);

        var model = new StaffApprovalsViewModel
        {
            Tab = tab == "request" ? "request" : "day",
            PendingDayCount = dayRows.Count(r => r.Status == ApprovalStatus.Pending),
            PendingRequestCount = requestRows.Count(r => r.Status == ApprovalStatus.Pending),
            Notice = TempData["Notice"] as string   // TempData: yönlendirmeden sonra bir kez okunan mesaj
        };
        model.Rows = tab == "request" ? requestRows : dayRows;
        return View(model);
    }

    // Bir satırın Onayla / Reddet / Geri al düğmesi. kind: "day" ya da "request"; ids: satırdaki kayıtlar.
    [HttpPost("Decide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(string kind, List<int> ids, string decision)
    {
        var error = await ChangeStatusAsync(kind, ids, decision);
        if (error != null) TempData["Notice"] = error;
        return RedirectToAction("Index", new { tab = kind });
    }

    // "Bu sekmedekilerin tümünü onayla": sayfada görünen bekleyen kayıtların hepsi
    [HttpPost("ApproveAll")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveAll(string kind, List<int> ids)
    {
        var error = await ChangeStatusAsync(kind, ids, "approve");
        if (error != null) TempData["Notice"] = error;
        return RedirectToAction("Index", new { tab = kind });
    }

    // Kararı veritabanına yazar; hata varsa mesajını, yoksa null döner.
    // Eşzamanlılık: güncelleme "UPDATE ... WHERE Status = beklenen durum" olarak tek komutta yapılır. İki personel aynı
    // kaydı aynı anda değiştirmeye çalışırsa ikincisinin koşulu artık tutmaz, kayıt değişmez ve hiçbir şey kaydedilmez.
    private async Task<string?> ChangeStatusAsync(string kind, List<int> ids, string decision)
    {
        ids = ids.Distinct().ToList();
        if (ids.Count == 0) return null;
        if ((kind != "day" && kind != "request") || (decision != "approve" && decision != "reject" && decision != "undo"))
        {
            return "Geçersiz işlem.";
        }

        // Onayla ve Reddet sadece bekleyen kayıtlara, Geri al sadece karar verilmiş kayıtlara uygulanır
        var undo = decision == "undo";
        var allowedNow = new List<ApprovalStatus> { ApprovalStatus.Pending };
        var newStatus = decision == "approve" ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        DateTime? decidedAt = DateTime.UtcNow;
        int? decidedBy = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (undo)
        {
            allowedNow = new List<ApprovalStatus> { ApprovalStatus.Approved, ApprovalStatus.Rejected };
            newStatus = ApprovalStatus.Pending;
            decidedAt = null;
            decidedBy = null;
        }

        // Transaction: kayıtların hepsi birlikte değişir ya da hiçbiri (return olursa geri alınır)
        await using var transaction = await _db.Database.BeginTransactionAsync();

        if (undo && kind == "day")
        {
            // Girişi (Attendance) olan bir günün kararı geri alınamaz
            var selections = await _db.WorkDaySelections.Where(s => ids.Contains(s.Id)).ToListAsync();
            foreach (var selection in selections)
            {
                if (await _db.Attendances.AnyAsync(a => a.StudentId == selection.StudentId && a.WorkDate == selection.WorkDate))
                {
                    return "Girişi yapılmış bir günün kararı geri alınamaz.";
                }
            }
        }

        int changed;
        if (kind == "day")
        {
            changed = await _db.WorkDaySelections
                .Where(s => ids.Contains(s.Id) && allowedNow.Contains(s.Status))
                .ExecuteUpdateAsync(set => set
                    .SetProperty(s => s.Status, newStatus)
                    .SetProperty(s => s.DecidedByUserId, decidedBy)
                    .SetProperty(s => s.DecidedAt, decidedAt));
        }
        else
        {
            changed = await _db.AbsenceRequests
                .Where(r => ids.Contains(r.Id) && allowedNow.Contains(r.Status))
                .ExecuteUpdateAsync(set => set
                    .SetProperty(r => r.Status, newStatus)
                    .SetProperty(r => r.DecidedByUserId, decidedBy)
                    .SetProperty(r => r.DecidedAt, decidedAt));
        }

        if (changed != ids.Count)
        {
            return "Bazı kayıtlar başka bir personel tarafından değiştirilmişti, hiçbir işlem yapılmadı. Liste yenilendi.";
        }
        await transaction.CommitAsync();
        return null;
    }
}
