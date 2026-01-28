using System.Collections.Generic;

namespace CodeTest.Core.Models
{
    public class PortfolioData
    {
        public string Id { get; set; }
        public float CurrentTotalValue { get; set; }
        public ICollection<StockData> Stocks { get; set; }
        public bool SoftDeleted { get; set; }
    }

    public class StockData
    {
        public string Ticker { get; set; }
        public string BaseCurrency { get; set; }
        public int NumberOfShares { get; set; }
    }

    public class QuoteData
    {
        public bool Success { get; set; }
        public string Terms { get; set; }
        public string Privacy { get; set; }
        public int Timestamp { get; set; }
        public string Source { get; set; }
        public Dictionary<string, decimal> Quotes { get; set; }
    }


}