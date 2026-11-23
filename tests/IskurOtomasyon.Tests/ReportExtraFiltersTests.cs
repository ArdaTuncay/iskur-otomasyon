using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Gereksinim §10 filtreleri (ReportExtraFilters): örnek veride (kurulum günü Salı 20 Ekim 2026) Elif'in Ekim planı 16 (Cuma),
// 19 (Pzt), 20 (Salı), 21 (Çarşamba) Ekim; 116 Kerem son 4 planlı gününe gelmedi.
// Herkesin katılım dönemi 21 Eylül'de başladı. LocalDB'de geçici veritabanı.
[Trait("Category", "Veritabani")]
public class ReportExtraFiltersTests : IDisposable
{
    private readonly AppDbContext _db = TestDatabase.Create();

    public ReportExtraFiltersTests()
    {
        IConfiguration config = TestDatabase.Config(new() { ["StaffPassword"] = "Deneme12345", ["SamplePassword"] = "Ornek12345" });
        SetupSeeder.Run(_db, config, NullLogger.Instance);
        SampleStudentsSeeder.Run(_db, config, NullLogger.Instance, new DateOnly(2026, 10, 20));
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    private Task<ReportData> Load(ReportFilter filter) => ReportData.LoadAsync(_db, _db.Students, filter);

    private static List<string> Numbers(ReportData data) => data.Students.Select(s => s.User.LoginNo).ToList();

    [Fact]
    public async Task Weekday_counts_only_that_day_and_drops_students_without_it()
    {
        var tuesday = await Load(new ReportFilter { Year = 2026, Month = 10, Weekday = 2, Student = "Elif" });
        var thursday = await Load(new ReportFilter { Year = 2026, Month = 10, Weekday = 4, Student = "Elif" });

        Assert.Equal(1m, tuesday.Stats(tuesday.Students.Single().Id).Planned);   // yalnız 20 Ekim Salı
        Assert.Empty(thursday.Students);
    }

    [Fact]
    public async Task Shift_keeps_students_with_that_shift()
    {
        var afternoon = await Load(new ReportFilter { Year = 2026, Month = 10, Shift = WorkShift.Afternoon });
        Assert.NotEmpty(afternoon.Students);
        Assert.All(afternoon.Days, d => Assert.Equal(WorkShift.Afternoon, d.Shift));
    }

    [Fact]
    public async Task Program_start_filter_uses_the_report_range()
    {
        var september = await Load(new ReportFilter { Year = 2026, Month = 9, Status = 3 });
        var october = await Load(new ReportFilter { Year = 2026, Month = 10, Status = 3 });

        Assert.Equal(20, september.Students.Count);
        Assert.Empty(october.Students);
    }
}

// Devam, izin ve uyarı filtreleri: devamsızlık gerçek bugüne göre hesaplandığı için örnek veri bugüne göre kurulur
// (sunum kurulumu gibi). 116 Kerem son 4 planlı gününe gelmedi (uyarı eşiği 4); 104–120'den birinin bu ay bir izinli günü var.
[Trait("Category", "Veritabani")]
public class ReportStatusFiltersTests : IDisposable
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);
    private readonly AppDbContext _db = TestDatabase.Create();

    public ReportStatusFiltersTests()
    {
        IConfiguration config = TestDatabase.Config(new() { ["StaffPassword"] = "Deneme12345", ["SamplePassword"] = "Ornek12345" });
        SetupSeeder.Run(_db, config, NullLogger.Instance);
        SampleStudentsSeeder.Run(_db, config, NullLogger.Instance, Today);
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    private async Task<List<string>> Numbers(ReportFilter filter)
    {
        var data = await ReportData.LoadAsync(_db, _db.Students, filter);
        return data.Students.Select(s => s.User.LoginNo).ToList();
    }

    [Fact]
    public async Task Attendance_and_warning_filters_find_the_absent_student()
    {
        Assert.Contains("116", await Numbers(new ReportFilter { Year = Today.Year, Attendance = 1 }));
        Assert.DoesNotContain("116", await Numbers(new ReportFilter { Year = Today.Year, Attendance = 2 }));
        Assert.Equal(new[] { "116" }, await Numbers(new ReportFilter { Year = Today.Year, Warning = 2 }));
    }

    [Fact]
    public async Task Leave_filter_finds_the_student_with_a_leave_day_in_its_month()
    {
        // Ayın son günlerinde kurulursa ayda iki gelecek günü olan öğrenci kalmayabilir; o zaman örnek izin yoktur
        var leave = _db.Leaves.Include(l => l.Student.User).SingleOrDefault();
        if (leave == null) return;
        var number = leave.Student.User.LoginNo;
        var month = leave.Date;
        var before = leave.Date.AddMonths(-1);
        Assert.Equal(new[] { number }, await Numbers(new ReportFilter { Year = month.Year, Month = month.Month, Leave = 1 }));
        Assert.DoesNotContain(number, await Numbers(new ReportFilter { Year = month.Year, Month = month.Month, Leave = 2 }));
        Assert.Empty(await Numbers(new ReportFilter { Year = before.Year, Month = before.Month, Leave = 1 }));   // önceki ayda izin yok
    }
}
