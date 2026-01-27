using System.Threading.Tasks;
using CodeTest.Core.Models;

namespace CodeTest.Core.Interfaces
{
  public interface IPortfolioService
  {
    public Task<PortfolioData> GetPortfolio(string id);
    public Task<decimal> GetPortfolioValue(string id, string currency = "USD");

    public Task DeletePortfolio(string id);
  }
}