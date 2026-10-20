using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Fakülte Yönetimi'nin aylık planları ve izin/mazeret taleplerini onayladığı sayfa (/Staff/Approvals).
// Listede bekleyen kayıtlar ve bugün karar verilenler görünür; bugünkü karar "Geri al" ile değiştirilebilir.
// Kararı yazan kod Data/ApprovalDecision.cs'te.
[Authorize(Roles = "Staff")]
[Route("Staff/Approvals")]
public class StaffApprovalsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AttachmentStore _attachments;
    private readonly MailSender _mail;

    // IConfiguration: appsettings.json'daki ayarlar (Mail bölümü)
    public StaffApprovalsController(AppDbContext db, IWebHostEnvironment env, IConfiguration config)
    {
        _db = db;
        _attachments = new AttachmentStore(env.ContentRootPath);
        _mail = new MailSender(config, env.ContentRootPath);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string tab = "plan")
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var startOfToday = DateTime.Today.ToUniversalTime();   // yerel gün başlangıcı, veritabanındaki gibi UTC

        var loader = new ApprovalRowLoader(_db);
        var planRows = await loader.GetPlanRowsAsync(rules, startOfToday);
        var requestRows = await loader.GetRequestRowsAsync(startOfToday);

        var model = new StaffApprovalsViewModel
        {
            Tab = tab == "request" ? "request" : "plan",
            PendingPlanCount = planRows.Count(r => r.Status == ApprovalStatus.Pending),
            PendingRequestCount = requestRows.Count(r => r.Status == ApprovalStatus.Pending),
            Notice = TempData["Notice"] as string   // TempData: yönlendirmeden sonra bir kez okunan mesaj
        };
        model.Rows = tab == "request" ? requestRows : planRows;
        return View(model);
    }

    // Talebe eklenen belgeyi yeni sekmede gösterir. Dosya wwwroot dışında olduğu için sadece buradan,
    // personel girişiyle açılabilir. nosniff: tarayıcı dosyayı söylenen türden başka bir şey sanmasın.
    [HttpGet("Attachment/{id:int}")]
    public async Task<IActionResult> Attachment(int id)
    {
        var request = await _db.AbsenceRequests.FirstOrDefaultAsync(r => r.Id == id);
        if (request?.AttachmentPath == null) return NotFound();

        var path = _attachments.GetFullPath(request.AttachmentPath);
        if (path == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, AttachmentStore.GetContentType(path));
    }

    // Bir satırın Onayla / Reddet / Geri al düğmesi. kind: "plan" ya da "request"; ids: satırdaki kayıt; reason: ret gerekçesi.
    [HttpPost("Decide")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(string kind, List<int> ids, string decision, string? reason)
    {
        var error = await ChangeStatusAsync(kind, ids, decision, reason);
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

    // Karar kuralları ve işlem kaydı ApprovalDecision sınıfında; personel kimliği giriş yapan kullanıcıdan alınır.
    // Karar kaydedildiyse öğrenciye "Onay sonucu bildirimi" yazılır (DecisionMailer).
    private async Task<string?> ChangeStatusAsync(string kind, List<int> ids, string decision, string? reason = null)
    {
        var staffId = CurrentUser.Id(User);
        var error = await new ApprovalDecision(_db).ApplyAsync(kind, ids, decision, staffId, reason);
        if (error == null) await new DecisionMailer(_db, _mail).SendAsync(kind, ids, decision);
        return error;
    }
}
