using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Persistence;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.Persistence
{
    public class DatabaseHealthProbe : IDatabaseHealthProbe
    {
        private readonly ApplicationDbContext _context;

        public DatabaseHealthProbe(ApplicationDbContext context)
        {
            _context = context;
        }

        public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
            _context.Database.CanConnectAsync(cancellationToken);
    }
}
