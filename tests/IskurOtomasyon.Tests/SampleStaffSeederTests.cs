using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Örnek bölüm başkanı ve danışmanın bir kez eklenmesi, Elif'e danışman atanması ve danışman atama kuralı (AdvisorRules).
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
    public void Adds_head_and_advisor_once_and_assigns_elif()
    {
        SampleStaffSeeder.Run(_db, _config, NullLogger.Instance);
        SampleStaffSeeder.Run(_db, _config, NullLogger.Instance);   // ikinci kez: değişiklik yok

        Assert.Equal("2001", _db.Users.Single(u => u.Role == UserRole.DepartmentHead).LoginNo);
        var advisor = _db.Users.Single(u => u.Role == UserRole.Advisor);
        Assert.Equal("2002", advisor.LoginNo);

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
