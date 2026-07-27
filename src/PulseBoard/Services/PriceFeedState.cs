using PulseBoard.Models;

namespace PulseBoard.Services;

/// <summary>
/// Holds the live-refreshing state for one dashboard session: the selected
/// asset, its rolling price history, and the background timer that keeps both
/// current with CoinGecko. Registered scoped so each Blazor Server circuit
/// (i.e. each browser tab) gets its own independent feed and asset selection.
///
/// The dashboard component subscribes to <see cref="OnChange"/> and calls
/// StateHasChanged — this is the "re-render on data change" half of Blazor's
/// model; the timer loop below is the "produce new data on a schedule" half.
/// </summary>
public sealed class PriceFeedState : IAsyncDisposable
{
    public const int HistoryWindowSize = 60;
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(45);

    private readonly ICoinGeckoClient _client;
    private readonly ILogger<PriceFeedState> _logger;
    private readonly List<PricePoint> _history = new();

    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;
    private int _isRefreshing;

    public PriceFeedState(ICoinGeckoClient client, ILogger<PriceFeedState> logger)
    {
        _client = client;
        _logger = logger;
    }

    public TrackedAsset SelectedAsset { get; private set; } = TrackedAsset.Bitcoin;
    public CoinSnapshot? Snapshot { get; private set; }
    public IReadOnlyList<PricePoint> History => _history;
    public bool IsLoading { get; private set; } = true;
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset? LastRefreshed { get; private set; }

    /// <summary>
    /// Increments every time <see cref="History"/> is fully replaced (initial
    /// load or asset switch), as opposed to a single point being appended by a
    /// timer tick. Lets the UI tell "rebuild the chart" apart from "append one
    /// point" without re-shipping the whole series on every refresh.
    /// </summary>
    public int AssetGeneration { get; private set; }

    /// <summary>Raised after every load/refresh/switch so the UI can re-render.</summary>
    public event Func<Task>? OnChange;

    public async Task InitializeAsync()
    {
        if (_loopTask is not null)
        {
            return;
        }

        await LoadAssetAsync(SelectedAsset);

        _loopCts = new CancellationTokenSource();
        _loopTask = RunRefreshLoopAsync(_loopCts.Token);
    }

    public async Task SwitchAssetAsync(TrackedAsset asset)
    {
        if (asset == SelectedAsset)
        {
            return;
        }

        SelectedAsset = asset;
        await LoadAssetAsync(asset);
    }

    public Task RefreshNowAsync() => LoadLatestSnapshotAsync(appendToHistory: true);

    private async Task RunRefreshLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(RefreshInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await LoadLatestSnapshotAsync(appendToHistory: true);
            }
        }
        catch (OperationCanceledException)
        {
            // Circuit torn down (tab closed / disconnected) — expected, not an error.
        }
    }

    private async Task LoadAssetAsync(TrackedAsset asset)
    {
        IsLoading = true;
        ErrorMessage = null;
        await NotifyChangedAsync();

        try
        {
            var historyTask = _client.GetPriceHistoryAsync(asset.Id, days: 1);
            var snapshotTask = _client.GetSnapshotAsync(asset.Id);
            await Task.WhenAll(historyTask, snapshotTask);

            _history.Clear();
            _history.AddRange(TrimToWindow(historyTask.Result));
            Snapshot = snapshotTask.Result;
            LastRefreshed = DateTimeOffset.UtcNow;
            ErrorMessage = null;
            AssetGeneration++;
        }
        catch (CoinGeckoApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
            await NotifyChangedAsync();
        }
    }

    private async Task LoadLatestSnapshotAsync(bool appendToHistory)
    {
        // Guards against overlapping refreshes if a manual refresh and the
        // timer tick land at the same time.
        if (Interlocked.Exchange(ref _isRefreshing, 1) == 1)
        {
            return;
        }

        try
        {
            var snapshot = await _client.GetSnapshotAsync(SelectedAsset.Id);
            Snapshot = snapshot;
            ErrorMessage = null;
            LastRefreshed = DateTimeOffset.UtcNow;

            if (appendToHistory)
            {
                _history.Add(new PricePoint(snapshot.LastUpdated, snapshot.CurrentPrice));
                if (_history.Count > HistoryWindowSize)
                {
                    _history.RemoveRange(0, _history.Count - HistoryWindowSize);
                }
            }
        }
        catch (CoinGeckoApiException ex)
        {
            _logger.LogWarning(ex, "Refresh failed for {AssetId}", SelectedAsset.Id);
            ErrorMessage = ex.Message;
        }
        finally
        {
            Interlocked.Exchange(ref _isRefreshing, 0);
            await NotifyChangedAsync();
        }
    }

    private static IEnumerable<PricePoint> TrimToWindow(IReadOnlyList<PricePoint> points) =>
        points.Count > HistoryWindowSize
            ? points.Skip(points.Count - HistoryWindowSize)
            : points;

    private async Task NotifyChangedAsync()
    {
        if (OnChange is { } handler)
        {
            await handler.Invoke();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_loopCts is not null)
        {
            await _loopCts.CancelAsync();
        }

        if (_loopTask is not null)
        {
            try
            {
                await _loopTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _loopCts?.Dispose();
    }
}
