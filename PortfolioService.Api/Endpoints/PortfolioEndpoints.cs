using System.Linq;
using System.Threading.Tasks;
using CodeTest.Core.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using PortfolioService.Api.Endpoints;

public static class PortfolioEndpoints
{
  public static void MapPortfolioEndpoints(this WebApplication app)
  {
    var portfolioGroup = app.MapGroup("/api/portfolio");

    portfolioGroup.MapGet("/{id}", GetPortfolio);
    portfolioGroup.MapGet("/{id}/value", GetTotalPortfolioValue);
    portfolioGroup.MapDelete("/{id}", DeletePortfolio);
  }

  private static async Task<Results<Ok<PortfolioDto>, NotFound, BadRequest<string>>> GetPortfolio(string id, IPortfolioService portfolioService)
  {
    if (string.IsNullOrWhiteSpace(id))
    {
      return TypedResults.BadRequest("Portfolio ID cannot be empty.");
    }
    var portfolio = await portfolioService.GetPortfolio(id);

    if (portfolio is null) return TypedResults.NotFound();

    var response = new PortfolioDto(
        portfolio.Id,
        portfolio.Stocks.Select(s => new StockDto(s.Ticker, s.BaseCurrency, s.NumberOfShares))
    );

    return TypedResults.Ok(response);
  }

  private static async Task<Results<Ok<decimal>, BadRequest<string>>> GetTotalPortfolioValue(string id, string? currency, IPortfolioService portfolioService)
  {
    if (string.IsNullOrWhiteSpace(id))
    {
      return TypedResults.BadRequest("Portfolio ID cannot be empty.");
    }

    var targetCurrency = currency?.ToUpper() ?? "USD";
    if (targetCurrency.Length != 3)
    {
      return TypedResults.BadRequest("Currency must be a valid 3-letter ISO code.");
    }

    var totalAmount = await portfolioService.GetPortfolioValue(id, targetCurrency);
    return TypedResults.Ok(totalAmount);
  }

  private static async Task<Results<Ok, BadRequest<string>>> DeletePortfolio(string id, IPortfolioService portfolioService)
  {
    if (string.IsNullOrWhiteSpace(id))
    {
      return TypedResults.BadRequest("Portfolio ID cannot be empty.");
    }
    await portfolioService.DeletePortfolio(id);
    return TypedResults.Ok();
  }
}
