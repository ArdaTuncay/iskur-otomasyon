using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Obis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// OBİS'li modda giriş (24 Kasım): şifreyi sahte OBİS doğrular, kişi bizde kayıtlı olmalı, ad/e-posta/bölüm tazelenir,
// OBİS'e ulaşılamazsa anlaşılır mesaj.
[Trait("Category", "Veritabani")]
public class ObisLoginTests : IDisposable
{
    private readonly AppDbContext _db = TestDatabase.Create();
    private readonly IConfiguration _config = TestDatabase.Config(new()
    {
        ["StaffPassword"] = "Deneme12345",
        ["SamplePassword"] = "Ornek12345",
        ["StaffLoginNo"] = "1001",
        ["StaffName"] = "Demo Personel"
    });
    private readonly FakeObisClient _obis;

    public ObisLoginTests()
    {
        SetupSeeder.Run(_db, _config, NullLogger.Instance);
        SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, new DateOnly(2026, 10, 20));
        SampleStaffSeeder.Run(_db, _config, NullLogger.Instance);
        _obis = new FakeObisClient(_config);   // OBİS şifresi = örnek şifre
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    [Fact]
    public async Task Obis_password_signs_in_registered_people()
    {
        var student = await ObisLogin.CheckAsync(_db, _obis, UserRole.Student, "101", "Ornek12345");
        Assert.Equal("101", student.User?.LoginNo);
        var staff = await ObisLogin.CheckAsync(_db, _obis, UserRole.Staff, "1001", "Ornek12345");
        Assert.Equal(UserRole.Staff, staff.User?.Role);

        // Yerel şifre (personel şifresi) OBİS'li modda geçmez
        var local = await ObisLogin.CheckAsync(_db, _obis, UserRole.Staff, "1001", "Deneme12345");
        Assert.Null(local.User);
        Assert.Equal("Numara veya OBİS şifresi hatalı", local.Error);
    }

    [Fact]
    public async Task Person_in_obis_but_not_in_system_cannot_sign_in()
    {
        var result = await ObisLogin.CheckAsync(_db, _obis, UserRole.Student, "121", "Ornek12345");
        Assert.Null(result.User);
        Assert.Contains("kaydınız yok", result.Error);
    }

    [Fact]
    public async Task Sign_in_refreshes_name_email_and_department_from_obis()
    {
        var elif = _db.Students.Single(s => s.User.LoginNo == "101");
        elif.User.FullName = "Eski Ad";
        elif.User.Email = "eski@example.com";
        elif.Department = _db.Departments.Single(d => d.Name == "Makine Mühendisliği");
        _db.SaveChanges();

        await ObisLogin.CheckAsync(_db, _obis, UserRole.Student, "101", "Ornek12345");

        _db.ChangeTracker.Clear();
        var fresh = _db.Students.Where(s => s.User.LoginNo == "101").Select(s => new { s.User.FullName, s.User.Email, Department = s.Department.Name }).Single();
        Assert.Equal(("Elif Kaya", "ogrenci101@example.com", "Bilgisayar Mühendisliği"), (fresh.FullName, fresh.Email, fresh.Department));
        Assert.True(_db.AuditLogs.Any(a => a.Action == "Bölüm OBİS'ten güncellendi"));
    }

    [Fact]
    public async Task Obis_department_name_matches_ignoring_case_and_spaces()
    {
        Assert.Equal("Bilgisayar Mühendisliği", (await ObisDepartments.MatchAsync(_db, "  BİLGİSAYAR MÜHENDİSLİĞİ "))?.Name);
        Assert.Null(await ObisDepartments.MatchAsync(_db, "Tıp Fakültesi"));
        Assert.Null(await ObisDepartments.MatchAsync(_db, null));
    }

    [Fact]
    public async Task Unreachable_obis_gives_a_clear_message()
    {
        var result = await ObisLogin.CheckAsync(_db, new DownObis(), UserRole.Student, "101", "Ornek12345");
        Assert.Null(result.User);
        Assert.Contains("ulaşılamıyor", result.Error);
    }

    private class DownObis : IObisClient
    {
        public Task<bool> CheckPasswordAsync(string loginNo, string password) => throw new ObisUnavailableException("kapalı");
        public Task<ObisPerson?> FindAsync(string loginNo) => throw new ObisUnavailableException("kapalı");
    }
}
