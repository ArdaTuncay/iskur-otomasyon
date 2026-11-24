using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Obis;

// OBİS'teki bölüm adını bizim Bölümler listesindeki bölümle eşleştirir (büyük/küçük harf ve baştaki/sondaki boşluk
// önemsiz). Eşleşmezse null: kişi eklerken bölüm elle seçilir, girişte eski bölüm kalır.
public static class ObisDepartments
{
    public static async Task<Department?> MatchAsync(AppDbContext db, string? obisName)
    {
        if (string.IsNullOrWhiteSpace(obisName)) return null;
        var wanted = obisName.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR"));
        var departments = await db.Departments.ToListAsync();
        foreach (var department in departments)
        {
            if (department.Name.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR")) == wanted) return department;
        }
        return null;
    }
}
