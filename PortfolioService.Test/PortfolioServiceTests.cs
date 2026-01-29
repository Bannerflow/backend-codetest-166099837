using Moq;
using CodeTest.Infrastructure.Services;
using CodeTest.Core.Exceptions;
using CodeTest.Core.Interfaces;
using CodeTest.Core.Models;

namespace PortfolioService1.Test
{
    public class PortfolioServiceTests
    {
        private readonly Mock<IPortfolioRepository> _portfolioRepositoryMock;
        private readonly Mock<StockService.IStockService> _stockServiceMock;
        private readonly Mock<ICurrencyService> _currencyServiceMock;
        private readonly PortfolioService _sut; // System Under Test

        public PortfolioServiceTests()
        {
            _portfolioRepositoryMock = new Mock<IPortfolioRepository>();
            _stockServiceMock = new Mock<StockService.IStockService>();
            _currencyServiceMock = new Mock<ICurrencyService>();

            _sut = new PortfolioService(
                _portfolioRepositoryMock.Object,
                _stockServiceMock.Object,
                _currencyServiceMock.Object
            );
        }

        [Fact]
        public async Task GetPortfolioValue_ShouldThrowKeyNotFoundException_WhenPortfolioDoesNotExist()
        {
            // Arrange
            _portfolioRepositoryMock.Setup(x => x.GetPortfolio(It.IsAny<string>()))
                .ReturnsAsync((PortfolioData)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetPortfolioValue("non-existent-id", "USD"));
        }

        [Fact]
        public async Task GetPortfolioValue_ShouldCalculateCorrectly_WhenCurrencyIsSame()
        {
            // Arrange
            var portfolioId = "test-id";
            var currency = "USD";
            var portfolio = new PortfolioData
            {
                Id = portfolioId,
                Stocks = new List<StockData>
                {
                    new StockData { Ticker = "AAPL", BaseCurrency = "USD", NumberOfShares = 10 }
                }
            };

            _portfolioRepositoryMock.Setup(x => x.GetPortfolio(portfolioId))
                .ReturnsAsync(portfolio);

            // Mocking stock service
            _stockServiceMock.Setup(x => x.GetCurrentStockPrice("AAPL"))
                .ReturnsAsync((150m, "USD"));

            // Mocking currencies (unused in this path, but required by the method)
            _currencyServiceMock.Setup(x => x.GetExchangeRates())
                .ReturnsAsync(new QuoteData { Quotes = new Dictionary<string, decimal>() });

            // Act
            var result = await _sut.GetPortfolioValue(portfolioId, currency);

            // Assert
            // 10 shares * 150 price = 1500
            Assert.Equal(1500m, result);
        }

        [Fact]
        public async Task GetPortfolioValue_ShouldConvertCorrectly_FromNonUsdToUsd()
        {
            // Arrange
            // Stock in EUR, we want value in USD.
            // API returns rates relative to USD. E.g. USDEUR = 0.85 (1 USD = 0.85 EUR).
            // Formula in code: Price / Rate * Shares

            var portfolioId = "test-id";
            var portfolio = new PortfolioData
            {
                Id = portfolioId,
                Stocks = new List<StockData>
                {
                    new StockData { Ticker = "SAP", BaseCurrency = "EUR", NumberOfShares = 10 }
                }
            };
            _portfolioRepositoryMock.Setup(x => x.GetPortfolio(portfolioId)).ReturnsAsync(portfolio);
            _stockServiceMock.Setup(x => x.GetCurrentStockPrice("SAP")).ReturnsAsync((85m, "EUR")); // 85 EUR

            var quotes = new Dictionary<string, decimal> { { "USDEUR", 0.85m } };
            _currencyServiceMock.Setup(x => x.GetExchangeRates()).ReturnsAsync(new QuoteData { Quotes = quotes });

            // Act
            var result = await _sut.GetPortfolioValue(portfolioId, "USD");

            // Assert
            // 85 EUR / 0.85 (rate) = 100 USD per share.
            // 100 USD * 10 shares = 1000 USD.
            Assert.Equal(1000m, result);
        }

        [Fact]
        public async Task GetPortfolioValue_ShouldConvertCorrectly_CrossCurrency()
        {
            // Arrange
            // Stock in EUR, we want value in GBP.
            // Conversion goes through USD.
            // 1. EUR -> USD
            // 2. USD -> GBP

            var portfolioId = "test-id";
            var portfolio = new PortfolioData
            {
                Id = portfolioId,
                Stocks = new List<StockData>
                {
                    new StockData { Ticker = "SAP", BaseCurrency = "EUR", NumberOfShares = 1 }
                }
            };

            _portfolioRepositoryMock.Setup(x => x.GetPortfolio(portfolioId)).ReturnsAsync(portfolio);
            _stockServiceMock.Setup(x => x.GetCurrentStockPrice("SAP")).ReturnsAsync((100m, "EUR")); // 100 EUR

            var quotes = new Dictionary<string, decimal>
            {
                { "USDEUR", 0.5m }, // 1 USD = 0.5 EUR (so 1 EUR = 2 USD)
                { "USDGBP", 0.8m }  // 1 USD = 0.8 GBP
            };
            _currencyServiceMock.Setup(x => x.GetExchangeRates()).ReturnsAsync(new QuoteData { Quotes = quotes });

            // Act
            var result = await _sut.GetPortfolioValue(portfolioId, "GBP");

            // Assert
            // Step 1 (to USD): 100 EUR / 0.5 = 200 USD
            // Step 2 (to GBP): 200 USD * 0.8 = 160 GBP
            Assert.Equal(160m, result);
        }

        [Fact]
        public async Task GetPortfolioValue_ShouldThrowException_WhenExchangeRateIsMissing()
        {
            // Arrange
            var portfolioId = "test-id";
            var targetCurrency = "PLN";
            var portfolio = new PortfolioData
            {
                Id = portfolioId,
                Stocks = new List<StockData>
        {
            new StockData { Ticker = "MSFT", BaseCurrency = "USD", NumberOfShares = 10 }
        }
            };

            _portfolioRepositoryMock.Setup(x => x.GetPortfolio(portfolioId)).ReturnsAsync(portfolio);
            _stockServiceMock.Setup(x => x.GetCurrentStockPrice("MSFT")).ReturnsAsync((100m, "USD"));

            _currencyServiceMock.Setup(x => x.GetExchangeRates()).ReturnsAsync(new QuoteData { Quotes = new Dictionary<string, decimal>() });

            // Act & Assert
            await Assert.ThrowsAsync<CurrencyConversionException>(() => _sut.GetPortfolioValue(portfolioId, targetCurrency));
        }
    }

}


