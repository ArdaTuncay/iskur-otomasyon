using IskurOtomasyon.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Birim atama (UnitAssigner; tekli form ve toplu atama aynı kuralı kullanır): eski atama bugün kapanır, yenisi bugün açılır,
// her öğrenciye işlem kaydı yazılır; zaten o birimde olan öğrenci atlanır. LocalDB'de geçici veritabanı.
[Trait("Category", "Veritabani")]
public class UnitAssignerTests : IDisposable
{
    private readonly AppDbContext _db = TestDatabase.Create();

    public UnitAssignerTests()
    {
        IConfiguration config = TestDatabase.Config(new() { ["StaffPassword"] = "Deneme12345", ["SamplePassword"] = "Ornek12345" });
        SetupSeeder.Run(_db, config, NullLogger.Instance);
        SampleStudentsSeeder.Run(_db, config, NullLogger.Instance, new DateOnly(2026, 10, 20));
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    [Fact]
    public async Task Assigning_several_students_keeps_history_and_skips_those_already_there()
    {
        var staffId = _db.Users.Single(u => u.LoginNo == "1001").Id;
        var students = await _db.Students.Include(s => s.User).Where(s => s.User.LoginNo == "101" || s.User.LoginNo == "102").ToListAsync();
        var oldUnitIds = students.Select(s => _db.UnitAssignments.Single(a => a.StudentId == s.Id && a.EndDate == null).UnitId).ToList();
        var target = _db.Units.First(u => !oldUnitIds.Contains(u.Id));

        var results = new List<bool>();
        foreach (var student in students) results.Add(await UnitAssigner.AssignAsync(_db, student, target, staffId));
        var again = await UnitAssigner.AssignAsync(_db, students[0], target, staffId);   // ikinci kez aynı birim: atlanır

        var today = DateOnly.FromDateTime(DateTime.Now);
        Assert.Equal(new[] { true, true }, results);
        Assert.False(again);
        foreach (var student in students)
        {
            var assignments = _db.UnitAssignments.Where(a => a.StudentId == student.Id).ToList();
            Assert.Equal(target.Id, assignments.Single(a => a.EndDate == null).UnitId);
            Assert.Equal(today, assignments.Single(a => a.EndDate != null).EndDate);   // eski atama silinmedi, bugün kapandı
        }
        Assert.Equal(2, _db.AuditLogs.Count(l => l.Action == "Birim atandı"));
    }
}
