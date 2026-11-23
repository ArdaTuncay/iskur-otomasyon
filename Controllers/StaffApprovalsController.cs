using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Fakülte Yönetimi'nin aylık planları onayladığı sayfa (/Staff/Approvals). İzin talepleri 19 Kasım'da kalktı: izin
// otomatik onaylanır. Listede bekleyen planlar ve bugün karar verilenler görünür; bugünkü karar "Geri al" ile değiştirilebilir.
// Kararı yazan kod Data/ApprovalDecision.cs'te.
[Authorize(Roles = "Staff")]
[Route("Staff/Approvals")]
public class StaffApprovalsController : Controller
{
    private readonly AppDbContext _db;
    private readonly MailSender _mail;

    // IConfiguration: appsettings.json'daki ayarlar (Mail bölümü)
    public StaffApprovalsController(AppDbContext db, IWebHostEnvironment env, IConfiguration config)
    {
        _db = db;
        _mail = new MailSender(config, env.ContentRootPath);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var startOfToday = DateTime.Today.ToUniversalTime();   // yerel gün başlangıcı, veritabanındaki gibi UTC
        var rows = await new ApprovalRowLoader(_db).GetPlanRowsAsync(rules, startOfToday);
        var model = new StaffApprovalsViewModel
        {
            Rows = rows,
            PendingPlanCount = rows.Count(r => r.Status == ApprovalStatus.Pending),
            Notice = TempData["Notice"] as string   // TempData: yönlendirmeden sonra bir kez okunan mesaj
        };
        return View(model);
    }

    // Bir satırın Onayla / Reddet / Geri al düğmesi. ids: satırdaki plan; reason: ret gerekçesi.
    [HttpPost("Decide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(List<int> ids, string decision, string? reason)
    {
        var error = await ChangeStatusAsync(ids, decision, reason);
        if (error != null) TempData["Notice"] = error;
        return RedirectToAction("Index");
    }

    // "Tümünü onayla": sayfada görünen bekleyen planların hepsi
    [HttpPost("ApproveAll")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveAll(List<int> ids)
    {
        var error = await ChangeStatusAsync(ids, "approve");
        if (error != null) TempData["Notice"] = error;
        return RedirectToAction("Index");
    }

    // Karar kuralları ve işlem kaydı ApprovalDecision sınıfında; personel kimliği giriş yapan kullanıcıdan alınır.
    // Karar kaydedildiyse öğrenciye "Onay sonucu bildirimi" yazılır (DecisionMailer).
    private async Task<string?> ChangeStatusAsync(List<int> ids, string decision, string? reason = null)
    {
        var staffId = CurrentUser.Id(User);
        var error = await new ApprovalDecision(_db).ApplyAsync(ids, decision, staffId, reason);
        if (error == null) await new DecisionMailer(_db, _mail).SendAsync(ids, decision);
        return error;
    }
}
