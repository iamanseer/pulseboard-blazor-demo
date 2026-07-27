# PulseBoard — Blazor Server live dashboard

I built PulseBoard to show what I do when a client asks for a "live
dashboard" — a request that hides a real architecture decision: where the
data lives, who decides when to redraw, and how to avoid either a blank
screen or a full page reload on every update. It's a Blazor Server app
(.NET 8) tracking BTC, ETH, or SOL against USD from CoinGecko's public API,
in a trading-terminal-styled chart that updates every 45 seconds on its own.

The part I'd point a client to is the update pattern — it's the same shape I
reach for on any dashboard project. Each browser tab gets its own scoped
background service holding the selected asset and a rolling price history.
That service runs a timer loop independently of the UI and just raises a
change event when new data lands — it has no idea a chart exists. The page
component decides how to respond: on first load or a coin switch, it rebuilds
the chart from the full history; on every routine tick after that, it
appends just the one new point. That distinction — full rebuild vs.
incremental append — is tracked with a small generation counter, so the
chart, driven through a thin JS interop layer, only ever receives the data
it needs, instead of re-shipping the whole series on every tick.

That matters for client-facing dashboards for a practical reason: it's the
difference between a UI that feels alive and one that flickers under real
use. Blazor Server makes it easy to over-render — call `StateHasChanged`
and move on — but a chart with several stat tiles will visibly stutter if
every tick redraws everything. Separating "data changed" from "how much of
the UI needs to change" is the piece that doesn't show up in a five-minute
demo but decides whether the product still feels responsive months in.

The rest is deliberately plain: a typed API client that never leaks raw JSON
past the service layer, explicit loading and error states instead of a blank
screen, and a dark, amber-accented theme built to keep the chart the actual
focus of the page.

Live demo: http://pulse-board.runasp.net
Source: https://github.com/iamanseer/pulseboard-blazor-demo
