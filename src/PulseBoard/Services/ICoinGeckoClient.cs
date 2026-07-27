using PulseBoard.Models;

namespace PulseBoard.Services;

/// <summary>
/// Thin client over CoinGecko's free public API (no key required).
/// </summary>
public interface ICoinGeckoClient
{
    /// <summary>Current price + 24h stats for a single coin.</summary>
    Task<CoinSnapshot> GetSnapshotAsync(string coinId, CancellationToken cancellationToken = default);

    /// <summary>Historical price series for a coin over the given number of days.</summary>
    Task<IReadOnlyList<PricePoint>> GetPriceHistoryAsync(string coinId, int days, CancellationToken cancellationToken = default);
}
