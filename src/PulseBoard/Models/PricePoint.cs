namespace PulseBoard.Models;

/// <summary>
/// A single (timestamp, price) sample used to plot the live chart.
/// </summary>
public sealed record PricePoint(DateTimeOffset Timestamp, decimal Price);
