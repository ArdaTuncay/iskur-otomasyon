using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin giriş/çıkış geçmişi. "Son hareketler" (Ana Sayfa, QR) ve "Bu ay çalışılan" (Ana Sayfa, Öğrenciler)
// her yerde aynı koddan gelir.
public static class AttendanceHistory
{
    // Bu ay çalışılan saat
    public static async Task<int> GetWorkedHoursThisMonthAsync(AppDbContext db, int studentId, int hoursPerDay)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        return await GetWorkedHoursAsync(db, studentId, hoursPerDay, monthStart, monthStart.AddMonths(1).AddDays(-1));
    }

    // İki tarih arasında (ikisi de dahil) çıkışı yapılmış (tamamlanmış) her gün, günlük çalışma saati kadar sayılır
    // (09:00–16:00 için 7). Raporlar'daki dönem görünümü de bunu kullanır.
    public static async Task<int> GetWorkedHoursAsync(AppDbContext db, int studentId, int hoursPerDay, DateOnly from, DateOnly to)
    {
        var completedDays = await db.Attendances.CountAsync(a =>
            a.StudentId == studentId && a.CheckOutAt != null && a.WorkDate >= from && a.WorkDate <= to);
        return completedDays * hoursPerDay;
    }

    // Son 3 giriş/çıkış hareketi. Her kayıt en fazla iki hareket üretir (giriş ve çıkış).
    public static async Task<List<ActivityItem>> GetRecentActivitiesAsync(AppDbContext db, int studentId)
    {
        var recentRecords = await db.Attendances
            .Where(a => a.StudentId == studentId)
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
