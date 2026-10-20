using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin programdaki durumu: açık katılım dönemi (bitişi boş) varsa aktiftir. Pasif öğrenci giriş yapıp geçmişini
// görebilir ama gün seçemez, QR okutamaz ve yeni izin/mazeret talebi gönderemez (öneri uygulandı: VERITABANI.md §7).
public static class ProgramStatus
{
    public static Task<bool> IsActiveAsync(AppDbContext db, int studentId)
    {
        return db.ProgramPeriods.AnyAsync(p => p.StudentId == studentId && p.EndDate == null);
    }
}
