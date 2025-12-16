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
    // ✅ Notice ": IScraperService"
    public class AwashScraper : IScraperService
    {
        private readonly AppDbContext _db;
        private const string Url = "https://awashbank.com/";

        public AwashScraper(AppDbContext db)
        {
            _db = db;
        }

        public async Task ScrapeAndSaveAsync()
        {
            Console.WriteLine("AwashScraper: Starting scrape.");
            try
            {
                var web = new HtmlWeb();
                var doc = await web.LoadFromWebAsync(Url);
                Console.WriteLine($"AwashScraper: Loaded URL: {Url}");

                var rows = doc.DocumentNode.SelectNodes("//table[@class='table mb-0 table-bordered fs--2 border-200 overflow-hidden table-running-project mb-3']//tbody//tr");
                if (rows == null)
                {
                    Console.WriteLine("AwashScraper: No rows found in the exchange rate table.");
                    return;
                }

                foreach (var row in rows)
                {
                    var currencyNode = row.SelectSingleNode("td[1]//p[@class='text-500 fs--2 mb-0']");
                    var buyRateNode = row.SelectSingleNode("td[2]//p[@class='fs--1 mb-0 fw-semi-bold cb']");
                    var sellRateNode = row.SelectSingleNode("td[3]//p[@class='fs--1 mb-0 fw-semi-bold cs']");

                    if (currencyNode == null || buyRateNode == null || sellRateNode == null)
                    {
                        Console.WriteLine("AwashScraper: Skipping row due to missing currency, buy rate, or sell rate nodes.");
                        continue;
                    }

                    string currencyCode = currencyNode.InnerText.Trim();
                    string buyRateText = buyRateNode.InnerText.Trim().Replace(",", "");
                    string sellRateText = sellRateNode.InnerText.Trim().Replace(",", "");

                    if (!decimal.TryParse(buyRateText, out decimal buyRate) ||
                        !decimal.TryParse(sellRateText, out decimal sellRate))
                    {
                        Console.WriteLine($"AwashScraper: Failed to parse rates for currency {currencyCode}. Buy: {buyRateText}, Sell: {sellRateText}");
                        continue; // skip this row if parsing fails
                    }

                    var rate = new Rate
                    {
                        BankName = "Awash Bank",
                        Currency = currencyCode,
                        BuyRate = buyRate,
                        SellRate = sellRate,
                        DateScraped = DateTime.UtcNow
                    };
                    Console.WriteLine($"AwashScraper: Scraped {rate.Currency} - Buy: {rate.BuyRate}, Sell: {rate.SellRate}");

                    // Only insert if new data OR updated
                    var exists = await _db.Rates.AnyAsync(r =>
                        r.BankName == rate.BankName &&
                        r.Currency == rate.Currency &&
                        r.DateScraped.Date == DateTime.UtcNow.Date);

                    if (!exists)
                    {
                        _db.Rates.Add(rate);
                        Console.WriteLine($"AwashScraper: Adding new rate for {rate.Currency}.");
                    }
                    else
                    {
                        Console.WriteLine($"AwashScraper: Rate for {rate.Currency} already exists for today, skipping addition.");
                    }
                }

                await _db.SaveChangesAsync();
                Console.WriteLine("AwashScraper: Changes saved to database.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"AwashScraper: Error during scraping: {ex.Message}");
            }
        }
    }
}
