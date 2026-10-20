using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin güncel birimi: birim geçmişinde (UnitAssignments) bitişi boş olan satır. Birim atanmamışsa null.
public static class CurrentUnit
{
    public static Task<Unit?> ForStudentAsync(AppDbContext db, int studentId)
    {
        return db.UnitAssignments
            .Where(a => a.StudentId == studentId && a.EndDate == null)
            .Select(a => a.Unit)
            .FirstOrDefaultAsync();
    }

    // Listeler için bütün öğrencilerin güncel birim adları: öğrenci numarası (Id) -> birim adı
    public static Task<Dictionary<int, string>> NamesAsync(AppDbContext db)
    {
        return db.UnitAssignments.Include(a => a.Unit)
            .Where(a => a.EndDate == null)
            .ToDictionaryAsync(a => a.StudentId, a => a.Unit.Name);
    }
}
