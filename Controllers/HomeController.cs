using Microsoft.AspNetCore.Mvc;
using BankRateDashboard.Data;
using BankRateDashboard.Models;
using BankRateDashboard.Service;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using System;

namespace BankRateDashboard.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ScraperManager _scraperManager;

        public HomeController(AppDbContext db, ScraperManager scraperManager)
        {
            _db = db;
            _scraperManager = scraperManager;
        }

        public async Task<IActionResult> Index(string? currency = null)
        {
            // Get the most recent scrape date
            var latestDate = await _db.Rates
                .OrderByDescending(r => r.DateScraped)
                .Select(r => r.DateScraped.Date)
                .FirstOrDefaultAsync();

            var query = _db.Rates.Where(r => r.DateScraped.Date == latestDate);

            if (!string.IsNullOrEmpty(currency))
                query = query.Where(r => r.Currency == currency);

            var rates = await query
                .OrderBy(r => r.BankName)
                .ThenBy(r => r.Currency)
                .ToListAsync();

            // Available currencies for filter
            var currencies = await _db.Rates
                .Where(r => r.DateScraped.Date == latestDate)
                .Select(r => r.Currency)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var vm = new DashboardViewModel
            {
                Rates = rates,
                LatestDate = latestDate,
                SelectedCurrency = currency,
                AvailableCurrencies = currencies,
                BestBuyRates = GetBestRates(rates, best: true),
                BestSellRates = GetBestRates(rates, best: false),
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Refresh()
        {
            await _scraperManager.RunAllScrapersAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> History(string bank, string currency)
        {
            var history = await _db.Rates
                .Where(r => r.BankName == bank && r.Currency == currency)
                .OrderByDescending(r => r.DateScraped)
                .Take(30)
                .ToListAsync();

            ViewBag.Bank = bank;
            ViewBag.Currency = currency;
            return View(history);
        }

        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private static Dictionary<string, (string BankName, decimal Rate)> GetBestRates(
            List<Rate> rates, bool best)
        {
            var result = new Dictionary<string, (string, decimal)>();
            foreach (var g in rates.GroupBy(r => r.Currency))
            {
                Rate? winner = best
                    ? g.OrderByDescending(r => r.BuyRate).FirstOrDefault()
                    : g.OrderBy(r => r.SellRate).FirstOrDefault();
                if (winner != null)
                    result[g.Key] = (winner.BankName, best ? winner.BuyRate : winner.SellRate);
            }
            return result;
        }
    }
}
