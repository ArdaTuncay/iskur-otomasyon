using IskurOtomasyon.Models;

namespace IskurOtomasyon.Data;

// Ayarlar'daki dönem seçici ve arşiv için örnek dönemler (Personel-Ayarlar.dc.html'deki adlar):
// iki geçmiş dönem (arşiv) ve bir sonraki dönem. Arşivde "Kayıtları görüntüle" boş görünmesin diye
// 2025–2026 Bahar'a üç öğrencinin Mart ayındaki Salı ve Perşembe kayıtları eklenir (uydurma veri).
public static class ArchiveSeeder
{
    public static void Add(AppDbContext db, User staff, params Student[] students)
    {
        var fall2025 = NewTerm("2025–2026 Güz", new DateOnly(2025, 9, 22), new DateOnly(2026, 1, 30));
        var spring2026 = NewTerm("2025–2026 Bahar", new DateOnly(2026, 2, 16), new DateOnly(2026, 6, 12));
        var spring2027 = NewTerm("2026–2027 Bahar", new DateOnly(2027, 2, 15), new DateOnly(2027, 6, 11));
        db.AddRange(fall2025, spring2026, spring2027);

        // 2 – 26 Mart 2026: her Salı ve Perşembe onaylı gün + giriş/çıkış
        var lateDay = new DateOnly(2026, 3, 12);     // ikinci öğrenci bu gün geç gelmiş
        var absentDay = new DateOnly(2026, 3, 19);   // üçüncü öğrenci bu gün gelmemiş (devamsızlık)
        for (var date = new DateOnly(2026, 3, 2); date <= new DateOnly(2026, 3, 27); date = date.AddDays(1))
        {
            if (date.DayOfWeek != DayOfWeek.Tuesday && date.DayOfWeek != DayOfWeek.Thursday) continue;

            for (var i = 0; i < students.Length; i++)
            {
                var student = students[i];
                db.Add(new WorkDaySelection
                {
                    Student = student,
                    Term = spring2026,
                    Unit = student.Unit,
                    WorkDate = date,
                    Status = ApprovalStatus.Approved,
                    CreatedAt = ToUtc(date.AddDays(-7), new TimeOnly(10, 0)),
                    DecidedByUser = staff,
                    DecidedAt = ToUtc(date.AddDays(-6), new TimeOnly(11, 0))
                });

                if (i == 2 && date == absentDay) continue;
                var isLate = i == 1 && date == lateDay;
                db.Add(new Attendance
                {
                    Student = student,
                    Unit = student.Unit,
                    WorkDate = date,
                    CheckInAt = ToUtc(date, isLate ? new TimeOnly(9, 25) : new TimeOnly(8, 56)),
                    CheckOutAt = ToUtc(date, new TimeOnly(16, 1)),
                    IsLate = isLate
                });
            }
        }
    }

    private static Term NewTerm(string name, DateOnly start, DateOnly end)
    {
        return new Term { Name = name, StartDate = start, EndDate = end, IsActive = false };
    }

    // Saatler yerel saat olarak düşünülür, veritabanına UTC yazılır
    private static DateTime ToUtc(DateOnly date, TimeOnly time)
    {
        return date.ToDateTime(time, DateTimeKind.Local).ToUniversalTime();
    }
}
