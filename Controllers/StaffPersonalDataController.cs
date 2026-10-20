using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin kişisel bilgilerinin tam hâli (/Staff/Students/{id}/Personal): yalnız Fakülte Yönetimi açar ve her açılış
// "Kişisel veri görüntülendi" olarak öğrenciye bağlı işlem kaydına yazılır (doküman §11). Listelerde T.C. ve IBAN maskelidir.
[Authorize(Roles = "Staff")]
[Route("Staff/Students/{id:int}/Personal")]
public class StaffPersonalDataController : Controller
{
    private readonly AppDbContext _db;

    public StaffPersonalDataController(AppDbContext db)
    {
        _db = db;
    }

    // NoStore: tam T.C. ve IBAN'ın göründüğü cevap tarayıcı önbelleğinde saklanmasın
    [HttpGet("")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index(int id)
    {
        var student = await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        Audit.Add(_db, CurrentUser.Id(User), "Kişisel veri görüntülendi", $"{TurkishText.Genitive(student.User.FullName)} T.C. ve IBAN bilgileri görüntülendi", student);
        await _db.SaveChangesAsync();

        var model = new StudentProfileViewModel
        {
            FullName = student.User.FullName,
            StudentNo = student.User.LoginNo,
            NationalId = student.NationalId ?? "—",
            Iban = RegistrationRules.FormatIban(student.Iban),
            Phone = RegistrationRules.FormatPhone(student.User.Phone),
            Email = student.User.Email ?? "—",
            EnrollmentYear = student.EnrollmentYear?.ToString() ?? "—"
        };
        ViewData["StudentId"] = id;
        return View(model);
    }
}
