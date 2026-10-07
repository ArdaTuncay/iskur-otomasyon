using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin giriş/çıkış geçmişi. "Son hareketler" listesi hem Ana Sayfa'da hem QR sayfasında aynıdır.
public static class AttendanceHistory
{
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
