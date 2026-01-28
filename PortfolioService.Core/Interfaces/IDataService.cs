using System.Threading.Tasks;
using CodeTest.Core.Models;

namespace CodeTest.Core.Interfaces
{
  public interface IPortfolioRepository
  {
    public Task<PortfolioData> GetPortfolio(string id);

    public Task DeletePortfolio(string id);
  }
}