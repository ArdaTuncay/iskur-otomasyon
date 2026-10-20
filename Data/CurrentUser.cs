using System.Security.Claims;

namespace IskurOtomasyon.Data;

// Giriş yapan kullanıcının numarası (Users.Id). Cookie'deki NameIdentifier claim'inden okunur; formdan ya da adresten
// alınmaz, böylece kimse başkasının numarasını göndererek onun adına işlem yapamaz.
public static class CurrentUser
{
    public static int Id(ClaimsPrincipal user)
    {
        return int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
