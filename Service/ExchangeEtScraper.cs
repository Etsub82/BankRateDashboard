using BankRateDashboard.Data;
using BankRateDashboard.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BankRateDashboard.Service
{
    public class ExchangeEtScraper : IScraperService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<ExchangeEtScraper> _logger;
        private const string Url = "https://www.exchange.et/";

        private static readonly Dictionary<string, string> BankNameMap = new(StringComparer.OrdinalIgnoreCase)
        {
            { "CBE",       "Commercial Bank of Ethiopia" },
            { "Dashen",    "Dashen Bank" },
            { "Awash",     "Awash Bank" },
            { "Abyssinia", "Bank of Abyssinia" },
            { "Wegagen",   "Wegagen Bank" },
            { "Zemen",     "Zemen Bank" },
            { "ZamZam",    "ZamZam Bank" },
            { "Tsehay",    "Tsehay Bank" },
            { "Bunna",     "Bunna Bank" },
            { "Berhan",    "Berhan Bank" },
            { "Cooperative","Cooperative Bank of Oromia" },
            { "Enat",      "Enat Bank" },
            { "Lion",      "Lion Bank" },
            { "Nib",       "NIB Bank" },
            { "Oromia",    "Oromia Bank" },
            { "Siinqee",   "Siinqee Bank" },
            { "Hijra",     "Hijra Bank" },
            { "Amhara",    "Amhara Bank" },
            { "Gadaa",     "Gadaa Bank" },
        };

        // Matches escaped JSON objects inside Next.js __next_f push strings
        // e.g. {\"id\":\"usd-etb-cbe-cash\",\"pair\":\"USD/ETB\",\"bankName\":\"CBE\",...}
        private static readonly Regex EscapedObjectRegex = new(
            @"\{\\""id\\"":\\""[^""]+\\"",[^}\\]*\\""pair\\"":.*?\\""rateType\\"":.*?\\""CASH\\""\}",
            RegexOptions.Singleline | RegexOptions.Compiled);

        public ExchangeEtScraper(AppDbContext db, ILogger<ExchangeEtScraper> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task ScrapeAndSaveAsync()
        {
            _logger.LogInformation("ExchangeEtScraper: Starting scrape from exchange.et");
            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Add("User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0");

                var html = await client.GetStringAsync(Url);
                _logger.LogInformation("ExchangeEtScraper: Downloaded {Len} bytes", html.Length);

                var rates = ParseRates(html);
                _logger.LogInformation("ExchangeEtScraper: Parsed {Count} rate objects", rates.Count);

                if (rates.Count == 0)
                {
                    _logger.LogWarning("ExchangeEtScraper: No rates parsed — page structure may have changed.");
                    return;
                }

                int added = 0;
                foreach (var rate in rates)
                {
                    var exists = await _db.Rates.AnyAsync(r =>
                        r.BankName == rate.BankName &&
                        r.Currency == rate.Currency &&
                        r.DateScraped.Date == rate.DateScraped.Date);

                    if (!exists)
                    {
                        _db.Rates.Add(rate);
                        added++;
                    }
                }

                await _db.SaveChangesAsync();
                _logger.LogInformation("ExchangeEtScraper: Saved {Count} new rates.", added);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ExchangeEtScraper: Error during scraping.");
            }
        }

        private List<Rate> ParseRates(string html)
        {
            var results = new List<Rate>();
            var seen = new HashSet<string>();

            // The Next.js page embeds data as escaped JSON inside JS strings.
            // Each rate object looks like:
            //   {\"id\":\"usd-etb-cbe-cash\",\"pair\":\"USD/ETB\",\"bankName\":\"CBE\",
            //    \"bankFullName\":\"...\",\"buyRate\":155.5,\"sellRate\":158.6,
            //    \"spread\":3.1,\"lastUpdated\":\"Jun 1, 2026\",\"rateDate\":\"2026-06-01\",
            //    ...\"rateType\":\"CASH\"}
            //
            // Strategy: find every occurrence of \"pair\":\" and extract the surrounding object
            // by scanning for the matching escaped-brace boundaries.

            int pos = 0;
            while (true)
            {
                int pairIdx = html.IndexOf("\\\"pair\\\":\\\"", pos, StringComparison.Ordinal);
                if (pairIdx < 0) break;

                // Walk backwards to find the opening \{ of this object
                int objStart = html.LastIndexOf("\\{", pairIdx, StringComparison.Ordinal);
                if (objStart < 0) { pos = pairIdx + 1; continue; }

                // Walk forward counting escaped braces to find the closing \}
                int depth = 0;
                int objEnd = -1;
                for (int i = objStart; i < html.Length - 1; i++)
                {
                    if (html[i] == '\\' && html[i + 1] == '{') { depth++; i++; }
                    else if (html[i] == '\\' && html[i + 1] == '}') { depth--; i++; if (depth == 0) { objEnd = i; break; } }
                }

                if (objEnd < 0) { pos = pairIdx + 1; continue; }

                // Extract the escaped JSON string and unescape it
                var escaped = html.Substring(objStart, objEnd - objStart + 1);
                pos = objEnd + 1;

                // Unescape: \" -> "  and \{ -> {  and \} -> }
                var json = escaped
                    .Replace("\\\"", "\"")
                    .Replace("\\{", "{")
                    .Replace("\\}", "}");

                try
                {
                    var obj = JsonSerializer.Deserialize<JsonElement>(json);

                    if (!obj.TryGetProperty("pair", out var pairEl) ||
                        !obj.TryGetProperty("bankName", out var bankEl) ||
                        !obj.TryGetProperty("buyRate", out var buyEl) ||
                        !obj.TryGetProperty("sellRate", out var sellEl))
                        continue;

                    // Skip INDICATIVE rates (NBE reference rates)
                    if (obj.TryGetProperty("rateType", out var rateTypeEl) &&
                        rateTypeEl.GetString() != "CASH")
                        continue;

                    var pair = pairEl.GetString() ?? "";
                    var bankKey = bankEl.GetString() ?? "";
                    var currency = pair.Contains('/') ? pair.Split('/')[0] : pair;
                    var bankDisplay = BankNameMap.TryGetValue(bankKey, out var mapped) ? mapped : bankKey;

                    // Deduplicate by bank+currency
                    var key = $"{bankDisplay}|{currency}";
                    if (!seen.Add(key)) continue;

                    DateTime rateDate = DateTime.UtcNow.Date;
                    if (obj.TryGetProperty("rateDate", out var datePropEl))
                    {
                        var dateStr = datePropEl.GetString();
                        if (DateTime.TryParse(dateStr, out var parsed))
                            rateDate = parsed.Date;
                    }

                    results.Add(new Rate
                    {
                        BankName = bankDisplay,
                        Currency = currency,
                        BuyRate = buyEl.GetDecimal(),
                        SellRate = sellEl.GetDecimal(),
                        DateScraped = rateDate
                    });
                }
                catch { /* skip malformed */ }
            }

            return results;
        }
    }
}
