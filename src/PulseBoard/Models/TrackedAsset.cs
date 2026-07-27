namespace PulseBoard.Models;

/// <summary>
/// A crypto asset the dashboard can track, keyed by its CoinGecko API id.
/// </summary>
public sealed record TrackedAsset(string Id, string Symbol, string Name)
{
    public static readonly TrackedAsset Bitcoin = new("bitcoin", "BTC", "Bitcoin");
    public static readonly TrackedAsset Ethereum = new("ethereum", "ETH", "Ethereum");
    public static readonly TrackedAsset Solana = new("solana", "SOL", "Solana");

    public static readonly IReadOnlyList<TrackedAsset> All = new[] { Bitcoin, Ethereum, Solana };
}
