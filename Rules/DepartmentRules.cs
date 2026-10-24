using System.Globalization;

namespace IskurOtomasyon.Rules;

// Bölüm adı kuralları (Bölümler sayfası): ad zorunlu, en fazla 100 karakter ve başka bir bölümle aynı olamaz.
// Büyük/küçük harf farkı aynı ad sayılır ("bilgisayar mühendisliği" = "Bilgisayar Mühendisliği").
public static class DepartmentRules
{
    public const int MaxNameLength = 100;

    // otherNames: düzenlenen bölüm dışındaki bölümlerin adları. Hata yoksa null döner.
    public static string? Validate(string name, IEnumerable<string> otherNames)
    {
        if (name.Length == 0) return "Bölüm adı boş olamaz.";
        if (name.Length > MaxNameLength) return $"Bölüm adı en fazla {MaxNameLength} karakter olabilir.";

        var turkish = new CultureInfo("tr-TR");
        if (otherNames.Any(n => n.ToLower(turkish) == name.ToLower(turkish))) return "Bu adla bir bölüm zaten var.";
        return null;
    }
}
