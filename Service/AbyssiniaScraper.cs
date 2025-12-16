using BankRateDashboard.Data;
using BankRateDashboard.Models;
using BankRateDashboard.Service;
using HtmlAgilityPack;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BankRateDashboard.Service
{
    // ✅ Implements IScraperService
    public class AbyssiniaScraper : IScraperService
    {
        private readonly AppDbContext _db;
        private const string Url = "https://bankofabyssinia.com/";

        public AbyssiniaScraper(AppDbContext db)
        {
            _db = db;
        }

        public async Task ScrapeAndSaveAsync()
        {
            Console.WriteLine("AbyssiniaScraper: Starting scrape.");
            try
            {
                var web = new HtmlWeb();
                var doc = await web.LoadFromWebAsync(Url);

                // Example: select rows from HTML table (update XPath as needed)
                var rows = doc.DocumentNode.SelectNodes("//table//tr");
                if (rows == null)
                {
                    Console.WriteLine("AbyssiniaScraper: No rows found.");
                    return;
                }

                foreach (var row in rows.Skip(1))
                {
                    var cells = row.SelectNodes("td");
                    if (cells == null || cells.Count < 3)
                    {
                        Console.WriteLine("AbyssiniaScraper: Skipping row due to insufficient cells.");
                        continue;
                    }

                    // Try parsing buy/sell rates safely
                    if (!decimal.TryParse(cells[1].InnerText.Trim(), out decimal buyRate) ||
                        !decimal.TryParse(cells[2].InnerText.Trim(), out decimal sellRate))
                    {
                        Console.WriteLine($"AbyssiniaScraper: Failed to parse rates for currency {cells[0].InnerText.Trim()}.");
                        continue; // skip this row if parsing fails
                    }

                    var rate = new Rate
                    {
                        BankName = "Bank of Abyssinia",
                        Currency = cells[0].InnerText.Trim(),
                        BuyRate = buyRate,
                        SellRate = sellRate,
                        DateScraped = DateTime.UtcNow
                    };
                    Console.WriteLine($"AbyssiniaScraper: Scraped {rate.Currency} - Buy: {rate.BuyRate}, Sell: {rate.SellRate}");

                    // Only insert if new data OR updated
                    var exists = await _db.Rates.AnyAsync(r =>
                        r.BankName == rate.BankName &&
                        r.Currency == rate.Currency &&
                        r.DateScraped.Date == DateTime.UtcNow.Date);

                    if (!exists)
                    {
                        _db.Rates.Add(rate);
                        Console.WriteLine($"AbyssiniaScraper: Adding new rate for {rate.Currency}.");
                    }
                    else
                    {
                        Console.WriteLine($"AbyssiniaScraper: Rate for {rate.Currency} already exists for today, skipping addition.");
                    }
                }

                await _db.SaveChangesAsync();
                Console.WriteLine("AbyssiniaScraper: Changes saved to database.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"AbyssiniaScraper: Error during scraping: {ex.Message}");
            }
        }
    }
}
