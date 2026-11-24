using IskurOtomasyon.Obis;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace IskurOtomasyon.Filters;

// Yalnız Kayıtlı modda açılan sayfalar (Şifre değiştir, Şifremi unuttum): OBİS'li modda şifre OBİS'tedir, bu sayfalar 404 döner.
public class LocalModeOnlyAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var mode = context.HttpContext.RequestServices.GetRequiredService<AuthMode>();
        if (mode.IsObis) context.Result = new NotFoundResult();
    }
}
