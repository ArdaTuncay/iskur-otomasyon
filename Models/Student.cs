using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencinin profili: bölümü, öğretim türü ve ilk girişteki kayıt formunun bilgileri. Birimi UnitAssignments'ta
// (güncel birim: bitişi boş satır; atanana kadar yoktur ve öğrenci plan gönderemez).
// Giriş bilgileri bağlı olduğu User'dadır; öğrenci numarası ayrıca tutulmaz (User.LoginNo aynı bilgi).
// T.C. kimlik no benzersizdir; boş olan satırlar bu kurala girmez (EF boş olabilen sütunun indeksine IS NOT NULL ekler).
[Index(nameof(UserId), IsUnique = true)]
[Index(nameof(NationalId), IsUnique = true)]
public class Student
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public EducationType EducationType { get; set; }

    // İlk girişteki kayıt formunda öğrenci doldurur; form tamamlanana kadar boştur
    [MaxLength(11)]
    public string? NationalId { get; set; }        // T.C. kimlik no

    [MaxLength(26)]
    public string? Iban { get; set; }              // boşluksuz "TR" + 24 hane

    public int? EnrollmentYear { get; set; }       // kayıt yılı

    public DateTime? RegisteredAt { get; set; }    // kayıt formunun tamamlandığı an; boşsa girişte önce form açılır

    // Profil > Bildirimler: öğrencinin kendi e-posta tercihleri (Ayarlar'daki genel anahtarlar da açık olmalı)
    public bool NotifyReminder { get; set; } = true;   // çalışma günü hatırlatması (bir gün önce)
    public bool NotifyDecision { get; set; } = true;   // onay sonucu bildirimi

    // Birim geçmişi (güncel birim: bitişi boş satır)
    public List<UnitAssignment> UnitAssignments { get; set; } = new();
}
