using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Data;
using System.Security.Claims;

namespace ShippingPalletSystem.Middleware // optional: sesuaikan namespace kalau perlu
{
    public class EmployeeValidationMiddleware
    {
        private readonly RequestDelegate _next;

        public EmployeeValidationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ApplicationDbContext dbContext)
        {
            var path = context.Request.Path.Value?.ToLower() ?? "";

            // Skip static files & AccessDenied page
            if (path.Contains(".") || path.Contains("/shared/accessdenied"))
            {
                await _next(context);
                return;
            }

            if (context.User.Identity?.IsAuthenticated == true)
            {
                string windowsUser = context.User.Identity.Name!;

                var employee = await dbContext.Employees
                    .FirstOrDefaultAsync(e => e.WindowsUserName == windowsUser);

                if (employee != null && employee.IsActive)
                {
                    // User terdaftar & aktif → full access
                    context.Items["IsRegisteredEmployee"] = true;
                    context.Items["IsAdmin"] = employee.IsAdmin;

                    var claims = new List<Claim>
                    {
                        new Claim("IsRegistered", "true"),
                        new Claim("IsAdmin", employee.IsAdmin.ToString())
                    };
                    var identity = new ClaimsIdentity(claims);
                    context.User.AddIdentity(identity);
                }
                else
                {
                    // USER ASING → boleh masuk, tapi hanya read-only (hanya bisa lihat Loading/Index)
                    context.Items["IsRegisteredEmployee"] = false;
                    context.Items["IsAdmin"] = false;

                    var claims = new List<Claim>
                    {
                        new Claim("IsRegistered", "false")
                    };
                    var identity = new ClaimsIdentity(claims);
                    context.User.AddIdentity(identity);
                }
            }

            await _next(context);
        }
    }

    // Extension method biar enak dipanggil di Program.cs
    public static class EmployeeValidationMiddlewareExtensions
    {
        public static IApplicationBuilder UseEmployeeValidation(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<EmployeeValidationMiddleware>();
        }
    }
}