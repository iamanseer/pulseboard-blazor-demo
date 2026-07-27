using System.Net.Http.Json;
using PulseBoard.Models;

namespace PulseBoard.Services;

/// <summary>
/// HttpClient-backed implementation of <see cref="ICoinGeckoClient"/> talking to
/// api.coingecko.com's free public tier (no API key required, rate-limited).
/// </summary>
public sealed class CoinGeckoClient : ICoinGeckoClient
{
    private readonly HttpClient _http;
    private readonly ILogger<CoinGeckoClient> _logger;

    public CoinGeckoClient(HttpClient http, ILogger<CoinGeckoClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<CoinSnapshot> GetSnapshotAsync(string coinId, CancellationToken cancellationToken = default)
    {
        var url = $"coins/markets?vs_currency=usd&ids={coinId}";
        try
        {
            var results = await _http.GetFromJsonAsync<List<CoinMarketsDto>>(url, cancellationToken);
            var dto = results?.FirstOrDefault()
                ?? throw new CoinGeckoApiException($"CoinGecko returned no market data for '{coinId}'.");

            return new CoinSnapshot(
                dto.Id,
                dto.Symbol.ToUpperInvariant(),
                dto.Name,
                dto.CurrentPrice,
                dto.PriceChangePercentage24h ?? 0m,
                dto.High24h,
                dto.Low24h,
                dto.LastUpdated);
        }
        catch (CoinGeckoApiException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Failed to fetch CoinGecko snapshot for {CoinId}", coinId);
            throw new CoinGeckoApiException($"Couldn't reach CoinGecko for '{coinId}': {ex.Message}", ex);
        }
    }

    public async Task<IReadOnlyList<PricePoint>> GetPriceHistoryAsync(string coinId, int days, CancellationToken cancellationToken = default)
    {
        var url = $"coins/{coinId}/market_chart?vs_currency=usd&days={days}";
        try
        {
            var dto = await _http.GetFromJsonAsync<MarketChartDto>(url, cancellationToken)
                ?? throw new CoinGeckoApiException($"CoinGecko returned no price history for '{coinId}'.");

            return dto.Prices
                .Where(p => p.Count == 2)
                .Select(p => new PricePoint(DateTimeOffset.FromUnixTimeMilliseconds((long)p[0]), p[1]))
                .ToList();
        }
        catch (CoinGeckoApiException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or NotSupportedException)
        {
            _logger.LogWarning(ex, "Failed to fetch CoinGecko price history for {CoinId}", coinId);
            throw new CoinGeckoApiException($"Couldn't reach CoinGecko for '{coinId}' history: {ex.Message}", ex);
        }
    }
}
