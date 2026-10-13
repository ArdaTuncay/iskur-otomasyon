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

    // kind: "day" ya da "request"; decision: "approve", "reject" ya da "undo". Hata varsa mesajını, yoksa null döner.
    // Eşzamanlılık: güncelleme "UPDATE ... WHERE Status = beklenen durum" olarak tek komutta yapılır. İki personel aynı
    // kaydı aynı anda değiştirmeye çalışırsa ikincisinin koşulu artık tutmaz, kayıt değişmez ve hiçbir şey kaydedilmez.
    public async Task<string?> ApplyAsync(string kind, List<int> ids, string decision, int staffId)
    {
        ids = ids.Distinct().ToList();
        if (ids.Count == 0) return null;
        if ((kind != "day" && kind != "request") || (decision != "approve" && decision != "reject" && decision != "undo"))
        {
            return "Geçersiz işlem.";
        }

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

        int changed;
        if (kind == "day")
        {
            var selections = await _db.WorkDaySelections.Include(s => s.Student).ThenInclude(st => st.User)
                .Where(s => ids.Contains(s.Id)).ToListAsync();
            if (undo)
            {
                var error = await CheckDayUndoAsync(selections);
                if (error != null) return error;
            }

            // Geçmiş bir gün onaylanırsa girişi olamayacağı için hemen devamsızlık sayılırdı: sadece reddedilebilir
            if (decision == "approve" && selections.Any(s => s.WorkDate < DateOnly.FromDateTime(DateTime.Now)))
            {
                return "Tarihi geçmiş bir gün onaylanamaz; bu günleri reddedebilirsiniz.";
            }

            changed = await _db.WorkDaySelections
                .Where(s => ids.Contains(s.Id) && allowedNow.Contains(s.Status))
                .ExecuteUpdateAsync(set => set
                    .SetProperty(s => s.Status, newStatus)
                    .SetProperty(s => s.DecidedByUserId, decidedBy)
                    .SetProperty(s => s.DecidedAt, decidedAt));

            foreach (var s in selections)
            {
                AddLog(staffId, $"{TurkishText.Genitive(s.Student.User.FullName)} {s.WorkDate:d MMMM} çalışma günü {resultText}");
            }
        }
        else
        {
            var requests = await _db.AbsenceRequests.Include(r => r.Student).ThenInclude(st => st.User)
                .Where(r => ids.Contains(r.Id)).ToListAsync();

            changed = await _db.AbsenceRequests
                .Where(r => ids.Contains(r.Id) && allowedNow.Contains(r.Status))
                .ExecuteUpdateAsync(set => set
                    .SetProperty(r => r.Status, newStatus)
                    .SetProperty(r => r.DecidedByUserId, decidedBy)
                    .SetProperty(r => r.DecidedAt, decidedAt));

            foreach (var r in requests)
            {
                var typeText = r.Type == RequestType.Leave ? "izin" : "mazeret";
                AddLog(staffId, $"{TurkishText.Genitive(r.Student.User.FullName)} {typeText} talebi {resultText}");
            }
        }

        if (changed != ids.Count)
        {
            return "Bazı kayıtlar başka bir personel tarafından değiştirilmişti, hiçbir işlem yapılmadı. Liste yenilendi.";
        }
        await _db.SaveChangesAsync();   // sadece işlem kayıtlarını ekler; durumlar yukarıda güncellendi
        await transaction.CommitAsync();
        return null;
    }

    // Gün seçiminde Geri al kuralları: girişi yapılmış günün kararı değişmez; reddedilen gün bekliyora dönerken
    // birimin o günkü kontenjanında yer olmalı (onaylı gün zaten yer tuttuğu için onu kontrol etmeye gerek yok).
    private async Task<string?> CheckDayUndoAsync(List<WorkDaySelection> selections)
    {
        foreach (var selection in selections)
        {
            if (await _db.Attendances.AnyAsync(a => a.StudentId == selection.StudentId && a.WorkDate == selection.WorkDate))
            {
                return "Girişi yapılmış bir günün kararı geri alınamaz.";
            }
            if (selection.Status != ApprovalStatus.Rejected) continue;

            // Birim satırı kilitlenir (Gün Seçimi'ndeki gibi): bu sırada bir öğrenci aynı son yeri alamaz
            var unit = (await _db.Units
                .FromSqlInterpolated($"SELECT * FROM Units WITH (UPDLOCK) WHERE Id = {selection.UnitId}")
                .ToListAsync()).Single();
            var used = await _db.WorkDaySelections.CountAsync(s => s.UnitId == selection.UnitId &&
                s.WorkDate == selection.WorkDate &&
                (s.Status == ApprovalStatus.Pending || s.Status == ApprovalStatus.Approved));
            if (used >= unit.DailyQuota)
            {
                return $"{selection.WorkDate:d MMMM}: birim kontenjanı dolu, ret kararı geri alınamaz.";
            }
        }
        return null;
    }

    private void AddLog(int staffId, string detail)
    {
        _db.AuditLogs.Add(new AuditLog { UserId = staffId, Action = "Onay kararı", Detail = detail });
    }
}
