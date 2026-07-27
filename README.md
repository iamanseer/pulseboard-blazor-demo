# PulseBoard

A small live-updating crypto dashboard built with **Blazor Server (.NET 8)**. It
tracks BTC, ETH, or SOL against USD, pulls live data from CoinGecko's free
public API, and re-renders on a timer — no page reloads, no polling from the
browser.

![PulseBoard dashboard](docs/screenshot.png)

## What it does

- Live line chart of the tracked coin's price over the last 24h, with a
  dashed reference line for the 24h average.
- Summary card row: current price, 24h % change, 24h high, 24h low.
- A settings panel to switch which coin is tracked (BTC / ETH / SOL) — each
  switch reloads that coin's own 24h history and resets the chart.
- The chart keeps updating on its own: every 45 seconds the dashboard fetches
  a fresh price and appends a single point to the live series, without a full
  page refresh or re-fetching the whole history.
- Explicit loading and error states — a spinner while the first fetch is in
  flight, and a dismissible retry banner if CoinGecko is unreachable, instead
  of a blank screen.

## Tech stack

- **.NET 8 / Blazor Server** (`dotnet new blazor -int Server -ai`), interactive
  render mode with static prerendering disabled — this app has no need for
  prerendered HTML, and disabling it avoids double-fetching the API on first
  load (see below).
- **CoinGecko public API** (`/coins/markets`, `/coins/{id}/market_chart`) — no
  API key required.
- **Chart.js 4**, vendored locally under `wwwroot/lib/chartjs` (no CDN
  dependency), driven through a small hand-written JS interop layer
  (`wwwroot/js/chart-interop.js`) rather than a NuGet wrapper package — it's
  ~100 lines and keeps the interop surface (`build`, `append`) explicit.
- Plain C#, no state-management library — Blazor Server's own component
  lifecycle plus a scoped service is enough for this app's scope.

## Architecture / clean separation

```
Services/
  ICoinGeckoClient.cs / CoinGeckoClient.cs   — HTTP client for the CoinGecko API
  CoinGeckoDtos.cs                            — wire-format JSON DTOs (private to the client)
  CoinGeckoApiException.cs                    — typed error the UI can catch and show
  PriceFeedState.cs                           — per-circuit state: selected asset,
                                                 rolling history, refresh timer

Models/
  TrackedAsset.cs, CoinSnapshot.cs, PricePoint.cs   — app-facing domain types

Components/
  Pages/Home.razor            — the dashboard page; owns the render/append decision
  Dashboard/PriceChart.razor  — canvas + JS interop wrapper (build/append)
  Dashboard/SummaryCards.razor
  Dashboard/SettingsPanel.razor
```

The API client never leaks CoinGecko's JSON shape past `Services/` — the rest
of the app only sees `CoinSnapshot` / `PricePoint`. The chart component never
talks to the API directly — it only knows how to render a series it's handed.

## How the live-refresh works

This is the part worth reading if you're evaluating the Blazor pattern:

1. **`PriceFeedState`** is registered `Scoped`, so every browser tab (every
   Blazor circuit) gets its own independent feed and its own selected coin —
   two people looking at PulseBoard can track different coins without
   stepping on each other.
2. On `InitializeAsync()`, it loads the selected coin's 24h history, then
   starts a `PeriodicTimer` loop on a **background task**, ticking every 45
   seconds. Each tick fetches one fresh snapshot and appends it to an
   in-memory rolling window (capped at 60 points).
3. The service never touches the UI directly. It raises a plain
   `event Func<Task>? OnChange` after every load, tick, or switch.
4. `Home.razor` subscribes to `OnChange` and calls `StateHasChanged` — that's
   the entire "tell Blazor to re-render" step. Because the timer callback
   runs on a thread-pool thread outside the circuit's synchronization
   context, the handler goes through `InvokeAsync` so it's marshalled back
   onto the circuit correctly.
5. Redrawing the whole chart on every 45-second tick would mean re-shipping
   the full series over the SignalR connection each time. Instead, `Home.razor`
   tracks a small `AssetGeneration` counter exposed by `PriceFeedState` — it
   only increments on a full reload (initial load or coin switch). In
   `OnAfterRenderAsync`, the page compares its last-rendered generation
   against the current one: same generation → call the JS interop `append`
   function with just the one new point; different generation → call `build`
   with the full series. Chart.js itself only holds the last 60 points either
   way, shifting old ones off as new ones arrive.

This is the general shape worth reusing on other dashboard-style client work:
**a scoped background producer + a change event + a generation counter to
distinguish "redraw everything" from "append one thing."** It scales down to
a single metric like this one, and scales up to multi-panel dashboards
without changing the pattern.

## Running it locally

Requires the **.NET 8 SDK**.

```bash
git clone https://github.com/iamanseer/pulseboard-blazor-demo.git
cd pulseboard-blazor-demo/src/PulseBoard
dotnet run
```

Then open the URL printed in the console (typically `http://localhost:5000`
or similar). No API keys, config, or database needed — CoinGecko's free tier
requires none.

> **Note:** run in `Development` (the default for `dotnet run` with a
> launch profile) so ASP.NET Core's static web assets are served from
> source; running a `Release`/`Production` build directly serves static
> files from the publish output instead, which is what happens in
> production deployments.

### Configuration

None required. The refresh interval (45s) and history window (60 points) are
constants in `Services/PriceFeedState.cs` if you want to tune them — CoinGecko's
free tier is rate-limited, so keep the interval at 30s or slower per tracked
circuit.

## Live demo

Deployed on MonsterASP.NET: http://pulse-board.runasp.net
