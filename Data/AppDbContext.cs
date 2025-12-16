using Microsoft.EntityFrameworkCore;
using BankRateDashboard.Models;

namespace BankRateDashboard.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }


        public DbSet<Rate> Rates { get; set; }

    }
}
