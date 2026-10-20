using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Giriş ve "Şifremi unuttum" ekranlarında numaradan kullanıcıyı bulur. Ekranda iki sekme var: "Öğrenci" sekmesi
// öğrencileri, "Personel" sekmesi üç personel rolünü (Fakülte Yönetimi, bölüm başkanı, danışman) arar.
// Sicil numarası personel arasında tek olduğu için (AppDbContext'teki indeks) en fazla bir kullanıcı bulunur.
public static class UserLookup
{
    public static async Task<User?> FindAsync(AppDbContext db, UserRole tab, string loginNo)
    {
        var users = db.Users.Include(u => u.Department).Where(u => u.LoginNo == loginNo);
        if (tab == UserRole.Student)
        {
            users = users.Where(u => u.Role == UserRole.Student);
        }
        else
        {
            users = users.Where(u => u.Role != UserRole.Student);
        }
        return await users.FirstOrDefaultAsync();
    }
}
