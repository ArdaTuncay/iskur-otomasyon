using IskurOtomasyon.Models;

namespace IskurOtomasyon.Data;

// Öğrencinin gönderdiği aylık planı yazar: plan bekliyora döner (yeni ya da düzeltilmiş), önceki karar ve ret gerekçesi
// temizlenir (geçmişi işlem kaydında), günler baştan yazılır. Birim, plan anındaki güncel birimdir.
// Fakülte Yönetimi'nin yarından sonraki günleri değiştirmesi de burada (UpdateFutureDays).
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
        foreach (var day in data.Days.Where(d => d.IsChosen))
        {
            plan.Days.Add(new PlanDay { WorkDate = day.Date, UnitId = data.Unit.Id, HasLessonConflict = day.HasConflict });
        }
        return plan;
    }

    // Fakülte Yönetimi düzenlemesi (gereksinim §2.1): yalnız yarından sonraki günler değişir; geçmiş günler ve girişleri,
    // planın durumu ve kararı olduğu gibi kalır. Çıkarılan gün silinir, yeni gün eklenir.
    // Dönen liste işlem kaydına yazılır ("+12 Kasım", "−14 Kasım").
    public static List<string> UpdateFutureDays(AppDbContext db, MonthlyPlan plan, PlanMonthLoader.MonthData data, DateOnly today)
    {
        var changes = new List<string>();
        foreach (var day in data.Days.Where(d => d.Date > today))
        {
            var existing = plan.Days.FirstOrDefault(p => p.WorkDate == day.Date);
            var name = day.Date.ToString("d MMMM");
            if (!day.IsChosen && existing != null)
            {
                db.PlanDays.Remove(existing);
                changes.Add($"−{name}");
            }
            else if (day.IsChosen && existing == null)
            {
                plan.Days.Add(new PlanDay { WorkDate = day.Date, UnitId = data.Unit.Id, HasLessonConflict = day.HasConflict });
                changes.Add($"+{name}");
            }
        }
        if (changes.Count > 0) plan.UpdatedAt = DateTime.UtcNow;
        return changes;
    }
}
