using System;
using System.Linq;
using System.Threading.Tasks;
using ArenaKurs.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace ArenaKurs.Web.Services
{
    public class PermissionService : IPermissionService
    {
        private readonly AppDbContext _context;

        public PermissionService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> HasPermissionAsync(int userId, string moduleName, string permissionType)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .ThenInclude(r => r!.Permissions)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null || !user.IsActive)
                return false;

            if (user.IsSuperAdmin)
                return true;

            if (user.Role == null || !user.Role.IsActive)
                return false;

            var perm = user.Role.Permissions.FirstOrDefault(p => 
                string.Equals(p.ModuleName, moduleName, StringComparison.OrdinalIgnoreCase));

            if (perm == null)
                return false;

            return permissionType.ToLowerInvariant() switch
            {
                "view" => perm.CanView,
                "create" => perm.CanCreate,
                "edit" => perm.CanEdit,
                "delete" => perm.CanDelete,
                _ => false
            };
        }

        public async Task<bool> CanViewModuleAsync(int userId, string moduleName)
        {
            return await HasPermissionAsync(userId, moduleName, "view");
        }
    }
}
