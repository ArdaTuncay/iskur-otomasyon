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
// Kararı yazan kod Data/ApprovalDecision.cs'te.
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

    // Karar kuralları ve işlem kaydı ApprovalDecision sınıfında; personel kimliği giriş yapan kullanıcıdan alınır
    private Task<string?> ChangeStatusAsync(string kind, List<int> ids, string decision)
    {
        var staffId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return new ApprovalDecision(_db).ApplyAsync(kind, ids, decision, staffId);
    }
}
