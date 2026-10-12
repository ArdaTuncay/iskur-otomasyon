namespace IskurOtomasyon.Models;

// Hata sayfasına hata kodunu (istek numarasını) taşır. Veritabanı tablosu değildir.
public class ErrorViewModel
{
    public string? RequestId { get; set; }

    // Olmayan bir adres açıldıysa "Sayfa bulunamadı" gösterilir
    public bool IsNotFound { get; set; }

    public bool ShowRequestId => !IsNotFound && !string.IsNullOrEmpty(RequestId);
}
