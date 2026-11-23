using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencinin bir ayının takvimini hazırlar: her iş gününün durumu (takvim rengi), dersle çakışan vardiyalar, sınav günü
// ve öğrencinin planındaki seçim. Plan sayfası gösterirken ve kaydı doğrularken aynı kodu kullanır.
public class PlanMonthLoader
{
    private readonly AppDbContext _db;

    public PlanMonthLoader(AppDbContext db)
    {
        _db = db;
    }

    public class MonthData
    {
        public WorkDayRules Rules { get; set; } = null!;
        public Unit Unit { get; set; } = null!;
        public MonthlyPlan? Plan { get; set; }
        public List<PlanCalendarDay> Days { get; set; } = new();
        // Ay başı/sonundaki yarım haftalarda komşu ayın plan günleri (haftalık en fazla kuralı için): tarih -> ağırlık
        public Dictionary<DateOnly, decimal> OtherMonthWeights { get; set; } = new();
    }

    // unit: öğrencinin güncel birimi (controller bulur; birimi olmayan öğrenci bu sayfaya gelmez)
    public async Task<MonthData> LoadAsync(Student student, Unit unit, int year, int month, DateOnly today)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var workDays = PlanRules.WorkDaysOfMonth(year, month);
        var first = workDays[0];
        var last = workDays[^1];

        var plan = await _db.MonthlyPlans.Include(p => p.Days)
            .FirstOrDefaultAsync(p => p.StudentId == student.Id && p.Year == year && p.Month == month);
        var terms = await _db.Terms.ToListAsync();
        var holidays = await _db.Holidays.ToListAsync();
        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id).ToListAsync();
        var leaveDates = await LeaveData.Active(_db)
            .Where(l => l.StudentId == student.Id && l.Date >= first && l.Date <= last).Select(l => l.Date).ToListAsync();

        // Aynı birimde diğer öğrencilerin yer tutan (bekleyen + onaylı) günleri: tarih -> öğrenci sayısı
        var othersByDate = await PlanDayQueries.Holding(_db)
            .Where(d => d.UnitId == unit.Id && d.MonthlyPlan.StudentId != student.Id && d.WorkDate >= first && d.WorkDate <= last)
            .GroupBy(d => d.WorkDate)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        var data = new MonthData { Rules = rules, Unit = unit, Plan = plan };
        foreach (var date in workDays)
        {
            var term = terms.FirstOrDefault(t => t.StartDate <= date && date <= t.EndDate);
            var lessonsOfDay = lessons.Where(l => l.TermId == term?.Id && l.DayOfWeek == date.DayOfWeek).ToList();
            var own = plan?.Days.FirstOrDefault(d => d.WorkDate == date);
            var holiday = WorkDayRules.FindHoliday(date, holidays);

            var day = new PlanCalendarDay
            {
                Date = date,
                Shift = own?.Shift,
                HolidayName = holiday?.Name,
                IsExamDay = PlanRules.IsExamDay(date, term),
                IsLeave = leaveDates.Contains(date),
                FullConflict = PlanRules.HasLessonConflict(WorkShift.Full, lessonsOfDay, rules),
                MorningConflict = PlanRules.HasLessonConflict(WorkShift.Morning, lessonsOfDay, rules),
                AfternoonConflict = PlanRules.HasLessonConflict(WorkShift.Afternoon, lessonsOfDay, rules),
                LessonText = string.Join(", ", lessonsOfDay.OrderBy(l => l.StartTime).Select(l => $"{l.StartTime:HH:mm}–{l.EndTime:HH:mm}"))
            };
            day.Status = GetStatus(day, term, holiday, own, othersByDate.GetValueOrDefault(date), unit.DailyQuota, today);
            data.Days.Add(day);
        }

        data.OtherMonthWeights = await GetOtherMonthWeightsAsync(student.Id, first, last);
        return data;
    }

    // Sıra önemli: tatil, dönem dışı, geçmiş, kontenjan, ders. Kontenjan sonradan düşse de öğrencinin mevcut günü korunur.
    private static PlanDayStatus GetStatus(PlanCalendarDay day, Term? term, Holiday? holiday, PlanDay? own, int othersCount, int quota, DateOnly today)
    {
        if (holiday != null) return PlanDayStatus.Holiday;
        if (term == null) return PlanDayStatus.OutOfTerm;
        if (day.Date <= today) return PlanDayStatus.Past;
        if (othersCount >= quota && own == null) return PlanDayStatus.QuotaFull;
        if (day.FullConflict) return PlanDayStatus.LessonDay;
        return PlanDayStatus.Open;
    }

    // Ayın ilk ve son haftasına düşen komşu ay günleri (öğrencinin yer tutan planlarından)
    private async Task<Dictionary<DateOnly, decimal>> GetOtherMonthWeightsAsync(int studentId, DateOnly first, DateOnly last)
    {
        var from = WorkDayRules.StartOfWeek(first);
        var to = WorkDayRules.StartOfWeek(last).AddDays(4);
        var days = await PlanDayQueries.Holding(_db)
            .Where(d => d.MonthlyPlan.StudentId == studentId && d.WorkDate >= from && d.WorkDate <= to)
            .Where(d => d.WorkDate < first || d.WorkDate > last)
            .ToListAsync();
        return days.ToDictionary(d => d.WorkDate, d => PlanRules.Weight(d.Shift));
    }
}
