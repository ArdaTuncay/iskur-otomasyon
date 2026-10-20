using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Bir QR okutmasının ne yapacağını belirler: kuralların sırası ve hata mesajları burada.
// Hem sayfa açılırken (özet kartı) hem "Onayla"ya basılınca (kayıt) kullanılır. Controller küçük kalsın diye ayrıldı.
public class QrScanEvaluator
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public QrScanEvaluator(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<QrScan> EvaluateAsync(Student student, string token)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var signingKey = _config["QrSigningKey"] ?? throw new InvalidOperationException("QrSigningKey ayarı bulunamadı.");
        var qr = new QrToken(signingKey, rules.QrRefreshSeconds);

        // 1) Token: imza ve süre
        var tokenResult = qr.Validate(token, DateTime.UtcNow, out var unitId, out var window);
        if (tokenResult == QrTokenResult.Expired) return Fail("Kod süresi doldu, kodu yeniden okutun.");
        if (tokenResult == QrTokenResult.Invalid) return Fail("Geçersiz kod. Birimdeki ekranda görünen kodu okutun.");

        // Programa katılımı sona eren (pasif) öğrenci giriş/çıkış yapamaz
        if (!await ProgramStatus.IsActiveAsync(_db, student.Id)) return Fail("Programa katılımın sona erdi; giriş/çıkış yapılamaz.");

        // 2) Bugün için onaylı plan günü
        var today = DateOnly.FromDateTime(DateTime.Now);
        var planDay = await PlanDayQueries.Approved(_db).Include(d => d.Unit).Include(d => d.Attendance)
            .FirstOrDefaultAsync(d => d.MonthlyPlan.StudentId == student.Id && d.WorkDate == today);
        if (planDay == null) return Fail("Bugün için onaylı bir çalışma günün yok.");

        // 3) Doğru birim (plan günündeki birim)
        if (planDay.UnitId != unitId)
        {
            return Fail($"Bu kod başka bir birime ait. {planDay.Unit.Name} biriminin kodunu okutmalısın.");
        }

        // 4) Sıra: kayıt yoksa giriş, girişli ve çıkışsızsa çıkış. Yön otomatiktir, çift giriş ya da girişsiz çıkış olamaz.
        var attendance = planDay.Attendance;
        if (attendance != null && attendance.CheckOutAt != null) return Fail("Bugünkü giriş ve çıkışın tamamlandı.");
        if (attendance != null && qr.WindowOf(attendance.CheckInAt) == window)
        {
            return Fail("Girişi bu kodla yaptın. Çıkış için kodun yenilenmesini bekleyip kodu yeniden okutmalısın.");
        }

        return new QrScan { IsCheckIn = attendance == null, Unit = planDay.Unit, Attendance = attendance, Rules = rules, PlanDay = planDay };
    }

    private static QrScan Fail(string message)
    {
        return new QrScan { Error = message };
    }
}

// Değerlendirmenin sonucu: hata varsa Error dolu, yoksa ne yapılacağı (giriş mi çıkış mı) ve hangi birimde
public class QrScan
{
    public string? Error { get; set; }
    public bool IsCheckIn { get; set; }
    public Unit? Unit { get; set; }
    public Attendance? Attendance { get; set; }   // çıkışta güncellenecek bugünkü kayıt
    public WorkDayRules? Rules { get; set; }
    public PlanDay? PlanDay { get; set; }         // bugünkü onaylı plan günü (vardiya: geç giriş ve saat için)
}
