using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Aylık planlar listesi (PlanListLoader): örnek veride (kurulum günü Salı 20 Ekim 2026; 20 öğrenci) Elif'in Ekim planı onaylı,
// 4 tam gün (16, 19, 20, 21 Ekim); Mert'in Kasım planı bekliyor, 9 gün (her Salı ve Perşembe, ilk Pazartesi
// dersli); Zeynep, 107 ve 114'ün Ekim planı yok. Planı olmayan aktif öğrenci "Plan yok" satırıyla görünür; danışman yalnız kendi
// öğrencilerini görür. LocalDB'de geçici veritabanı.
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

        Assert.Equal("20 öğrenci · 16 onaylı · 4 plan yok", model.Summary);
        Assert.Equal((ApprovalStatus.Approved, 4, 28m), (elif.Status!.Value, elif.DayCount, elif.Hours));
        var noPlan = model.Rows.Where(r => r.Status == null).Select(r => r.StudentNo).OrderBy(n => n);
        Assert.Equal(new[] { "102", "103", "107", "114" }, noPlan);
        Assert.All(model.Rows.Where(r => r.Status == null), r => Assert.Equal("Plan yok", r.StatusText));
    }

    [Fact]
    public async Task Status_filter_narrows_rows_but_not_the_month_summary()
    {
        var model = await LoadAsync(11, status: "pending");
        var mert = model.Rows.Single(r => r.StudentNo == "102");

        Assert.Equal("20 öğrenci · 5 bekliyor · 1 reddedildi · 14 plan yok", model.Summary);
        Assert.Equal(new[] { "102", "104", "109", "112", "117" }, model.Rows.Select(r => r.StudentNo).OrderBy(n => n));
        Assert.Equal(("102", 9, 63m), (mert.StudentNo, mert.DayCount, mert.Hours));   // her Salı ve Perşembe + ilk Pazartesi, 9 × 7 saat
    }

    // Birim filtresi tablodaki birime göre süzer; CSV'de her öğrenci tek satır, ayın her iş günü bir sütun (Ekim 2026: 22 iş günü)
    [Fact]
    public async Task Unit_filter_and_csv_with_one_row_per_student()
    {
        var unit = _db.Units.Single(u => u.Name == "Öğrenci İşleri");
        var model = new StaffPlansViewModel { Year = 2026, Month = 10, UnitId = unit.Id };
        model = await new PlanListLoader(_db).LoadAsync(_db.Students, model);
        var (columns, rows) = PlanExport.Build(model);
        var elif = rows.Single(r => r[0] == "101");

        Assert.All(model.Rows, r => Assert.Equal("Öğrenci İşleri", r.Unit));
        Assert.Equal(model.Rows.Count, rows.Count);
        Assert.Equal(7 + 22, columns.Length);
        Assert.Equal(columns.Length, elif.Length);
        Assert.Equal(4, elif.Skip(7).Count(c => c == "Çalışma"));
        Assert.Equal("Çalışma", elif[7 + 11]);   // 16 Ekim, ayın 12. iş günü
    }

    [Fact]
    public async Task Advisor_sees_only_own_students()
    {
        var advisor = _db.Users.Single(u => u.LoginNo == "2002");   // Ayşe Şahin
        var model = await LoadAsync(10, visible: StudentScope.Visible(_db, advisor));

        Assert.Equal(new[] { "101", "103", "104", "108" }, model.Rows.Select(r => r.StudentNo).OrderBy(n => n));
        Assert.Equal("4 öğrenci · 3 onaylı · 1 plan yok", model.Summary);
    }
}
