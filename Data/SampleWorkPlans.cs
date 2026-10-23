using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Data;

// 104–120 numaralı örnek öğrencilerin planları ve girişleri (SampleStudentsSeeder çağırır; tarihler kurulum gününe göre).
// Her öğrenci haftada iki gün çalışır: dört gün düzeninden biri sırayla, her üçüncü öğrencinin ikinci günü öğleden sonra.
// Geçen ayın (dönemin içinde kalan günleri) ve bu ayın planı onaylı, bugünden önceki günler giriş-çıkışlı. Sunumda gösterilecek
// durumlar aşağıdaki listelerde: plan girmeyen, gelecek ayın bekleyen ve reddedilen planı, devamsız ve geç gelen öğrenci.
public static class SampleWorkPlans
{
    private static readonly (DayOfWeek First, DayOfWeek Second)[] Patterns =
    {
        (DayOfWeek.Tuesday, DayOfWeek.Thursday), (DayOfWeek.Monday, DayOfWeek.Wednesday),
        (DayOfWeek.Wednesday, DayOfWeek.Friday), (DayOfWeek.Monday, DayOfWeek.Thursday)
    };

    private static readonly string[] NoPlanThisMonth = { "107", "114" };                 // Aylık planlar'da "Plan yok"
    private static readonly string[] NextMonthPending = { "104", "109", "112", "117" };  // Onaylar'da bekleyen plan
    private const string NextMonthRejected = "110";                                      // gerekçeyle reddedilmiş plan
    private const string Absentee = "116";                                               // son günlerinde toplam 4 gün gelmedi
    private static readonly string[] LateComers = { "106", "118" };                      // son gününde geç giriş

    public static void Add(AppDbContext db, List<Student> students, Term term, User staff, DateOnly today)
    {
        var rules = new WorkDayRules(db.Settings.ToList());
        var holidays = db.Holidays.ToList();
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        for (var i = 0; i < students.Count; i++)
        {
            var student = students[i];
            var no = student.User.LoginNo;
            var unit = db.UnitAssignments.Local.First(a => a.Student == student).Unit;
            var pattern = Patterns[i % Patterns.Length];
            var secondShift = i % 3 == 1 ? WorkShift.Afternoon : WorkShift.Full;   // 105, 108, 111...; devamsız 116 tam gün

            var approved = new List<PlanDay>();   // geçen ayın ve bu ayın onaylı günleri (girişler bunlara yazılır)
            approved.AddRange(AddPlan(db, student, thisMonth.AddMonths(-1), ApprovalStatus.Approved,
                PatternDays(thisMonth.AddMonths(-1), pattern, secondShift, unit, term, holidays), staff));
            if (!NoPlanThisMonth.Contains(no))
            {
                approved.AddRange(AddPlan(db, student, thisMonth, ApprovalStatus.Approved,
                    PatternDays(thisMonth, pattern, secondShift, unit, term, holidays), staff));
            }
            if (NextMonthPending.Contains(no) || no == NextMonthRejected)
            {
                var status = no == NextMonthRejected ? ApprovalStatus.Rejected : ApprovalStatus.Pending;
                AddPlan(db, student, thisMonth.AddMonths(1), status, PatternDays(thisMonth.AddMonths(1), pattern, secondShift, unit, term, holidays), staff);
            }
            AddAttendance(approved.Where(d => d.WorkDate < today).ToList(), no, rules);
        }
    }

    // Ayın düzene uyan iş günleri; dönem dışı ve tatil günleri atlanır (tatil planda seçilemez)
    private static List<PlanDay> PatternDays(DateOnly month, (DayOfWeek First, DayOfWeek Second) pattern, WorkShift secondShift,
        Unit unit, Term term, List<Holiday> holidays)
    {
        var days = new List<PlanDay>();
        foreach (var date in PlanRules.WorkDaysOfMonth(month.Year, month.Month))
        {
            if (date < term.StartDate || date > term.EndDate || WorkDayRules.FindHoliday(date, holidays) != null) continue;
            if (date.DayOfWeek == pattern.First) days.Add(new PlanDay { WorkDate = date, Shift = WorkShift.Full, Unit = unit });
            if (date.DayOfWeek == pattern.Second) days.Add(new PlanDay { WorkDate = date, Shift = secondShift, Unit = unit });
        }
        return days;
    }

    // Günü olmayan plan (ör. dönem başlamadan önceki ay) eklenmez. Onaylı plan ayından önce, plan girme döneminde gönderilip
    // onaylanmış sayılır: onaydan önceki günler devamsızlık sayılmadığı için (AbsenceRules) karar ayın başından önce olmalı.
    // Gelecek ayın planı iki gün önce gönderilmiş; reddedilen plan dün reddedilmiş (bugün olsaydı Onaylar'da görünürdü).
    private static List<PlanDay> AddPlan(AppDbContext db, Student student, DateOnly month, ApprovalStatus status, List<PlanDay> days, User staff)
    {
        if (days.Count == 0) return days;
        var sentAt = status == ApprovalStatus.Approved ? Utc(month.AddDays(-10), new TimeOnly(10, 0)) : DateTime.UtcNow.AddDays(-2);
        var plan = new MonthlyPlan
        {
            Student = student, Year = month.Year, Month = month.Month, Status = status, Days = days, CreatedAt = sentAt, UpdatedAt = sentAt
        };
        if (status == ApprovalStatus.Approved)
        {
            plan.DecidedByUser = staff;
            plan.DecidedAt = sentAt.AddDays(5);
        }
        if (status == ApprovalStatus.Rejected)
        {
            plan.DecidedByUser = staff;
            plan.DecidedAt = DateTime.UtcNow.AddDays(-1);
            plan.RejectReason = "Birim bu ay farklı günler istiyor; günleri düzeltip yeniden gönderin.";
        }
        db.MonthlyPlans.Add(plan);
        return days;
    }

    // Bugünden önceki onaylı günlere giriş (vardiya başlangıcından 5 dk önce) ve çıkış (bitişten 2 dk sonra). Devamsız öğrencinin
    // en son günleri toplam 4 gün olana kadar (yarım gün 0,5) boş kalır: devamsızlık uyarısı (eşik 4) görünsün. Devamsızlık
    // tabloda tutulmaz, hesaplanır. Geç gelenin son gününde giriş 25 dk geç (tolerans 15 dk).
    private static void AddAttendance(List<PlanDay> pastDays, string no, WorkDayRules rules)
    {
        var newestFirst = pastDays.OrderByDescending(d => d.WorkDate).ToList();
        var missed = 0m;
        for (var k = 0; k < newestFirst.Count; k++)
        {
            var day = newestFirst[k];
            if (no == Absentee && missed < 4)
            {
                missed += PlanRules.Weight(day.Shift);
                continue;
            }
            var (start, end) = PlanRules.Times(day.Shift, rules);
            var checkIn = LateComers.Contains(no) && k == 0 ? start.AddMinutes(25) : start.AddMinutes(-5);
            day.Attendance = new Attendance
            {
                CheckInAt = Utc(day.WorkDate, checkIn),
                CheckOutAt = Utc(day.WorkDate, end.AddMinutes(2)),
                Hours = PlanRules.Hours(day.Shift, rules),
                IsLate = PlanRules.IsLate(day.Shift, checkIn, rules)
            };
        }
    }

    // Saatler yerel saat olarak düşünülür, veritabanına UTC yazılır (diğer bütün zamanlar gibi)
    private static DateTime Utc(DateOnly date, TimeOnly time) => date.ToDateTime(time, DateTimeKind.Local).ToUniversalTime();
}
