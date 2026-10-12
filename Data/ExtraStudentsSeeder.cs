using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Data;

// Öğrenciler sayfası dolu görünsün diye 6 örnek öğrenci daha ekler (Personel-Ogrenciler.dc.html'deki uydurma veriler).
// Her birinin dersi "yoğun" günündedir (çalışma saatiyle çakışır), bu hafta onaylı bir iki günü
// ve gelecek haftanın aynı günlerinde onay bekleyen seçimleri vardır.
public static class ExtraStudentsSeeder
{
    public static void Add(AppDbContext db, IConfiguration config, Term term, User staff,
        List<Department> departments, List<Unit> units)
    {
        var monday = WorkDayRules.StartOfWeek(DateOnly.FromDateTime(DateTime.Now));
        var students = new (string No, string Name, string Department, EducationType Type, string Unit, DayOfWeek[] BusyDays, DayOfWeek[] WorkDays)[]
        {
            ("104", "Burak Çelik", "Elektrik-Elektronik Mühendisliği", EducationType.First, "TÜBİTAK",
                new[] { DayOfWeek.Wednesday }, new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }),
            ("105", "Ece Doğan", "Makine Mühendisliği", EducationType.First, "Tahakkuk",
                new[] { DayOfWeek.Monday }, new[] { DayOfWeek.Tuesday }),
            ("106", "Selin Arslan", "Mekatronik Mühendisliği", EducationType.First, "Mekatronik Müh.",
                new[] { DayOfWeek.Wednesday }, new[] { DayOfWeek.Tuesday, DayOfWeek.Friday }),
            ("107", "Can Öztürk", "Elektrik-Elektronik Mühendisliği", EducationType.Second, "İŞKUR",
                new[] { DayOfWeek.Monday, DayOfWeek.Tuesday }, new[] { DayOfWeek.Thursday }),
            ("108", "Ahmet Şahin", "Makine Mühendisliği", EducationType.First, "Dijital Veri Merkezi",
                new[] { DayOfWeek.Thursday }, new[] { DayOfWeek.Monday, DayOfWeek.Wednesday }),
            ("109", "Hatice Polat", "Bilgisayar Mühendisliği", EducationType.First, "Sosyal Medya ve Siber Güvenlik",
                new[] { DayOfWeek.Tuesday }, new[] { DayOfWeek.Wednesday, DayOfWeek.Friday })
        };

        foreach (var s in students)
        {
            var student = new Student
            {
                User = DbSeeder.NewUser(config, UserRole.Student, s.No, s.Name, "DemoPasswords:Student"),
                Department = departments.Single(d => d.Name == s.Department),
                EducationType = s.Type,
                Unit = units.Single(u => u.Name == s.Unit)
            };
            db.Add(student);

            // Yoğun günlerinde 10:00–13:00 arası bir ders
            foreach (var day in s.BusyDays)
            {
                db.Add(new Lesson
                {
                    Student = student,
                    Term = term,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(13, 0),
                    Title = "Bölüm dersi"
                });
            }

            // Bu haftanın onaylı günleri (Pazartesi = 0. gün)
            foreach (var day in s.WorkDays)
            {
                var date = monday.AddDays(((int)day + 6) % 7);
                ActivitySeeder.AddThisWeekDay(db, term, student, staff, date);

                // Gelecek haftanın aynı günü bekleyen seçim olarak eklenir (Onaylar sayfasında karar bekler)
                db.Add(new WorkDaySelection
                {
                    Student = student,
                    Term = term,
                    Unit = student.Unit,
                    WorkDate = date.AddDays(7)
                });
            }
        }
    }
}
