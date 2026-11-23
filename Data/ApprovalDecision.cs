using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Onaylar sayfasındaki Onayla / Reddet / Geri al kararını veritabanına yazar ve her karar için bir işlem kaydı ekler
// (Ayarlar > İşlem kayıtları). Controller 150 satırı geçmesin ve karar kuralları tek yerde dursun diye ayrı sınıf.
public class ApprovalDecision
{
    private readonly AppDbContext _db;

    public ApprovalDecision(AppDbContext db)
    {
        _db = db;
    }

    // ids: planlar; decision: "approve", "reject" ya da "undo"; reason: ret gerekçesi (zorunlu). Hata varsa mesajını, yoksa null döner.
    // Eşzamanlılık: güncelleme "UPDATE ... WHERE Status = beklenen durum" olarak tek komutta yapılır. İki personel aynı
    // kaydı aynı anda değiştirmeye çalışırsa ikincisinin koşulu artık tutmaz, kayıt değişmez ve hiçbir şey kaydedilmez.
    public async Task<string?> ApplyAsync(List<int> ids, string decision, int staffId, string? reason = null)
    {
        ids = ids.Distinct().ToList();
        if (ids.Count == 0) return null;
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (decision == "reject" && reason == null) return "Planı reddederken gerekçe yazın.";
        if (reason?.Length > 500) return "Gerekçe en fazla 500 karakter olabilir.";
        if (decision != "approve" && decision != "reject" && decision != "undo") return "Geçersiz işlem.";

        // Onayla ve Reddet sadece bekleyen kayıtlara, Geri al sadece karar verilmiş kayıtlara uygulanır
        var undo = decision == "undo";
        var allowedNow = new List<ApprovalStatus> { ApprovalStatus.Pending };
        var newStatus = decision == "approve" ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        DateTime? decidedAt = DateTime.UtcNow;
        int? decidedBy = staffId;
        var resultText = decision == "approve" ? "onaylandı" : "reddedildi";
        if (undo)
        {
            allowedNow = new List<ApprovalStatus> { ApprovalStatus.Approved, ApprovalStatus.Rejected };
            newStatus = ApprovalStatus.Pending;
            decidedAt = null;
            decidedBy = null;
            resultText = "kararı geri alındı";
        }

        // Transaction: kayıtların hepsi birlikte değişir ya da hiçbiri (return olursa geri alınır)
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var plans = await _db.MonthlyPlans.Include(p => p.Student).ThenInclude(st => st.User).Include(p => p.Days)
            .Where(p => ids.Contains(p.Id)).ToListAsync();
        if (undo)
        {
            var error = await CheckPlanUndoAsync(plans);
            if (error != null) return error;
        }

        // Ayı tamamen geçmiş bir plan onaylanırsa girişleri olamayacağı için anlamsız olurdu: sadece reddedilebilir
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (decision == "approve" && plans.Any(p => p.Days.Count > 0 && p.Days.Max(d => d.WorkDate) < today))
        {
            return "Ayı geçmiş bir plan onaylanamaz; reddedebilirsiniz.";
        }

        var rejectReason = decision == "reject" ? reason : null;
        var changed = await _db.MonthlyPlans
            .Where(p => ids.Contains(p.Id) && allowedNow.Contains(p.Status))
            .ExecuteUpdateAsync(set => set
                .SetProperty(p => p.Status, newStatus)
                .SetProperty(p => p.DecidedByUserId, decidedBy)
                .SetProperty(p => p.DecidedAt, decidedAt)
                .SetProperty(p => p.RejectReason, rejectReason));
        if (changed != ids.Count)
        {
            return "Bazı kayıtlar başka bir personel tarafından değiştirilmişti, hiçbir işlem yapılmadı. Liste yenilendi.";
        }

        foreach (var p in plans)
        {
            var gerekce = rejectReason == null ? "" : $" (gerekçe: {rejectReason})";
            Audit.Add(_db, staffId, "Onay kararı", $"{TurkishText.Genitive(p.Student.User.FullName)} {p.Month:00}/{p.Year} planı {resultText}{gerekce}", p.Student);
        }
        await _db.SaveChangesAsync();   // işlem kayıtlarını yazar; durumlar yukarıda güncellendi
        await transaction.CommitAsync();
        return null;
    }

    // Planda Geri al kuralları: girişi yapılmış ya da izin alınmış günü olan planın kararı değişmez; reddedilen plan bekliyora dönerken
    // günlerinin birim kontenjanında yer olmalı (onaylı plan zaten yer tuttuğu için onu kontrol etmeye gerek yok).
    private async Task<string?> CheckPlanUndoAsync(List<MonthlyPlan> plans)
    {
        foreach (var plan in plans)
        {
            var dayIds = plan.Days.Select(d => d.Id).ToList();
            if (await _db.Attendances.AnyAsync(a => dayIds.Contains(a.PlanDayId))) return "Girişi yapılmış günü olan planın kararı geri alınamaz.";
            var dates = plan.Days.Select(d => d.WorkDate).ToList();
            if (await LeaveData.Active(_db).AnyAsync(l => l.StudentId == plan.StudentId && dates.Contains(l.Date))) return "İzin alınmış günü olan planın kararı geri alınamaz.";
            if (plan.Status != ApprovalStatus.Rejected) continue;

            foreach (var day in plan.Days)
            {
                // Birim satırı kilitlenir (plan gönderimindeki gibi): bu sırada bir öğrenci aynı son yeri alamaz
                var unit = (await _db.Units.FromSqlInterpolated($"SELECT * FROM Units WITH (UPDLOCK) WHERE Id = {day.UnitId}").ToListAsync()).Single();
                var used = await PlanDayQueries.Holding(_db).CountAsync(d => d.UnitId == day.UnitId && d.WorkDate == day.WorkDate);
                if (used >= unit.DailyQuota) return $"{day.WorkDate:d MMMM}: birim kontenjanı dolu, ret kararı geri alınamaz.";
            }
        }
        return null;
    }
}
