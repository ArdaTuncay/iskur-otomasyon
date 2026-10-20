using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Data;

// Öğrencinin gönderdiği aylık planı yazar: plan bekliyora döner (yeni ya da düzeltilmiş), önceki karar ve ret gerekçesi
// temizlenir (geçmişi işlem kaydında), günler baştan yazılır. Birim, plan anındaki güncel birimdir.
// Kontroller (kurallar, düzenlenebilirlik, girişli gün) çağıranda yapılır; kayıt çağıranın SaveChanges'iyle yazılır.
public static class PlanWriter
{
    public static MonthlyPlan Save(AppDbContext db, Student student, PlanMonthLoader.MonthData data, int year, int month, string? note)
    {
        var plan = data.Plan ?? new MonthlyPlan { StudentId = student.Id, Year = year, Month = month };
        if (data.Plan == null) db.MonthlyPlans.Add(plan);
        plan.Status = ApprovalStatus.Pending;
        plan.StudentNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        plan.UpdatedAt = DateTime.UtcNow;
        plan.DecidedByUserId = null;
        plan.DecidedAt = null;
        plan.RejectReason = null;

        db.PlanDays.RemoveRange(plan.Days);
        foreach (var day in data.Days.Where(d => d.Shift != null))
        {
            plan.Days.Add(new PlanDay
            {
                WorkDate = day.Date, Shift = day.Shift!.Value, UnitId = data.Unit.Id, HasLessonConflict = PlanRules.IsConflicting(day)
            });
        }
        return plan;
    }
}
