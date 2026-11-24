using IskurOtomasyon.Obis;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace IskurOtomasyon.Filters;

// Yalnız OBİS'li modda açılan sayfalar (OBİS'ten getirerek kişi ekleme): Kayıtlı modda 404 döner.
public class ObisModeOnlyAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var mode = context.HttpContext.RequestServices.GetRequiredService<AuthMode>();
        if (!mode.IsObis) context.Result = new NotFoundResult();
    }
}
