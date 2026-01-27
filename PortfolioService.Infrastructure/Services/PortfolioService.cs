using CodeTest.Core.Exceptions;
using System.Collections.Generic;

namespace CodeTest.Infrastructure.Services
{

  public class PortfolioService : IPortfolioService
  {
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly StockService.IStockService _stockService;
    private readonly ICurrencyService _currencyService;

    public PortfolioService(IPortfolioRepository portfolioRepository, StockService.IStockService stockService, ICurrencyService currencyService)
    {
      _portfolioRepository = portfolioRepository;
      _stockService = stockService;
      _currencyService = currencyService;
    }

    public async Task DeletePortfolio(string id)
    {
      await _portfolioRepository.DeletePortfolio(id);
    }

    public async Task<PortfolioData> GetPortfolio(string id)
    {
      return await _portfolioRepository.GetPortfolio(id);
    }

    public async Task<decimal> GetPortfolioValue(string id, string currency)
    {
      var portfolio = await _portfolioRepository.GetPortfolio(id);
      if (portfolio == null)
      {
        throw new KeyNotFoundException($"Portfolio with ID {id} not found.");
      }

      var totalAmount = 0m;
      var data = await _currencyService.GetExchangeRates();

      var tasks = portfolio.Stocks.Select(async stock =>
      {
        var priceInfo = await _stockService.GetCurrentStockPrice(stock.Ticker);
        return new { Stock = stock, Price = priceInfo.Price };
      });

      var stockResults = await Task.WhenAll(tasks);

      foreach (var item in stockResults)
      {
        var stock = item.Stock;
        var stockPrice = item.Price;

        // Calculate value in USD (intermediate currency)
        decimal valueInUsd;
        if (stock.BaseCurrency == "USD")
        {
          valueInUsd = stockPrice * stock.NumberOfShares;
        }
        else
        {
          // Validate rate retrieval
          var pair = "USD" + stock.BaseCurrency;
          if (!data.Quotes.TryGetValue(pair, out var rateToUsd) || rateToUsd == 0)
          {
            throw new CurrencyConversionException($"Missing or invalid exchange rate for {pair}");
          }
          valueInUsd = (stockPrice / rateToUsd) * stock.NumberOfShares;
        }

        // Convert from USD to target currency
        if (currency == "USD")
          totalAmount += valueInUsd;
        else if (data.Quotes.TryGetValue("USD" + currency, out var targetRate) && targetRate != 0)
          totalAmount += valueInUsd * targetRate;
        else
          throw new CurrencyConversionException($"Missing or invalid exchange rate for USD{currency}");
      }

      return Math.Round(totalAmount, 2);
    }
  }
}