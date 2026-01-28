using System.Collections.Generic;

namespace PortfolioService.Api.Endpoints;

public record StockDto(string Ticker, string BaseCurrency, int NumberOfShares);
public record PortfolioDto(string Id, IEnumerable<StockDto> Stocks);