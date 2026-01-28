using System.Net.Http;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;

namespace CodeTest.Infrastructure.Services
{
  public interface ICurrencyService
  {
    Task<QuoteData> GetExchangeRates();
  }

  public class CurrencyService : ICurrencyService
  {
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _memoryCache;
    private readonly ExternalApiSettings _settings;
    private const string CacheKey = "CurrencyRates";

    public CurrencyService(IHttpClientFactory httpClientFactory, IMemoryCache memoryCache, ExternalApiSettings settings)
    {
      _httpClientFactory = httpClientFactory;
      _memoryCache = memoryCache;
      _settings = settings;
    }

    public async Task<QuoteData> GetExchangeRates()
    {
      return await _memoryCache.GetOrCreateAsync(CacheKey, async entry =>
      {
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);

        var client = _httpClientFactory.CreateClient();
        var url = $"{_settings.ApiUrl}live?access_key={_settings.ApiToken}";

        using var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return await response.Content.ReadFromJsonAsync<QuoteData>(options);
      });
    }
  }
}