using IskurOtomasyon.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace IskurOtomasyon.Tests;

// Seed testleri için LocalDB'de geçici veritabanı: rastgele adla açılır, gerçek migration'larla kurulur,
// test bitince silinir. Uygulamanın kendi veritabanına (IskurOtomasyon) dokunulmaz.
public static class TestDatabase
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer($"Server=(localdb)\\MSSQLLocalDB;Database=IskurTest_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        var db = new AppDbContext(options);
        db.Database.Migrate();
        return db;
    }

    public static void Drop(AppDbContext db)
    {
        db.Database.EnsureDeleted();
        db.Dispose();
    }

    // "Setup" bölümü verilen değerlerle bir yapılandırma (appsettings yerine)
    public static IConfiguration Config(Dictionary<string, string?> setup)
    {
        var values = setup.ToDictionary(pair => "Setup:" + pair.Key, pair => pair.Value);
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
