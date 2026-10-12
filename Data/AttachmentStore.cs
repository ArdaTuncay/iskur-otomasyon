namespace IskurOtomasyon.Data;

// İzin / mazeret talebine eklenen belgeleri saklar. Dosyalar wwwroot dışında (App_Data/uploads) durur,
// yani adresle doğrudan açılamaz; sadece personel Onaylar sayfasındaki bağlantıdan, yetki kontrolüyle görür.
public class AttachmentStore
{
    public const long MaxBytes = 5 * 1024 * 1024;   // 5 MB

    // İzin verilen uzantılar ve tarayıcıya söylenecek dosya türü
    private static readonly Dictionary<string, string> ContentTypes = new()
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png"
    };

    private readonly string _folder;

    public AttachmentStore(string contentRootPath)
    {
        _folder = Path.Combine(contentRootPath, "App_Data", "uploads");
    }

    // Hata varsa mesajını, yoksa null döner
    public static string? Validate(IFormFile file)
    {
        if (!ContentTypes.ContainsKey(Path.GetExtension(file.FileName).ToLowerInvariant()))
        {
            return "Belge PDF, JPG ya da PNG olmalı.";
        }
        if (file.Length == 0) return "Seçilen belge boş.";
        if (file.Length > MaxBytes) return "Belge en fazla 5 MB olabilir.";
        return null;
    }

    // Dosyayı rastgele bir adla kaydeder ve bu adı döner (veritabanına yazılır).
    // Öğrencinin verdiği dosya adı kullanılmaz: "../" gibi adlarla başka klasöre yazılmasın diye.
    public async Task<string> SaveAsync(IFormFile file)
    {
        Directory.CreateDirectory(_folder);
        var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = File.Create(Path.Combine(_folder, fileName));
        await file.CopyToAsync(stream);
        return fileName;
    }

    // Kayıtlı dosyanın tam yolu; dosya yoksa null
    public string? GetFullPath(string fileName)
    {
        var path = Path.Combine(_folder, Path.GetFileName(fileName));
        return File.Exists(path) ? path : null;
    }

    public static string GetContentType(string fileName)
    {
        return ContentTypes[Path.GetExtension(fileName).ToLowerInvariant()];
    }
}
