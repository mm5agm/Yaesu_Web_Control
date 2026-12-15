using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Yaesu_Web_Control.Services;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// Turns a set the radio refused ("?;") that no endpoint caught into a
    /// 502 with the same body as the endpoints that do catch it.
    /// </summary>
    public sealed class CatRefusalFilterAttribute : ExceptionFilterAttribute
    {
        public static object Body(CatRejectedException ex) =>
            new { error = ex.Message, command = ex.Command };

        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is CatRejectedException ex)
            {
                context.Result = new ObjectResult(Body(ex)) { StatusCode = 502 };
                context.ExceptionHandled = true;
            }
        }
    }
}
