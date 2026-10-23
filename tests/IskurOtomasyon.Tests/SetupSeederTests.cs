using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// SetupSeeder'ın veriyi çiftlemediğini gerçek şemayla dener (LocalDB'de geçici veritabanı, bkz. TestDatabase).
// LocalDB gerektirdiği için "Veritabani" kategorisindedir; LocalDB olmayan makinede: dotnet test --filter "Category!=Veritabani"
[Trait("Category", "Veritabani")]
public class SetupSeederTests : IDisposable
{
    private readonly AppDbContext _db = TestDatabase.Create();

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    [Fact]
    public void Running_twice_does_not_duplicate_data()
    {
        var config = Config("Deneme12345");
        SetupSeeder.Run(_db, config, NullLogger.Instance);
        var first = Counts();
        SetupSeeder.Run(_db, config, NullLogger.Instance);

        Assert.Equal((17, 5, 22, 1, 1), first);   // ayar, bölüm, birim, dönem, personel
        Assert.Equal(first, Counts());
        // 2026–2027 Güz dönemine düşen sabit resmî tatiller bir kez eklenir
        Assert.Equal(new[] { "Cumhuriyet Bayramı", "Yılbaşı" }, _db.Holidays.OrderBy(h => h.StartDate).Select(h => h.Name).ToArray());
    }

    [Fact]
    public void Default_qr_refresh_is_30_seconds_and_rules_can_read_all_settings()
    {
        SetupSeeder.Run(_db, Config("Deneme12345"), NullLogger.Instance);

        var rules = new IskurOtomasyon.Rules.WorkDayRules(_db.Settings.ToList());   // eksik ayar olsaydı hata verirdi
        Assert.Equal(30, rules.QrRefreshSeconds);   // gereksinim dokümanı §6
        Assert.Equal(new TimeOnly(12, 30), rules.HalfDaySplit);
        Assert.Equal(15, rules.PlanOpenDay);
        Assert.Equal(100, rules.HourlyWage);   // temsili saatlik ücret (ödeme listesi)
    }

    [Fact]
    public void Staff_is_added_later_when_password_appears_without_duplicating_basics()
    {
        SetupSeeder.Run(_db, Config(null), NullLogger.Instance);       // şifre yok
        SetupSeeder.Run(_db, Config("abc"), NullLogger.Instance);      // 4 karakterden kısa
        Assert.Equal((17, 5, 22, 1, 0), Counts());

        SetupSeeder.Run(_db, Config("Deneme12345"), NullLogger.Instance);
        Assert.Equal((17, 5, 22, 1, 1), Counts());
    }

    private static IConfiguration Config(string? staffPassword)
    {
        return TestDatabase.Config(new() { ["StaffPassword"] = staffPassword });
    }

    private (int Settings, int Departments, int Units, int Terms, int Staff) Counts()
    {
        return (_db.Settings.Count(), _db.Departments.Count(), _db.Units.Count(), _db.Terms.Count(),
            _db.Users.Count(u => u.Role == UserRole.Staff));
    }
}
