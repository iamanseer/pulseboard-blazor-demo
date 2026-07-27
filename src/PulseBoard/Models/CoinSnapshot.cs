namespace PulseBoard.Models;

/// <summary>
/// Current market snapshot for a tracked coin, as returned by CoinGecko's
/// /coins/markets endpoint.
/// </summary>
public sealed record CoinSnapshot(
    string Id,
    string Symbol,
    string Name,
    decimal CurrentPrice,
    decimal PriceChangePercentage24h,
    decimal High24h,
    decimal Low24h,
    DateTimeOffset LastUpdated);
