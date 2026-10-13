namespace IskurOtomasyon.Models;

// Hata sayfasına hata kodunu (istek numarasını) taşır. Veritabanı tablosu değildir.
public class ErrorViewModel
{
    public string? RequestId { get; set; }

    // Olmayan bir adres açıldıysa "Sayfa bulunamadı" gösterilir
    public bool IsNotFound { get; set; }

    // Deneme sınırı aşıldıysa (429) "Çok fazla deneme" gösterilir
    public bool IsTooManyRequests { get; set; }

    public bool ShowRequestId => !IsNotFound && !IsTooManyRequests && !string.IsNullOrEmpty(RequestId);
}
