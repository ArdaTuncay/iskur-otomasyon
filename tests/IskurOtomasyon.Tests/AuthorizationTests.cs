using System.Reflection;
using IskurOtomasyon.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskurOtomasyon.Tests;

// Yetkisiz erişim: her controller rolle korunur (giriş sayfası, ana adres ve "Şifremi unuttum" hariç), öğrenci sayfaları
// yalnız öğrenciye, personel sayfaları öğrenciye kapalıdır; form gönderen her action antiforgery ister.
// Veri kapsamı (kimin hangi öğrenciyi gördüğü) StudentScopeTests'te.
public class AuthorizationTests
{
    private static readonly string[] Public = { nameof(AccountController), nameof(HomeController), nameof(PasswordResetController) };

    private static IEnumerable<Type> Controllers() =>
        typeof(AccountController).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Controller)) && !t.IsAbstract);

    [Fact]
    public void Every_page_except_login_needs_a_role()
    {
        foreach (var controller in Controllers().Where(c => !Public.Contains(c.Name)))
        {
            var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();
            Assert.True(authorize != null, $"{controller.Name}: [Authorize] yok");
            if (controller.Name == nameof(PasswordChangeController)) continue;   // her giriş yapmış kullanıcı kendi şifresini değiştirir

            var roles = (authorize!.Roles ?? "").Split(',');
            if (controller.Name.StartsWith("Student")) Assert.Equal(new[] { "Student" }, roles);
            else Assert.DoesNotContain("Student", roles);
        }
    }

    [Fact]
    public void Every_post_action_checks_antiforgery()
    {
        foreach (var controller in Controllers())
        {
            var posts = controller.GetMethods().Where(m => m.GetCustomAttribute<HttpPostAttribute>() != null);
            foreach (var action in posts)
            {
                Assert.True(action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>() != null, $"{controller.Name}.{action.Name}: antiforgery yok");
            }
        }
    }
}
