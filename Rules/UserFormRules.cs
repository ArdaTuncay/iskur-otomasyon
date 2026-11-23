using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Fakülte Yönetimi'nin personel hesabı ekleme / düzenleme formunun kuralları ve rol adları. Hata varsa mesajı, yoksa null verir.
// Sicil numarasının tekliği ve bölümün tek başkanı veritabanına bakmayı gerektirdiği için controller'da kontrol edilir.
public static class UserFormRules
{
    // Formda seçilebilen roller; öğrenci hesabı Öğrenciler sayfasından açılır
    public static readonly UserRole[] PersonnelRoles = { UserRole.Staff, UserRole.DepartmentHead, UserRole.Advisor };

    public static string? Validate(string? fullName, string? loginNo, string? email, UserRole role, int departmentId)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "Ad soyad zorunludur.";
        if (fullName.Trim().Length > StudentFormRules.MaxNameLength) return $"Ad soyad en fazla {StudentFormRules.MaxNameLength} karakter olabilir.";

        if (string.IsNullOrWhiteSpace(loginNo)) return "Sicil numarası zorunludur.";
        var number = loginNo.Trim();
        if (number.Length > StudentFormRules.MaxLoginNoLength || !number.All(char.IsAsciiDigit))
        {
            return $"Sicil numarası sadece rakamlardan oluşmalı (en fazla {StudentFormRules.MaxLoginNoLength}).";
        }

        // E-posta isteğe bağlı; yazıldıysa geçerli olmalı (şifre yenileme bağlantısı buraya gider)
        if (!string.IsNullOrWhiteSpace(email) && !EmailRules.IsValid(email.Trim())) return "E-posta adresi geçersiz.";

        if (!PersonnelRoles.Contains(role)) return "Rolü seçin.";
        if (role != UserRole.Staff && departmentId <= 0) return "Birim yetkilisi ve sorumlu personel için bölümü seçin.";
        return null;
    }

    // Ekranda gösterilen rol adı (yan menü, Kullanıcılar listesi ve formu)
    public static string RoleName(UserRole role)
    {
        if (role == UserRole.Staff) return "Fakülte Yönetimi";
        if (role == UserRole.DepartmentHead) return "Birim Yetkilisi";
        if (role == UserRole.Advisor) return "Sorumlu Personel";
        return "Öğrenci";
    }
}
