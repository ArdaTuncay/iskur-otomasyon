namespace IskurOtomasyon.Models;

// Hata sayfasına hata kodunu (istek numarasını) taşır. Veritabanı tablosu değildir.
public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
