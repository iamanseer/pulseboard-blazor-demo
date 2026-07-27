using System.Text.Json.Serialization;

namespace PulseBoard.Services;

/// <summary>
/// Wire-format DTOs for the CoinGecko free public API. Kept separate from
/// PulseBoard.Models so the app's domain types don't leak API JSON shape.
/// </summary>
internal sealed class CoinMarketsDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("symbol")]
    public string Symbol { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("current_price")]
    public decimal CurrentPrice { get; set; }

    [JsonPropertyName("high_24h")]
    public decimal High24h { get; set; }

    [JsonPropertyName("low_24h")]
    public decimal Low24h { get; set; }

    [JsonPropertyName("price_change_percentage_24h")]
    public decimal? PriceChangePercentage24h { get; set; }

    [JsonPropertyName("last_updated")]
    public DateTimeOffset LastUpdated { get; set; }
}

internal sealed class MarketChartDto
{
    [JsonPropertyName("prices")]
    public List<List<decimal>> Prices { get; set; } = new();
}
