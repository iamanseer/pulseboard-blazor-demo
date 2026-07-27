namespace PulseBoard.Services;

/// <summary>
/// Thrown when the CoinGecko API returns an error or unusable response, so the
/// dashboard can distinguish "no data yet" from "something went wrong".
/// </summary>
public sealed class CoinGeckoApiException : Exception
{
    public CoinGeckoApiException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
