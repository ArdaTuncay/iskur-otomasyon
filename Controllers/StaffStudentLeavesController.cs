using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin izinleri (/Staff/Students/{id}/Leaves), salt okunur: izin hakkı özeti ve bütün izinler (geçmiş yıllar ve geri
// alınanlar dahil). 19 Kasım'da izin talepleri kalktı: izni öğrenci kendi takviminden alır, onay yoktur.
// Üç personel rolü açar, her rol kendi kapsamındaki öğrenciyi görür (StudentScope).
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Students/{id:int}/Leaves")]
public class StaffStudentLeavesController : Controller
{
    private readonly AppDbContext _db;

    public StaffStudentLeavesController(AppDbContext db)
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
        var model = new StaffStudentLeavesViewModel
        {
            StudentId = student.Id,
            StudentName = student.User.FullName,
            Leave = await LeaveData.SummaryAsync(_db, id, rules),
            Rows = await LeaveData.RowsAsync(_db, id)
        };
        return View(model);
    }
}
