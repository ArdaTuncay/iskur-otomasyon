using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Data;

// Örnek öğrencilerin aylık planları ve girişleri (SampleStudentsSeeder çağırır; tarihler kurulum gününe göre):
// Elif: onaylı planında bugün tam gün (QR demosu), önceki iki iş günü giriş-çıkışlı, sonraki iki iş günü planlı;
// bir haftada en fazla 3 gün (Ayarlar'daki sınır), sığmayan gün eklenmez.
// Mert: gelecek ayın planı onay bekliyor: her hafta Salı tam gün + Perşembe öğleden sonra; ilk Pazartesi sabahı dersli
// (sarı gün), açıklamasıyla. Onaylı plan bir hafta önce onaylanmış sayılır; "bugün" olsaydı Onaylar'da bugünün kararı görünürdü.
public static class SamplePlans
{
    public static void Add(AppDbContext db, Student elif, Student mert, User staff, DateOnly today)
    {
        var rules = new WorkDayRules(db.Settings.ToList());
        var elifUnit = db.UnitAssignments.Local.First(a => a.Student == elif).Unit;
        var mertUnit = db.UnitAssignments.Local.First(a => a.Student == mert).Unit;

        // Elif: bugün, önceki iki ve sonraki iki iş günü (dönem başından önceki günler hariç); ay değişirse iki plan olur.
        // Bir haftaya en fazla MaxDaysPerWeek (3) gün girer. Bugün ilk eklenir ki QR demosunun günü hep planda olsun.
        var plans = new Dictionary<(int, int), MonthlyPlan>();
        var daysPerWeek = new Dictionary<DateOnly, int>();   // haftanın Pazartesi'si → o haftaya eklenen gün
        foreach (var offset in new[] { 0, -1, -2, 1, 2 })
        {
            var date = WorkDayFrom(today, offset);
            var term = db.Terms.Local.FirstOrDefault(t => t.IsActive);
            if (term != null && date < term.StartDate) continue;
            var monday = WorkDayRules.StartOfWeek(date);
            var used = daysPerWeek.GetValueOrDefault(monday);
            if (used >= rules.MaxDaysPerWeek) continue;
            daysPerWeek[monday] = used + 1;

            var plan = GetPlan(db, plans, elif, date, staff);
            var day = new PlanDay { WorkDate = date, Shift = WorkShift.Full, Unit = elifUnit };
            plan.Days.Add(day);
            if (offset < 0)
            {
                // Saatler yerel saat olarak düşünülür, veritabanına UTC yazılır (diğer bütün zamanlar gibi)
                day.Attendance = new Attendance
                {
                    CheckInAt = date.ToDateTime(new TimeOnly(8, 56), DateTimeKind.Local).ToUniversalTime(),
                    CheckOutAt = date.ToDateTime(new TimeOnly(16, 2), DateTimeKind.Local).ToUniversalTime(),
                    Hours = PlanRules.Hours(WorkShift.Full, rules)
                };
            }
        }

        // Mert: gelecek ayın bekleyen planı
        var next = new DateOnly(today.Year, today.Month, 1).AddMonths(1);
        var mertPlan = new MonthlyPlan
        {
            Student = mert, Year = next.Year, Month = next.Month, Status = ApprovalStatus.Pending,
            StudentNote = "İlk hafta başka boş günüm olmadığı için Pazartesi sabahını da yazdım.",
            CreatedAt = DateTime.UtcNow.AddDays(-1), UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
        var firstMonday = true;
        foreach (var date in PlanRules.WorkDaysOfMonth(next.Year, next.Month))
        {
            WorkShift? shift = date.DayOfWeek == DayOfWeek.Tuesday ? WorkShift.Full : date.DayOfWeek == DayOfWeek.Thursday ? WorkShift.Afternoon : null;
            var conflict = false;
            if (date.DayOfWeek == DayOfWeek.Monday && firstMonday)
            {
                shift = WorkShift.Morning;
                conflict = true;   // Mert'in Pazartesi 09:00–12:00 dersi var
                firstMonday = false;
            }
            if (shift != null) mertPlan.Days.Add(new PlanDay { WorkDate = date, Shift = shift.Value, Unit = mertUnit, HasLessonConflict = conflict });
        }
        db.MonthlyPlans.Add(mertPlan);
    }

    private static MonthlyPlan GetPlan(AppDbContext db, Dictionary<(int, int), MonthlyPlan> plans, Student student, DateOnly date, User staff)
    {
        if (plans.TryGetValue((date.Year, date.Month), out var plan)) return plan;
        plan = new MonthlyPlan
        {
            Student = student, Year = date.Year, Month = date.Month, Status = ApprovalStatus.Approved,
            CreatedAt = DateTime.UtcNow.AddDays(-30), UpdatedAt = DateTime.UtcNow.AddDays(-30),
            DecidedByUser = staff, DecidedAt = DateTime.UtcNow.AddDays(-29)
        };
        plans[(date.Year, date.Month)] = plan;
        db.MonthlyPlans.Add(plan);
        return plan;
    }

    // Bugünden "offset" iş günü önce/sonra (hafta sonu atlanır); offset 0 ise bugünün kendisi
    private static DateOnly WorkDayFrom(DateOnly today, int offset)
    {
        var date = today;
        var step = offset < 0 ? -1 : 1;
        for (var moved = 0; moved < Math.Abs(offset);)
        {
            date = date.AddDays(step);
            if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday) moved++;
        }
        return date;
    }
}
