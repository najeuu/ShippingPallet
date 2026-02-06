using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Data;
using System.Threading.Tasks;

namespace ShippingPalletSystem.Security
{
    public class AuthorizationHandlerAttribute : TypeFilterAttribute
    {
        public AuthorizationHandlerAttribute() : base(typeof(AuthorizationHandlerFilter))
        {
        }

        private class AuthorizationHandlerFilter : IAsyncActionFilter
        {
            private readonly ApplicationDbContext _context;

            public AuthorizationHandlerFilter(ApplicationDbContext context)
            {
                _context = context;
            }

            public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
            {
                var httpContext = context.HttpContext;
                var user = httpContext.User;

                // Force Windows Authentication kalau belum login
                if (!user.Identity?.IsAuthenticated ?? true)
                {
                    context.Result = new ChallengeResult();
                    return;
                }

                string windowsUser = user.Identity!.Name!;

                var employee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.WindowsUserName == windowsUser && e.IsActive);

                if (employee == null)
                {
                    // Belum terdaftar atau non-aktif → Access Denied
                    context.Result = new ViewResult
                    {
                        ViewName = "~/Views/Shared/AccessDenied.cshtml"
                    };
                    return;
                }

                // Simpan employee untuk dipakai di action
                httpContext.Items["CurrentEmployee"] = employee;

                await next(); // Lanjut ke action
            }
        }
    }
}