using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Aylık planlar listesi (PlanListLoader): örnek veride (kurulum günü Salı 20 Ekim 2026) Elif'in Ekim planı onaylı, 4 tam gün
// (16, 19, 20, 21 Ekim); Mert'in Kasım planı bekliyor, 6,5 gün (Salı tam, Perşembe öğleden sonra, ilk Pazartesi sabahı dersli);
// Zeynep'in planı yok. Planı olmayan aktif öğrenci "Plan yok" satırıyla görünür; danışman yalnız kendi öğrencisini görür.
// LocalDB'de geçici veritabanı.
[Trait("Category", "Veritabani")]
public class PlanListLoaderTests : IDisposable
{
    private readonly AppDbContext _db = TestDatabase.Create();

    public PlanListLoaderTests()
    {
        IConfiguration config = TestDatabase.Config(new() { ["StaffPassword"] = "Deneme12345", ["SamplePassword"] = "Ornek12345" });
        SetupSeeder.Run(_db, config, NullLogger.Instance);
        SampleStudentsSeeder.Run(_db, config, NullLogger.Instance, new DateOnly(2026, 10, 20));
        SampleStaffSeeder.Run(_db, config, NullLogger.Instance);   // danışman 2002, Elif'e atanır
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    private Task<StaffPlansViewModel> LoadAsync(int month, string? status = null, IQueryable<Student>? visible = null)
    {
        var model = new StaffPlansViewModel { Year = 2026, Month = month, Status = status };
        return new PlanListLoader(_db).LoadAsync(visible ?? _db.Students, model);
    }

    [Fact]
    public async Task Month_lists_plans_and_active_students_without_plan()
    {
        var model = await LoadAsync(10);
        var elif = model.Rows.Single(r => r.StudentNo == "101");

        Assert.Equal("3 öğrenci · 1 onaylı · 2 plan yok", model.Summary);
        Assert.Equal((ApprovalStatus.Approved, 4m, 28m), (elif.Status!.Value, elif.DayCount, elif.Hours));
        Assert.Equal(new[] { "16", "19", "20", "21" }, elif.Days.Select(d => d.Text.Split(' ')[0]));
        Assert.All(model.Rows.Where(r => r.StudentNo != "101"), r => Assert.Equal("Plan yok", r.StatusText));
    }

    [Fact]
    public async Task Status_filter_narrows_rows_but_not_the_month_summary()
    {
        var model = await LoadAsync(11, status: "pending");
        var mert = model.Rows.Single();

        Assert.Equal("3 öğrenci · 1 bekliyor · 2 plan yok", model.Summary);
        Assert.Equal(("102", 6.5m, 45.5m), (mert.StudentNo, mert.DayCount, mert.Hours));
        Assert.True(mert.Days[0].HasLesson);                       // 2 Kasım Pazartesi sabahı dersli: sarı çip
        Assert.EndsWith("· öö · dersli", mert.Days[0].Text);
        Assert.EndsWith("· ös", mert.Days[2].Text);                // 5 Kasım Perşembe öğleden sonra
    }

    [Fact]
    public async Task Advisor_sees_only_own_students()
    {
        var advisor = _db.Users.Single(u => u.Role == UserRole.Advisor);
        var model = await LoadAsync(10, visible: StudentScope.Visible(_db, advisor));

        Assert.Equal("101", model.Rows.Single().StudentNo);
        Assert.Equal("1 öğrenci · 1 onaylı", model.Summary);
    }
}
