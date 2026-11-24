using IskurOtomasyon.Data;
using IskurOtomasyon.Models;

namespace IskurOtomasyon.Obis;

// Sahte OBİS'teki kişiler (hepsi uydurma). Kurulumdaki kişilerle aynıdır: ilk personel (Setup:StaffLoginNo), örnek birim
// yetkilileri ve sorumlu personel (2001–2010) ve örnek öğrenciler (101–120; T.C. ve telefon SampleRoster'daki gibi).
// Ayrıca "OBİS'ten getir" ile ekleme denensin diye sistemde olmayan 5 öğrenci (121–125) ve 2 personel (3001–3002) vardır.
public static class FakeObisPeople
{
    private static readonly (string No, string Name, string Department, EducationType Education)[] ExtraStudents =
    {
        ("121", "Deniz Acar", "Bilgisayar Mühendisliği", EducationType.First),
        ("122", "Kübra Yalçın", "Mekatronik Mühendisliği", EducationType.Second),
        ("123", "Onur Tan", "Elektrik-Elektronik Mühendisliği", EducationType.First),
        ("124", "Esra Duman", "Makine Mühendisliği", EducationType.First),
        ("125", "Tolga Er", "Metalurji ve Malzeme Mühendisliği", EducationType.Second)
    };

    private static readonly (string No, string Name, string Department)[] ExtraStaff =
    {
        ("3001", "Sevgi Tunç", "Bilgisayar Mühendisliği"),
        ("3002", "Levent Ay", "Makine Mühendisliği")
    };

    public static List<ObisPerson> All(IConfiguration config)
    {
        var people = new List<ObisPerson>
        {
            Staff(config["Setup:StaffLoginNo"] ?? "1001", config["Setup:StaffName"] ?? "Personel", null)
        };
        foreach (var entry in SampleStaffSeeder.Departments)
        {
            people.Add(Staff(entry.HeadNo, entry.HeadName, entry.Department));
            people.Add(Staff(entry.AdvisorNo, entry.AdvisorName, entry.Department));
        }
        foreach (var entry in ExtraStaff)
        {
            people.Add(Staff(entry.No, entry.Name, entry.Department));
        }
        foreach (var entry in SampleRoster.Students)
        {
            people.Add(Student(entry.No, entry.Name, entry.Department, entry.Education));
        }
        foreach (var entry in ExtraStudents)
        {
            people.Add(Student(entry.No, entry.Name, entry.Department, entry.Education));
        }
        return people;
    }

    private static ObisPerson Staff(string no, string name, string? department)
    {
        return new ObisPerson { LoginNo = no, IsStudent = false, FullName = name, Email = $"personel{no}@example.com", DepartmentName = department };
    }

    // T.C., telefon ve kayıt yılı örnek öğrencilerin kayıt bilgileriyle aynı kuralla üretilir (SampleRoster.Register)
    private static ObisPerson Student(string no, string name, string department, EducationType education)
    {
        var number = int.Parse(no);
        return new ObisPerson
        {
            LoginNo = no, IsStudent = true, FullName = name, Email = $"ogrenci{no}@example.com", DepartmentName = department,
            EducationType = education, Phone = $"0555{number:0000000}", NationalId = SampleRoster.NationalId(number),
            EnrollmentYear = 2022 + number % 4
        };
    }
}
