using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Uygulamanın veritabanıyla konuştuğu sınıf. Her DbSet bir tabloya karşılık gelir.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Term> Terms => Set<Term>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Leave> Leaves => Set<Leave>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ProgramPeriod> ProgramPeriods => Set<ProgramPeriod>();
    public DbSet<AdvisorAssignment> AdvisorAssignments => Set<AdvisorAssignment>();
    public DbSet<UnitAssignment> UnitAssignments => Set<UnitAssignment>();
    public DbSet<MonthlyPlan> MonthlyPlans => Set<MonthlyPlan>();
    public DbSet<PlanDay> PlanDays => Set<PlanDay>();
    public DbSet<AttendanceCorrection> AttendanceCorrections => Set<AttendanceCorrection>();
    public DbSet<StudentTask> StudentTasks => Set<StudentTask>();
    public DbSet<TaskUpdate> TaskUpdates => Set<TaskUpdate>();
    public DbSet<StudentNote> StudentNotes => Set<StudentNote>();
    public DbSet<AbsenceReport> AbsenceReports => Set<AbsenceReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Her plan gününe en fazla bir devam kaydı: aynı öğrenci aynı aralıkta (gün ya da yarım gün) ikinci kez giriş
        // yapamaz. İlişki aşağıdaki "zincirleme silme kapalı" döngüsünden önce tanımlanır ki o kural buna da uygulansın.
        modelBuilder.Entity<Attendance>()
            .HasOne(a => a.PlanDay)
            .WithOne(d => d.Attendance)
            .HasForeignKey<Attendance>(a => a.PlanDayId);

        // Modeldeki bütün yabancı anahtarları dolaşıp zincirleme silmeyi kapatır: bir birim ya da öğrenci silinirse
        // geçmiş kayıtları da silinmesin, SQL Server'ın "birden fazla silme yolu" hatası da çıkmasın.
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // Aynı anda tek aktif dönem: filtre ([IsActive] = 1) sadece aktif satırlara bakar, yani pasif dönemler
        // çoğalabilir ama aktif olan en fazla bir tane olur.
        modelBuilder.Entity<Term>()
            .HasIndex(t => t.IsActive)
            .IsUnique()
            .HasFilter("[IsActive] = 1");

        // Giriş numarası: öğrenci numarası öğrenciler arasında (Role 0), sicil numarası personel arasında (Staff,
        // DepartmentHead, Advisor) benzersiz. Giriş ekranındaki "Personel" sekmesi üç rolü kapsadığı için iki ayrı indeks.
        modelBuilder.Entity<User>()
            .HasIndex(u => u.LoginNo, "IX_Users_LoginNo_Student")
            .IsUnique()
            .HasFilter("[Role] = 0");
        modelBuilder.Entity<User>()
            .HasIndex(u => u.LoginNo, "IX_Users_LoginNo_Personnel")
            .IsUnique()
            .HasFilter("[Role] <> 0");

        // Bir bölümün tek başkanı olur (Role 2 = DepartmentHead)
        modelBuilder.Entity<User>()
            .HasIndex(u => u.DepartmentId, "IX_Users_DepartmentHead")
            .IsUnique()
            .HasFilter("[Role] = 2 AND [DepartmentId] IS NOT NULL");

        // Öğrencinin en fazla bir açık katılım dönemi ve bir güncel danışmanı olur (bitişi boş satır)
        modelBuilder.Entity<ProgramPeriod>()
            .HasIndex(p => p.StudentId, "IX_ProgramPeriods_Open")
            .IsUnique()
            .HasFilter("[EndDate] IS NULL");
        modelBuilder.Entity<AdvisorAssignment>()
            .HasIndex(a => a.StudentId, "IX_AdvisorAssignments_Current")
            .IsUnique()
            .HasFilter("[EndDate] IS NULL");
        modelBuilder.Entity<UnitAssignment>()
            .HasIndex(a => a.StudentId, "IX_UnitAssignments_Current")
            .IsUnique()
            .HasFilter("[EndDate] IS NULL");

        // Bir günde en fazla bir geçerli izin (geri alınmamış); geri alınanlar geçmişte çoğalabilir
        modelBuilder.Entity<Leave>()
            .HasIndex(l => new { l.StudentId, l.Date }, "IX_Leaves_Active")
            .IsUnique()
            .HasFilter("[CancelledAt] IS NULL");
    }
}
