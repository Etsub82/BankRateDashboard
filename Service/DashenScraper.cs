using BankRateDashboard.Data;
using BankRateDashboard.Models;
using HtmlAgilityPack;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BankRateDashboard.Service
{
    public class DashenScraper : IScraperService
    {
        private readonly AppDbContext _db;
        private const string Url = "https://dashenbanksc.com/exchange-rate/"; // use the actual exchange rate page

        public DashenScraper(AppDbContext db)
        {
            _db = db;
        }

        public async Task ScrapeAndSaveAsync()
        {
            Console.WriteLine("DashenScraper: Starting scrape.");
            try
            {
                var web = new HtmlWeb();
                var doc = await web.LoadFromWebAsync(Url);
                Console.WriteLine($"DashenScraper: Loaded URL: {Url}");

                // Find the first currency rate table (Cash Buying/Selling)
                var table = doc.DocumentNode.SelectSingleNode("//div[@class='et_pb_tab_content']//table");
                if (table == null)
                {
                    Console.WriteLine("DashenScraper: No currency rate table found.");
                    return;
                }

                var rows = table.SelectNodes(".//tr");
                if (rows == null || rows.Count <= 1)
                {
                    Console.WriteLine("DashenScraper: No data rows found in table.");
                    return;
                }

                foreach (var row in rows.Skip(1)) // skip header row
                {
                    var cells = row.SelectNodes("td");
                    if (cells == null || cells.Count < 4)
                    {
                        Console.WriteLine("DashenScraper: Skipping row due to insufficient cells.");
                        continue;
                    }

                    string currencyCode = HtmlEntity.DeEntitize(cells[0].InnerText.Trim());
                    string currencyName = HtmlEntity.DeEntitize(cells[1].InnerText.Trim());

                    // Clean and parse numeric values safely
                    bool buyParsed = decimal.TryParse(cells[2].InnerText.Trim().Replace(",", ""), out decimal buyRate);
                    bool sellParsed = decimal.TryParse(cells[3].InnerText.Trim().Replace(",", ""), out decimal sellRate);

                    if (!buyParsed || !sellParsed)
                    {
                        Console.WriteLine($"DashenScraper: Failed to parse rates for {currencyCode} - {currencyName}.");
                        continue;
                    }

                    var rate = new Rate
                    {
                        BankName = "Dashen Bank",
                        Currency = $"{currencyCode} - {currencyName}",
                        BuyRate = buyRate,
                        SellRate = sellRate,
                        DateScraped = DateTime.UtcNow
                    };
                    Console.WriteLine($"DashenScraper: Scraped {rate.Currency} - Buy: {rate.BuyRate}, Sell: {rate.SellRate}");

                    // Avoid duplicates for same day
                    var exists = await _db.Rates.AnyAsync(r =>
                        r.BankName == rate.BankName &&
                        r.Currency == rate.Currency &&
                        r.DateScraped.Date == DateTime.UtcNow.Date);

                    if (!exists)
                    {
                        _db.Rates.Add(rate);
                        Console.WriteLine($"DashenScraper: Adding new rate for {rate.Currency}.");
                    }
                    else
                    {
                        Console.WriteLine($"DashenScraper: Rate for {rate.Currency} already exists for today, skipping addition.");
                    }
                }

                await _db.SaveChangesAsync();
                Console.WriteLine("DashenScraper: Changes saved to database.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DashenScraper: Error during scraping: {ex.Message}");
            }
        }
    }
}
