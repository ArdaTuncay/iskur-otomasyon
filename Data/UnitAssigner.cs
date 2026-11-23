using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrenciye birim atar: güncel atama bugün kapanır, yenisi bugün başlar, işlem kaydı yazılır (birim geçmişi korunur).
// Tek öğrenci formu (StaffStudentUnitController) ve toplu atama (StaffStudentUnitBulkController) aynı kuralı kullanır.
// Transaction'ı çağıran açar; toplu atamada hepsi ya birlikte kaydedilir ya hiçbiri.
public static class UnitAssigner
{
    // student.User yüklenmiş olmalı (işlem kaydındaki ad için). Öğrenci zaten bu birimdeyse bir şey yapmaz, false döner.
    public static async Task<bool> AssignAsync(AppDbContext db, Student student, Unit unit, int assignedByUserId)
    {
        var current = await db.UnitAssignments.Include(a => a.Unit).FirstOrDefaultAsync(a => a.StudentId == student.Id && a.EndDate == null);
        if (current?.UnitId == unit.Id) return false;

        // Önce eski atama kapanır, sonra yenisi açılır: "tek güncel birim" indeksi ikisini aynı anda açık görmesin
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (current != null)
        {
            current.EndDate = today;
            await db.SaveChangesAsync();
        }
        db.UnitAssignments.Add(new UnitAssignment { StudentId = student.Id, UnitId = unit.Id, StartDate = today, AssignedByUserId = assignedByUserId });
        var previous = current == null ? "" : $" (önceki: {current.Unit.Name})";
        Audit.Add(db, assignedByUserId, "Birim atandı", $"{TurkishText.Genitive(student.User.FullName)} birimi {unit.Name} oldu{previous}", student);
        await db.SaveChangesAsync();
        return true;
    }
}
