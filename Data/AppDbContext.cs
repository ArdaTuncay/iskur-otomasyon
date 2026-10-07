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
    public DbSet<WorkDaySelection> WorkDaySelections => Set<WorkDaySelection>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<AbsenceRequest> AbsenceRequests => Set<AbsenceRequest>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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
    }
}
