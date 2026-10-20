using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Gün Seçimi sayfasının haftasını hazırlar: gelecek haftanın Pazartesi–Cuma günleri ve her günün durumu.
// Sayfayı göstermek ve kaydı doğrulamak için aynı veriler gerekir; StudentSelectionController ikisinde de bunu kullanır.
public class SelectionWeekLoader
{
    private readonly AppDbContext _db;

    public SelectionWeekLoader(AppDbContext db)
    {
        _db = db;
    }

    // Yüklenen haftanın verileri
    public class WeekData
    {
        public WorkDayRules Rules { get; set; } = null!;
        public Term Term { get; set; } = null!;
        public DateOnly Monday { get; set; }
        public List<SelectionDay> Days { get; set; } = new();
        public List<WorkDaySelection> OwnSelections { get; set; } = new();
    }

    // Gösterilen hafta: gelecek haftanın Pazartesi–Cuma günleri (bu hafta zaten belli)
    public async Task<WeekData> LoadAsync(Student student)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var term = await _db.Terms.FirstAsync(t => t.IsActive);
        var monday = WorkDayRules.StartOfWeek(DateOnly.FromDateTime(DateTime.Now)).AddDays(7);
        var friday = monday.AddDays(4);

        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.TermId == term.Id).ToListAsync();
        var holidays = await _db.Holidays.Where(h => h.TermId == term.Id).ToListAsync();
        var ownSelections = await _db.WorkDaySelections
            .Where(s => s.StudentId == student.Id && s.WorkDate >= monday && s.WorkDate <= friday)
            .ToListAsync();

        // Aynı birimdeki diğer öğrencilerin bekleyen ve onaylı seçimleri kontenjanı doldurur
        var othersSelections = await _db.WorkDaySelections
            .Where(s => s.UnitId == student.UnitId && s.StudentId != student.Id)
            .Where(s => s.WorkDate >= monday && s.WorkDate <= friday)
            .Where(s => s.Status == ApprovalStatus.Pending || s.Status == ApprovalStatus.Approved)
            .ToListAsync();

        var days = new List<SelectionDay>();
        for (var i = 0; i < 5; i++)
        {
            var date = monday.AddDays(i);
            var own = ownSelections.FirstOrDefault(s => s.WorkDate == date);
            var othersCount = othersSelections.Count(s => s.WorkDate == date);
            var status = rules.GetDayStatus(date, term, lessons, holidays, own, othersCount, student.Unit!.DailyQuota);   // Gün Seçimi birimi olmayan öğrenci için burayı çağırmaz

            days.Add(new SelectionDay
            {
                Date = date,
                Lessons = lessons.Where(l => l.DayOfWeek == date.DayOfWeek).ToList(),
                Status = status,
                IsChecked = status == SelectionDayStatus.Approved ||
                            (status == SelectionDayStatus.Open && own?.Status == ApprovalStatus.Pending),
                HolidayName = WorkDayRules.FindHoliday(date, holidays)?.Name
            });
        }
        return new WeekData { Rules = rules, Term = term, Monday = monday, Days = days, OwnSelections = ownSelections };
    }
}
