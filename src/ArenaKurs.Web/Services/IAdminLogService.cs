using System.Threading.Tasks;

namespace ArenaKurs.Web.Services
{
    public interface IAdminLogService
    {
        Task LogAsync(int? userId, string action, string moduleName, string? details = null, string? ipAddress = null);
    }
}
