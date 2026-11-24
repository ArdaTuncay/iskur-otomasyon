using IskurOtomasyon.Models;

namespace IskurOtomasyon.Obis;

// Selçuk OBİS ile konuşan tek nokta (24 Kasım, toplantı madde 9): şifre doğrulama ve kişi bilgisi. Arayüz olmasının nedeni:
// gerçek API gelene kadar sahte OBİS (FakeObisClient) kullanılır, gelince yalnız gerçek hâli eklenip ayardan geçilir.
public interface IObisClient
{
    // Numara ve OBİS şifresi doğru mu. OBİS'e ulaşılamazsa ObisUnavailableException.
    Task<bool> CheckPasswordAsync(string loginNo, string password);

    // Numaranın OBİS'teki bilgileri; böyle biri yoksa null. OBİS'e ulaşılamazsa ObisUnavailableException.
    Task<ObisPerson?> FindAsync(string loginNo);
}

// OBİS'ten gelen kişi. IBAN okuldan gelmez (öğrenci ilk girişte yazar). Personelde öğrenim türü, T.C. ve kayıt yılı boştur.
public class ObisPerson
{
    public string LoginNo { get; set; } = "";          // öğrenci numarası ya da sicil numarası
    public bool IsStudent { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? DepartmentName { get; set; }        // bizim Bölümler listesindeki adla eşleştirilir
    public EducationType? EducationType { get; set; }
    public string? Phone { get; set; }
    public string? NationalId { get; set; }
    public int? EnrollmentYear { get; set; }
}

// OBİS'e ulaşılamadı (ağ hatası, API kapalı). Ekranda "OBİS'e şu an ulaşılamıyor" denir.
public class ObisUnavailableException : Exception
{
    public ObisUnavailableException(string message, Exception? inner = null) : base(message, inner) { }
}
