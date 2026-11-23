using IskurOtomasyon.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrenciler listesinde toplu birim atama (POST /Staff/Students/Unit; 19 Kasım toplantısı, madde 6). Listede "Seç" ile
// işaretlenen öğrencilerin hepsine tek seferde aynı birim atanır; kural tekli formdakiyle aynı (UnitAssigner).
// Yalnız Fakülte Yönetimi; pasif öğrenci de seçilebilir (kullanıcı kararı, 23 Kasım). Zaten o birimde olan öğrenci atlanır.
[Authorize(Roles = "Staff")]
[Route("Staff/Students/Unit")]
public class StaffStudentUnitBulkController : Controller
{
    private readonly AppDbContext _db;

    public StaffStudentUnitBulkController(AppDbContext db)
    {
        _db = db;
    }

    // studentIds: işaretlenen öğrenciler; back: listenin filtreli adresi (seçim kapalı), işlemden sonra oraya dönülür
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(List<int> studentIds, int unitId, string? back)
    {
        var unit = await _db.Units.FirstOrDefaultAsync(u => u.Id == unitId);
        var visible = await StudentScope.ForAsync(_db, User);
        var students = await visible.Include(s => s.User).Where(s => studentIds.Contains(s.Id)).ToListAsync();
        if (unit == null || students.Count == 0)
        {
            TempData["StudentError"] = "Birim atamak için en az bir öğrenci ve bir birim seçin.";
            return RedirectBack(back);
        }

        // Hepsi tek transaction'da: biri hata verirse hiçbiri kaydedilmez
        var assigned = 0;
        await using var transaction = await _db.Database.BeginTransactionAsync();
        foreach (var student in students)
        {
            if (await UnitAssigner.AssignAsync(_db, student, unit, CurrentUser.Id(User))) assigned++;
        }
        await transaction.CommitAsync();

        var skipped = students.Count - assigned;
        string message;
        if (assigned == 0) message = $"Seçilen öğrenciler zaten {unit.Name} birimindeydi.";
        else if (skipped == 0) message = $"{assigned} öğrencinin birimi {unit.Name} oldu.";
        else message = $"{assigned} öğrencinin birimi {unit.Name} oldu. {skipped} öğrenci zaten bu birimdeydi.";
        TempData["StudentSaved"] = message;
        return RedirectBack(back);
    }

    // Yalnız uygulama içi adrese dönülür (dışarıya yönlendirme olmasın)
    private IActionResult RedirectBack(string? back)
    {
        if (!string.IsNullOrEmpty(back) && Url.IsLocalUrl(back)) return LocalRedirect(back);
        return RedirectToAction("Index", "StaffStudents");
    }
}
