using System.Collections.Generic;
using System.Threading.Tasks;

namespace BankRateDashboard.Service
{
    public class ScraperManager
    {
        private readonly IEnumerable<IScraperService> _scrapers;

        public ScraperManager(IEnumerable<IScraperService> scrapers)
        {
            _scrapers = scrapers;
        }

        public async Task RunAllScrapersAsync()
        {
            foreach (var scraper in _scrapers)
            {
                await scraper.ScrapeAndSaveAsync();
            }
        }
    }
}
