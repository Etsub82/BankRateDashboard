using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BankRateDashboard.Service
{
    public class ScraperManager
    {
        private readonly IEnumerable<IScraperService> _scrapers;
        private readonly ILogger<ScraperManager> _logger;

        public ScraperManager(IEnumerable<IScraperService> scrapers, ILogger<ScraperManager> logger)
        {
            _scrapers = scrapers;
            _logger = logger;
        }

        public async Task RunAllScrapersAsync()
        {
            _logger.LogInformation("ScraperManager: Running all scrapers at {Time}", DateTime.UtcNow);
            foreach (var scraper in _scrapers)
            {
                try
                {
                    await scraper.ScrapeAndSaveAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ScraperManager: Scraper {Type} failed.", scraper.GetType().Name);
                }
            }
            _logger.LogInformation("ScraperManager: All scrapers completed.");
        }
    }
}
