using System.Threading.Tasks;

namespace ArenaKurs.Web.Services
{
    public interface IPermissionService
    {
        Task<bool> HasPermissionAsync(int userId, string moduleName, string permissionType);
        Task<bool> CanViewModuleAsync(int userId, string moduleName);
    }
}
