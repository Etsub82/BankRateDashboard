using Microsoft.AspNetCore.Mvc;
using BankRateDashboard.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace BankRateDashboard.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        public HomeController(AppDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var latest = await _db.Rates
                                 .OrderByDescending(r => r.DateScraped)
                                 .ToListAsync();
            return View(latest);
        }
    }
}
