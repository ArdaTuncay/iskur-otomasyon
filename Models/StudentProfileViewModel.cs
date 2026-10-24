namespace IskurOtomasyon.Models;

// Öğrenci Profil sayfasının göstereceği bilgiler: controller doldurur, view sadece gösterir. Tablo değildir.
public class StudentProfileViewModel
{
    public string Initials { get; set; } = "";
    public string FullName { get; set; } = "";
    public string StudentNo { get; set; } = "";
    public string Department { get; set; } = "";
    public string Unit { get; set; } = "";
    public string Advisor { get; set; } = "";         // güncel danışman ya da "Atanmadı"
    public string EducationType { get; set; } = "";   // "1. Öğretim" ya da "2. Öğretim"
    public string TermName { get; set; } = "";
    public string WorkHours { get; set; } = "";       // "09:00–16:00"
    public string SelectedDays { get; set; } = "";    // "Salı · Perşembe" ya da "Henüz seçili gün yok"

    // Kayıt formundaki bilgiler: öğrenci kendisininkinin tam hâlini görür (ekranda okunur biçimde)
    public string NationalId { get; set; } = "";
    public string Iban { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string EnrollmentYear { get; set; } = "";

    // Bildirimler kartı: öğrencinin kendi e-posta tercihleri
    public bool NotifyReminder { get; set; }
    public bool NotifyDecision { get; set; }
}
