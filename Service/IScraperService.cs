using System.Threading.Tasks;

namespace BankRateDashboard.Service
{
    /// <summary>
    /// Interface for all bank scrapers.
    /// Each scraper must implement this to scrape data and save to database.
    /// </summary>
    public interface IScraperService
    {
        /// <summary>
        /// Scrapes currency rates from the bank website and saves them to the database.
        /// </summary>
        Task ScrapeAndSaveAsync();
    }
}
