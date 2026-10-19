using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// SetupSeeder'ın veriyi çiftlemediğini gerçek şemayla dener: LocalDB'de geçici bir veritabanı migration'larla kurulur,
// seeder birkaç kez çalıştırılır, test bitince veritabanı silinir. LocalDB gerektirdiği için "Veritabani"
// kategorisindedir; LocalDB olmayan bir makinede: dotnet test --filter "Category!=Veritabani"
[Trait("Category", "Veritabani")]
public class SetupSeederTests : IDisposable
{
    private readonly AppDbContext _db;

    public SetupSeederTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer($"Server=(localdb)\\MSSQLLocalDB;Database=IskurTest_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        _db = new AppDbContext(options);
        _db.Database.Migrate();
    }

    public void Dispose()
    {
        _db.Database.EnsureDeleted();
        _db.Dispose();
    }

    [Fact]
    public void Running_twice_does_not_duplicate_data()
    {
        var config = Config("Deneme12345");
        SetupSeeder.Run(_db, config, NullLogger.Instance);
        var first = Counts();
        SetupSeeder.Run(_db, config, NullLogger.Instance);

        Assert.Equal((9, 5, 22, 1, 1), first);   // ayar, bölüm, birim, dönem, personel
        Assert.Equal(first, Counts());
    }

    [Fact]
    public void Staff_is_added_later_when_password_appears_without_duplicating_basics()
    {
        SetupSeeder.Run(_db, Config(null), NullLogger.Instance);       // şifre yok
        SetupSeeder.Run(_db, Config("kisa"), NullLogger.Instance);     // 8 karakterden kısa
        Assert.Equal((9, 5, 22, 1, 0), Counts());

        SetupSeeder.Run(_db, Config("Deneme12345"), NullLogger.Instance);
        Assert.Equal((9, 5, 22, 1, 1), Counts());
    }

    private static IConfiguration Config(string? staffPassword)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Setup:StaffPassword"] = staffPassword })
            .Build();
    }

    private (int Settings, int Departments, int Units, int Terms, int Staff) Counts()
    {
        return (_db.Settings.Count(), _db.Departments.Count(), _db.Units.Count(), _db.Terms.Count(),
            _db.Users.Count(u => u.Role == UserRole.Staff));
    }
}
