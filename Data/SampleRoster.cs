using IskurOtomasyon.Models;

namespace IskurOtomasyon.Data;

// Demo için 20 örnek öğrencinin listesi (101–120, uydurma isimler; kullanıcı isteği, 23 Ekim) ve kayıt formu bilgileri.
// T.C. ve IBAN uydurmadır ama kontrol hanelerinden geçer (RegistrationRules ile aynı hesap); gerçek kişilere ait değildir.
public static class SampleRoster
{
    public static readonly (string No, string Name, string Department, EducationType Education, string Unit)[] Students =
    {
        ("101", "Elif Kaya", "Bilgisayar Mühendisliği", EducationType.First, "Öğrenci İşleri"),
        ("102", "Mert Yıldız", "Metalurji ve Malzeme Mühendisliği", EducationType.First, "Dekanlık"),
        ("103", "Zeynep Aydın", "Bilgisayar Mühendisliği", EducationType.Second, "Bilgi İşlem"),
        ("104", "Ali Yılmaz", "Bilgisayar Mühendisliği", EducationType.First, "Bilgisayar Müh."),
        ("105", "Gizem Çelik", "Elektrik-Elektronik Mühendisliği", EducationType.First, "Elektrik Elektronik Müh."),
        ("106", "Mehmet Öztürk", "Makine Mühendisliği", EducationType.Second, "Makina Müh."),
        ("107", "Fatma Arslan", "Mekatronik Mühendisliği", EducationType.First, "Mekatronik Müh."),
        ("108", "Emre Doğan", "Bilgisayar Mühendisliği", EducationType.Second, "Dijital Veri Merkezi"),
        ("109", "Büşra Kılıç", "Metalurji ve Malzeme Mühendisliği", EducationType.First, "Malzeme Müh."),
        ("110", "Can Aslan", "Elektrik-Elektronik Mühendisliği", EducationType.Second, "Dekanlık"),
        ("111", "Selin Çetin", "Makine Mühendisliği", EducationType.First, "Öğrenci İşleri"),
        ("112", "Burak Kara", "Mekatronik Mühendisliği", EducationType.Second, "Teknisyen"),
        ("113", "Merve Koç", "Bilgisayar Mühendisliği", EducationType.First, "Bilgisayar Müh."),
        ("114", "Oğuzhan Kurt", "Metalurji ve Malzeme Mühendisliği", EducationType.Second, "Malzeme Müh."),
        ("115", "İrem Özdemir", "Elektrik-Elektronik Mühendisliği", EducationType.First, "Elektrik Elektronik Müh."),
        ("116", "Kerem Polat", "Makine Mühendisliği", EducationType.First, "Makina Müh."),
        ("117", "Ece Şimşek", "Mekatronik Mühendisliği", EducationType.First, "Mekatronik Müh."),
        ("118", "Yusuf Aydemir", "Bilgisayar Mühendisliği", EducationType.Second, "TÜBİTAK"),
        ("119", "Derya Bulut", "Elektrik-Elektronik Mühendisliği", EducationType.First, "Tahakkuk"),
        ("120", "Hakan Güneş", "Makine Mühendisliği", EducationType.Second, "Sosyal Medya ve Siber Güvenlik")
    };

    // Kayıt formu dolu sayılır: T.C., IBAN, telefon ve kayıt yılı numaradan üretilir (her öğrencide farklı)
    public static void Register(Student student, int number)
    {
        student.NationalId = NationalId(number);
        student.Iban = Iban(number);
        student.User.Phone = $"0555{number:0000000}";      // 101 -> 05550000101
        student.EnrollmentYear = 2022 + number % 4;         // 2022–2025
        student.RegisteredAt = DateTime.UtcNow;
    }

    // T.C.: numaranın üç kez yan yana yazılışı (101 -> 101101101) + iki kontrol hanesi.
    // 10. hane = (tek sıradakiler × 7 − çift sıradakiler) mod 10, 11. hane = ilk 10 hanenin toplamı mod 10.
    public static string NationalId(int number)
    {
        var first9 = $"{number}{number}{number}";
        var d = first9.Select(c => c - '0').ToArray();
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        var eleventh = (d.Sum() + tenth) % 10;
        return $"{first9}{tenth}{eleventh}";
    }

    // IBAN: TR + 2 kontrol hanesi + banka kodu 00061 + 0 + 16 haneli hesap no (numara). Kontrol haneleri: hesap kısmının
    // sonuna "TR00"ın sayı karşılığı (2927 00) eklenir, 97'ye bölümünden kalan 98'den çıkarılır.
    public static string Iban(int number)
    {
        var account = $"000610{number:0000000000000000}";
        var remainder = 0;
        foreach (var c in account + "292700")
        {
            remainder = (remainder * 10 + (c - '0')) % 97;
        }
        return $"TR{98 - remainder:00}{account}";
    }
}
