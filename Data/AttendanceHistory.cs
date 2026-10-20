using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin giriş/çıkış geçmişi. "Son hareketler" (Ana Sayfa, QR) ve "Bu ay çalışılan" (Ana Sayfa, Öğrenciler)
// her yerde aynı koddan gelir. Devam kaydı plan gününe bağlı olduğu için öğrenci ve tarih plan gününden okunur.
public static class AttendanceHistory
{
    // Bu ay çalışılan saat
    public static Task<decimal> GetWorkedHoursThisMonthAsync(AppDbContext db, int studentId)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        return GetWorkedHoursAsync(db, studentId, monthStart, monthStart.AddMonths(1).AddDays(-1));
    }

    // İki tarih arasında (ikisi de dahil) çıkışı yapılmış her günün saati toplanır (tam gün 7, yarım gün 3,5;
    // saat çıkışta kayda yazılır). Raporlar da bunu kullanır.
    public static Task<decimal> GetWorkedHoursAsync(AppDbContext db, int studentId, DateOnly from, DateOnly to)
    {
        return db.Attendances
            .Where(a => a.PlanDay.MonthlyPlan.StudentId == studentId && a.CheckOutAt != null)
            .Where(a => a.PlanDay.WorkDate >= from && a.PlanDay.WorkDate <= to)
            .SumAsync(a => a.Hours ?? 0);
    }

    // Son 3 giriş/çıkış hareketi. Her kayıt en fazla iki hareket üretir (giriş ve çıkış).
    public static async Task<List<ActivityItem>> GetRecentActivitiesAsync(AppDbContext db, int studentId)
    {
        var recentRecords = await db.Attendances
            .Where(a => a.PlanDay.MonthlyPlan.StudentId == studentId)
            .OrderByDescending(a => a.CheckInAt)
            .Take(3)
            .ToListAsync();

        // Veritabanında zamanlar UTC saklanır, ekranda yerel saat gösterilir
        var activities = new List<ActivityItem>();
        foreach (var record in recentRecords)
        {
            activities.Add(new ActivityItem { Type = "Giriş", Time = record.CheckInAt.ToLocalTime() });
            if (record.CheckOutAt != null)
            {
                activities.Add(new ActivityItem { Type = "Çıkış", Time = record.CheckOutAt.Value.ToLocalTime() });
            }
        }
        return activities.OrderByDescending(a => a.Time).Take(3).ToList();
    }
}
