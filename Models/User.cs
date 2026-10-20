using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Sisteme giriş yapan kişi (öğrenci, Fakülte Yönetimi, bölüm başkanı ya da danışman): numara, hash'li şifre ve ad bilgisi.
// Numaranın benzersizlik kuralları AppDbContext'te (öğrenci ve personel numaraları ayrı ayrı benzersiz).
public class User
{
    public int Id { get; set; }
    public UserRole Role { get; set; }

    // Öğrenci numarası veya sicil numarası (giriş ekranındaki numara)
    [MaxLength(20)]
    public string LoginNo { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    // Bölüm başkanının ve danışmanın bölümü. Öğrencinin bölümü Students'tadır; Fakülte Yönetimi'nde boştur.
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // Ekranda kullanılan ad parçaları (veritabanına yazılmaz, FullName'den hesaplanır)
    public string FirstName => FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];

    // "Elif Kaya" -> "EK" (ilk adın ve soyadın baş harfi)
    public string Initials
    {
        get
        {
            var names = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var initials = names[0].Substring(0, 1);
            if (names.Length > 1)
            {
                initials += names[names.Length - 1].Substring(0, 1);
            }
            return initials.ToUpper();
        }
    }
}
