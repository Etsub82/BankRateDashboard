using System;
using System.Collections.Generic;

namespace BankRateDashboard.Models
{
    public class DashboardViewModel
    {
        public List<Rate> Rates { get; set; } = new();
        public DateTime LatestDate { get; set; }
        public string? SelectedCurrency { get; set; }
        public List<string> AvailableCurrencies { get; set; } = new();

        // currency -> (bankName, rate)
        public Dictionary<string, (string BankName, decimal Rate)> BestBuyRates { get; set; } = new();
        public Dictionary<string, (string BankName, decimal Rate)> BestSellRates { get; set; } = new();
    }
}
