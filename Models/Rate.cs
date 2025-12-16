using System;

namespace BankRateDashboard.Models
{
    public class Rate
    {
        public int Id { get; set; }
        public string BankName { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty; // e.g. "USD"
        public decimal BuyRate { get; set; }
        public decimal SellRate { get; set; }
        public DateTime DateScraped { get; set; }
    }
}
