using IskurOtomasyon.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Filters;

// Kayıt formunu doldurmamış öğrenci öğrenci sayfalarını açamaz: her istekte bakılır, form tamamlanmadıysa
// (Students.RegisteredAt boş) kayıt formuna yönlendirilir, açmak istediği adres ReturnUrl ile saklanır.
// Program.cs'te bütün controller'lara eklenir; tek yerde olduğu için yeni öğrenci sayfaları da kendiliğinden korunur.
public class RegistrationRequiredFilter : IAsyncActionFilter
{
    private readonly AppDbContext _db;

    public RegistrationRequiredFilter(AppDbContext db)
    {
        _db = db;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        var controller = context.RouteData.Values["controller"]?.ToString() ?? "";

        // Yalnız öğrenci sayfaları (StudentXxx); kayıt formunun kendisi, giriş/çıkış ve şifre değiştirme açık kalır
        var isStudentPage = controller.StartsWith("Student") && controller != "StudentRegistration";
        if (user.IsInRole("Student") && isStudentPage)
        {
            var userId = CurrentUser.Id(user);
            var registered = await _db.Students.AnyAsync(s => s.UserId == userId && s.RegisteredAt != null);
            if (!registered)
            {
                var returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
                context.Result = new RedirectToActionResult("Index", "StudentRegistration", new { returnUrl });
                return;
            }
        }
        await next();
    }
}
