using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin İzin / Mazeret sayfası (/Student/Requests): talep formu ve "Taleplerim" listesi.
// Kurallar RequestRules'tadır; talep Pending olarak kaydedilir, personel Onaylar sayfasında karar verir.
// İsteğe bağlı belge AttachmentStore ile wwwroot dışına kaydedilir.
[Authorize(Roles = "Student")]
[Route("Student/Requests")]
public class StudentRequestsController : Controller
{
    private const int MaxListed = 10;
    private readonly AppDbContext _db;
    private readonly AttachmentStore _attachments;

    // IWebHostEnvironment: ASP.NET Core'un verdiği, proje klasörünün yolunu bilen nesne
    public StudentRequestsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _attachments = new AttachmentStore(env.ContentRootPath);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var model = new StudentRequestsViewModel
        {
            Sent = TempData["RequestSent"] != null,   // TempData: yönlendirmeden sonra bir kez okunan mesaj
            MyRequests = await GetMyRequestsAsync(student.Id)
        };
        return View(model);
    }

    // "Talebi Gönder". Öğrenci, formdan değil giriş yapan kullanıcıdan bulunur (başkası adına talep gönderilemez).
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(RequestForm form, IFormFile? attachment)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var existing = await _db.AbsenceRequests.Where(r => r.StudentId == student.Id).ToListAsync();
        var error = RequestRules.Validate(form.Type, form.StartDate, form.EndDate, form.Description, existing, today);
        if (error == null && attachment != null) error = AttachmentStore.Validate(attachment);
        if (error == null && !await ProgramStatus.IsActiveAsync(_db, student.Id)) error = "Programa katılımınız sona erdi; yeni talep gönderemezsiniz.";
        if (error != null)
        {
            // Hata: sayfa yazılan değerlerle yeniden gösterilir. Tarayıcı seçilen dosyayı geri dolduramaz.
            if (attachment != null) error += " Belgeyi yeniden seçin.";
            var model = new StudentRequestsViewModel
            {
                Form = form,
                Error = error,
                MyRequests = await GetMyRequestsAsync(student.Id)
            };
            return View("Index", model);
        }

        string? attachmentPath = null;
        if (attachment != null) attachmentPath = await _attachments.SaveAsync(attachment);

        _db.AbsenceRequests.Add(new AbsenceRequest
        {
            StudentId = student.Id,
            Type = form.Type,
            StartDate = form.StartDate!.Value,
            EndDate = form.Type == RequestType.Leave ? form.EndDate!.Value : form.StartDate!.Value,
            Description = form.Description!.Trim(),
            AttachmentPath = attachmentPath,
            Status = ApprovalStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["RequestSent"] = true;
        return RedirectToAction("Index");
    }

    // Son 10 talep, en yeniden eskiye
    private async Task<List<MyRequestRow>> GetMyRequestsAsync(int studentId)
    {
        var requests = await _db.AbsenceRequests
            .Where(r => r.StudentId == studentId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Take(MaxListed)
            .ToListAsync();

        var rows = new List<MyRequestRow>();
        foreach (var request in requests)
        {
            var row = new MyRequestRow
            {
                TypeLabel = request.Type == RequestType.Leave ? "İzin" : "Mazeret",
                DateText = DateText.Range(request.StartDate, request.EndDate),
                StatusLabel = "Bekliyor",
                ChipClass = "chip--warning"
            };
            if (request.Status == ApprovalStatus.Approved)
            {
                row.StatusLabel = "Onaylandı";
                row.ChipClass = "chip--success";
            }
            else if (request.Status == ApprovalStatus.Rejected)
            {
                row.StatusLabel = "Reddedildi";
                row.ChipClass = "chip--error";
            }
            rows.Add(row);
        }
        return rows;
    }

    private async Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);
    }
}
