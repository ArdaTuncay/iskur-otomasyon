namespace IskurOtomasyon.Models;

// Öğrencinin ilk girişteki kayıt formu: Fakülte Yönetimi'nin girdiği bilgiler (salt okunur) ve öğrencinin doldurdukları.
// Profil > Bilgilerimi düzenle de aynı modeli kullanır (orada yalnız IBAN, telefon, e-posta değişir). Tablo değildir.
public class RegistrationViewModel
{
    // Salt okunur: Fakülte Yönetimi girdi
    public string FullName { get; set; } = "";
    public string StudentNo { get; set; } = "";
    public string Department { get; set; } = "";

    // Öğrencinin doldurdukları
    public string? NationalId { get; set; }
    public string? Iban { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public int? EnrollmentYear { get; set; }

    // OBİS'li mod (24 Kasım): yalnız IBAN sorulur; telefon ve e-posta yalnız OBİS'ten gelmediyse sorulur
    public bool AskPhone { get; set; } = true;
    public bool AskEmail { get; set; } = true;

    public string? ReturnUrl { get; set; }   // kayıttan sonra dönülecek yerel adres (örn. QR bağlantısı)
    public string? Error { get; set; }
}
