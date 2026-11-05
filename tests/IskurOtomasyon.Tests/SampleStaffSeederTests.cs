using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Örnek bölüm başkanları ve danışmanların (her bölüme bir tane) bir kez eklenmesi, öğrencilere danışman atanması ve
// danışman atama kuralı (AdvisorRules).
// Veritabanı testleri LocalDB'de geçici veritabanı kullanır (bkz. TestDatabase).
[Trait("Category", "Veritabani")]
public class SampleStaffSeederTests : IDisposable
{
    private readonly AppDbContext _db = TestDatabase.Create();
    private readonly IConfiguration _config = TestDatabase.Config(new()
    {
        ["StaffPassword"] = "Deneme12345",
        ["SamplePassword"] = "Ornek12345"
    });

    public SampleStaffSeederTests()
    {
        SetupSeeder.Run(_db, _config, NullLogger.Instance);
        SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, new DateOnly(2026, 10, 20));
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    [Fact]
    public void Adds_heads_and_advisors_once_and_assigns_students()
    {
        SampleStaffSeeder.Run(_db, _config, NullLogger.Instance);
        SampleStaffSeeder.Run(_db, _config, NullLogger.Instance);   // ikinci kez: değişiklik yok

        // Her bölümde bir başkan ve bir danışman: başkanlar tek, danışmanlar çift numaralı
        var heads = _db.Users.Where(u => u.Role == UserRole.DepartmentHead).Select(u => u.LoginNo).OrderBy(n => n);
        var advisors = _db.Users.Where(u => u.Role == UserRole.Advisor).Select(u => u.LoginNo).OrderBy(n => n);
        Assert.Equal(new[] { "2001", "2003", "2005", "2007", "2009" }, heads);
        Assert.Equal(new[] { "2002", "2004", "2006", "2008", "2010" }, advisors);
        Assert.Equal(5, _db.Users.Where(u => u.Role == UserRole.Advisor).Select(u => u.DepartmentId).Distinct().Count());

        var advisor = _db.Users.Single(u => u.LoginNo == "2002");
        var makine = _db.Users.Single(u => u.LoginNo == "2008");
        var makineStudents = StudentScope.Visible(_db, makine).Select(s => s.User.LoginNo).OrderBy(n => n).ToList();
        Assert.Equal(new[] { "106", "111", "116", "120" }, makineStudents);

        // Danışman yalnız güncel olarak kendisine atanan dört öğrenciyi görür; 113'ün danışmanı bölüm başkanı, 118 danışmansız
        var visible = StudentScope.Visible(_db, advisor).Select(s => s.User.LoginNo).OrderBy(n => n).ToList();
        Assert.Equal(new[] { "101", "103", "104", "108" }, visible);
        Assert.Equal("2001", _db.AdvisorAssignments.Single(a => a.Student.User.LoginNo == "113").AdvisorUser.LoginNo);
        Assert.False(_db.AdvisorAssignments.Any(a => a.Student.User.LoginNo == "118"));
    }

    [Fact]
    public void Advisor_must_be_from_students_department()
    {
        var advisor = new User { Role = UserRole.Advisor, DepartmentId = 1 };
        Assert.True(AdvisorRules.CanAdvise(advisor, 1));
        Assert.False(AdvisorRules.CanAdvise(advisor, 2));
        Assert.True(AdvisorRules.CanAdvise(new User { Role = UserRole.DepartmentHead, DepartmentId = 1 }, 1));
        Assert.False(AdvisorRules.CanAdvise(new User { Role = UserRole.Staff, DepartmentId = 1 }, 1));
    }
}
