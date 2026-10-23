using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Personelin görebileceği öğrenciler (StudentScope): Fakülte Yönetimi hepsini, bölüm başkanı kendi bölümünü,
// danışman yalnız güncel ataması olan öğrencileri görür; öğrenci hiçbirini görmez. LocalDB'de geçici veritabanı kullanır.
[Trait("Category", "Veritabani")]
public class StudentScopeTests : IDisposable
{
    private readonly AppDbContext _db = TestDatabase.Create();
    private readonly User _staff, _head, _advisor, _otherAdvisor;
    private readonly Student _ali, _ayse, _veli;   // Ali ve Ayşe birinci bölümde, Veli ikinci bölümde

    public StudentScopeTests()
    {
        SetupSeeder.Run(_db, TestDatabase.Config(new() { ["StaffPassword"] = "Deneme12345" }), NullLogger.Instance);
        var departments = _db.Departments.OrderBy(d => d.Id).Take(2).ToList();
        var unit = _db.Units.First();

        _staff = _db.Users.Single(u => u.Role == UserRole.Staff);
        _head = AddUser(UserRole.DepartmentHead, "2001", departments[0]);
        _advisor = AddUser(UserRole.Advisor, "2002", departments[0]);
        _otherAdvisor = AddUser(UserRole.Advisor, "2003", departments[0]);
        _ali = AddStudent("301", departments[0], unit);
        _ayse = AddStudent("302", departments[0], unit);
        _veli = AddStudent("303", departments[1], unit);

        // Danışman Ali'nin güncel danışmanı; Ayşe'nin eski danışmanıydı (bitmiş atama), şimdi diğer danışmanda
        var today = DateOnly.FromDateTime(DateTime.Now);
        _db.AdvisorAssignments.Add(new AdvisorAssignment { Student = _ali, AdvisorUser = _advisor, StartDate = today });
        _db.AdvisorAssignments.Add(new AdvisorAssignment { Student = _ayse, AdvisorUser = _advisor, StartDate = today.AddDays(-30), EndDate = today.AddDays(-1) });
        _db.AdvisorAssignments.Add(new AdvisorAssignment { Student = _ayse, AdvisorUser = _otherAdvisor, StartDate = today });
        _db.SaveChanges();
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    [Fact]
    public void Staff_sees_all_students()
    {
        Assert.Equal(new[] { _ali.Id, _ayse.Id, _veli.Id }, VisibleIds(_staff));
    }

    [Fact]
    public void Department_head_sees_only_own_department()
    {
        Assert.Equal(new[] { _ali.Id, _ayse.Id }, VisibleIds(_head));
    }

    [Fact]
    public void Advisor_sees_only_current_assignments()
    {
        Assert.Equal(new[] { _ali.Id }, VisibleIds(_advisor));          // Ayşe'nin ataması bitti
        Assert.Equal(new[] { _ayse.Id }, VisibleIds(_otherAdvisor));
    }

    [Fact]
    public void Student_and_unknown_user_see_nothing()
    {
        Assert.Empty(VisibleIds(_ali.User));
        Assert.Empty(StudentScope.Visible(_db, null).ToList());
    }

    // Öğrenciler sayfasının danışman filtresi: yalnız güncel ataması olanlar; seçenekler kapsamdaki öğrencilerin danışmanları
    [Fact]
    public async Task Students_page_filters_by_current_advisor()
    {
        var loader = new StudentListLoader(_db);
        var model = await loader.LoadAsync(_db.Students, null, null, null, _advisor.Id, null, null, null);
        var headView = await loader.LoadAsync(StudentScope.Visible(_db, _head), null, null, null, null, null, null, null);

        Assert.Equal(new[] { _ali.Id }, model.Rows.Select(r => r.Id));   // Ayşe'nin bu danışmanla ataması bitti
        Assert.Equal(new[] { _advisor.Id, _otherAdvisor.Id }, headView.Advisors.Select(a => a.Id).OrderBy(id => id));
    }

    private int[] VisibleIds(User user)
    {
        return StudentScope.Visible(_db, user).OrderBy(s => s.Id).Select(s => s.Id).ToArray();
    }

    private User AddUser(UserRole role, string loginNo, Department? department)
    {
        var user = new User { Role = role, LoginNo = loginNo, FullName = "Deneme " + loginNo, PasswordHash = "-", Department = department };
        _db.Users.Add(user);
        return user;
    }

    private Student AddStudent(string loginNo, Department department, Unit unit)
    {
        var student = new Student { User = AddUser(UserRole.Student, loginNo, null), Department = department, EducationType = EducationType.First };
        _db.UnitAssignments.Add(new UnitAssignment { Student = student, Unit = unit, StartDate = new DateOnly(2026, 9, 21) });
        _db.Students.Add(student);
        return student;
    }
}
