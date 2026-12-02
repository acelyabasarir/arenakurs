using System;
using System.Threading.Tasks;
using ArenaKurs.Core.Entities;
using ArenaKurs.Data.Context;

namespace ArenaKurs.Web.Services
{
    public class AdminLogService : IAdminLogService
    {
        private readonly AppDbContext _context;

        public AdminLogService(AppDbContext context)
        {
            _context = context;
        }

        public async Task LogAsync(int? userId, string action, string moduleName, string? details = null, string? ipAddress = null)
        {
            try
            {
                var log = new AdminLog
                {
                    UserId = userId,
                    Action = action,
                    ModuleName = moduleName,
                    Details = details,
                    IpAddress = ipAddress,
                    CreatedAt = DateTime.UtcNow
                };

                await _context.AdminLogs.AddAsync(log);
                await _context.SaveChangesAsync();
            }
            catch
            {
                // Logging failure shouldn't crash the request
            }
        }
    }
}
