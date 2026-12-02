using System;
using System.Security.Claims;
using System.Threading.Tasks;
using ArenaKurs.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace ArenaKurs.Web.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class AuthorizePermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public string ModuleName { get; }
        public string PermissionType { get; }

        public AuthorizePermissionAttribute(string moduleName, string permissionType = "view")
        {
            ModuleName = moduleName;
            PermissionType = permissionType;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            if (user?.Identity == null || !user.Identity.IsAuthenticated)
            {
                context.Result = new RedirectToActionResult("Login", "Auth", new { area = "Admin", returnUrl = context.HttpContext.Request.Path });
                return;
            }

            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                context.Result = new RedirectToActionResult("Login", "Auth", new { area = "Admin" });
                return;
            }

            var isSuperAdminClaim = user.FindFirst("IsSuperAdmin")?.Value;
            if (bool.TryParse(isSuperAdminClaim, out var isSuper) && isSuper)
            {
                // SuperAdmin has full bypass
                return;
            }

            var permissionService = context.HttpContext.RequestServices.GetRequiredService<IPermissionService>();
            var hasPermission = await permissionService.HasPermissionAsync(userId, ModuleName, PermissionType);

            if (!hasPermission)
            {
                context.Result = new RedirectToActionResult("AccessDenied", "Auth", new { area = "Admin" });
            }
        }
    }
}
