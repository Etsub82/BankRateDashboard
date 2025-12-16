using BankRateDashboard.Data;
using BankRateDashboard.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace BankRateDashboard.Service
{
    public class CbeScraper : IScraperService
    {
        private readonly AppDbContext _db;
        private const string Url = "https://combanketh.et/api/exchange-rate"; // ✅ Official API endpoint

        public CbeScraper(AppDbContext db)
        {
            _db = db;
        }

        public async Task ScrapeAndSaveAsync()
        {
            Console.WriteLine("CbeScraper: Starting scrape.");
            using var client = new HttpClient();

            try
            {
                var response = await client.GetStringAsync(Url);
                var data = JsonSerializer.Deserialize<JsonElement>(response);
                Console.WriteLine($"CbeScraper: Received data: {response.Substring(0, Math.Min(response.Length, 200))}..."); // Log first 200 chars of response

                if (data.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in data.EnumerateArray())
                    {
                        var currency = item.GetProperty("CurrencyCode").GetString();
                        var buyRate = item.GetProperty("BuyingRate").GetDecimal();
                        var sellRate = item.GetProperty("SellingRate").GetDecimal();

                        var rate = new Rate
                        {
                            BankName = "CBE",
                            Currency = currency,
                            BuyRate = buyRate,
                            SellRate = sellRate,
                            DateScraped = DateTime.UtcNow
                        };
                        Console.WriteLine($"CbeScraper: Scraped {rate.Currency} - Buy: {rate.BuyRate}, Sell: {rate.SellRate}");

                        bool exists = await _db.Rates.AnyAsync(r =>
                            r.BankName == rate.BankName &&
                            r.Currency == rate.Currency &&
                            r.DateScraped.Date == DateTime.UtcNow.Date);

                        if (!exists)
                        {
                            _db.Rates.Add(rate);
                            Console.WriteLine($"CbeScraper: Adding new rate for {rate.Currency}.");
                        }
                        else
                        {
                            Console.WriteLine($"CbeScraper: Rate for {rate.Currency} already exists for today, skipping addition.");
                        }
                    }

                    await _db.SaveChangesAsync();
                    Console.WriteLine("CbeScraper: Changes saved to database.");
                }
                else
                {
                    Console.WriteLine("CbeScraper: API response is not an array.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CbeScraper: Error during scraping: {ex.Message}");
            }
        }
    }
}
