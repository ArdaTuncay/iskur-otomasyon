using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Data;

// Ana Sayfa dolu görünsün diye bir öğrenci için örnek hareketler ekler: geçen haftanın onaylı Salı ve Perşembe
// günleri (giriş-çıkış kayıtlarıyla) ve bu haftanın onaylı Salı ve Perşembe günleri (geçmişte kalanı girişli).
// Ayrıca Onaylar sayfası için iki örnek izin/mazeret talebi ekler.
// Tarihler sabit değildir, seed'in çalıştığı güne göre hesaplanır.
public static class ActivitySeeder
{
    public static void Add(AppDbContext db, Term term, Student student, User staff)
    {
        var thisMonday = WorkDayRules.StartOfWeek(DateOnly.FromDateTime(DateTime.Now));
        var lastMonday = thisMonday.AddDays(-7);

        // Geçen hafta: Salı ve Perşembe, giriş ve çıkış kayıtlarıyla
        AddApprovedDay(db, term, student, staff, lastMonday.AddDays(1));
        AddApprovedDay(db, term, student, staff, lastMonday.AddDays(3));
        AddAttendance(db, student, lastMonday.AddDays(1), new TimeOnly(8, 58), new TimeOnly(16, 0));
        AddAttendance(db, student, lastMonday.AddDays(3), new TimeOnly(9, 2), new TimeOnly(16, 1));

        // Bu hafta: onaylı Salı ve Perşembe
        AddThisWeekDay(db, term, student, staff, thisMonday.AddDays(1));
        AddThisWeekDay(db, term, student, staff, thisMonday.AddDays(3));
    }

    // Bu haftanın onaylı bir günü. Gün seed gününden önceyse giriş-çıkış kaydı da eklenir,
    // yoksa örnek veride sahte bir devamsızlık oluşurdu. (ExtraStudentsSeeder da kullanır)
    internal static void AddThisWeekDay(AppDbContext db, Term term, Student student, User staff, DateOnly date)
    {
        AddApprovedDay(db, term, student, staff, date);
        if (date < DateOnly.FromDateTime(DateTime.Now))
        {
            AddAttendance(db, student, date, new TimeOnly(8, 57), new TimeOnly(16, 2));
        }
    }

    // Öğrenci tarafındaki talep formu yapılana kadar Onaylar sayfasını denemek için iki örnek talep:
    // biri gelecek haftaya izin, diğeri bugüne mazeret. Tarihler seed gününe göre hesaplanır.
    public static void AddRequests(AppDbContext db, Student leaveStudent, Student excuseStudent)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var nextMonday = WorkDayRules.StartOfWeek(today).AddDays(7);

        db.Add(new AbsenceRequest
        {
            Student = leaveStudent,
            Type = RequestType.Leave,
            StartDate = nextMonday,
            EndDate = nextMonday.AddDays(4),
            Description = "Ailevi nedenler"
        });
        db.Add(new AbsenceRequest
        {
            Student = excuseStudent,
            Type = RequestType.Excuse,
            StartDate = today,
            EndDate = today,
            Description = "Hastalık nedeniyle gelemiyorum."
        });
    }

    private static void AddApprovedDay(AppDbContext db, Term term, Student student, User staff, DateOnly date)
    {
        db.Add(new WorkDaySelection
        {
            Student = student,
            Term = term,
            Unit = student.Unit,
            WorkDate = date,
            Status = ApprovalStatus.Approved,
            CreatedAt = DateTime.UtcNow.AddDays(-14),
            DecidedByUser = staff,
            DecidedAt = DateTime.UtcNow.AddDays(-13)
        });
    }

    private static void AddAttendance(AppDbContext db, Student student, DateOnly date, TimeOnly checkIn, TimeOnly checkOut)
    {
        db.Add(new Attendance
        {
            Student = student,
            Unit = student.Unit,
            WorkDate = date,
            CheckInAt = ToUtc(date, checkIn),
            CheckOutAt = ToUtc(date, checkOut)
        });
    }

    // Saatler yerel saat olarak düşünülür, veritabanına UTC yazılır (diğer tüm zamanlar gibi)
    private static DateTime ToUtc(DateOnly date, TimeOnly time)
    {
        return date.ToDateTime(time, DateTimeKind.Local).ToUniversalTime();
    }
}
