// Thin interop wrapper around Chart.js. Blazor Server calls these three
// functions via IJSRuntime; all chart state (the Chart.js instance itself)
// lives here in JS, keyed by canvas element id, so .NET never has to ship the
// full dataset back and forth on every tick — only the new point.
window.pulseboardChart = (function () {
    const charts = {};

    const AMBER = "#F5A623";
    const AMBER_FILL = "rgba(245, 166, 35, 0.12)";
    const BLUE = "#4C9AFF";
    const GRID = "rgba(230, 230, 230, 0.08)";
    const TEXT_MUTED = "#8B949E";

    function build(canvasId, labels, prices, avgPrice, currencyLabel) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) {
            return;
        }

        const datasets = [
            {
                label: currencyLabel,
                data: prices,
                borderColor: AMBER,
                backgroundColor: AMBER_FILL,
                borderWidth: 2,
                pointRadius: 0,
                pointHoverRadius: 4,
                pointHoverBackgroundColor: AMBER,
                tension: 0.25,
                fill: true,
                order: 1
            }
        ];

        if (avgPrice !== null && avgPrice !== undefined) {
            datasets.push({
                label: "24h avg",
                data: new Array(labels.length).fill(avgPrice),
                borderColor: BLUE,
                borderWidth: 1.5,
                borderDash: [6, 4],
                pointRadius: 0,
                fill: false,
                order: 0
            });
        }

        const config = {
            type: "line",
            data: { labels, datasets },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                animation: { duration: 200 },
                interaction: { mode: "index", intersect: false },
                scales: {
                    x: {
                        grid: { color: GRID },
                        ticks: { color: TEXT_MUTED, maxRotation: 0, autoSkip: true, maxTicksLimit: 8, font: { family: "JetBrains Mono", size: 11 } }
                    },
                    y: {
                        grid: { color: GRID },
                        ticks: { color: TEXT_MUTED, font: { family: "JetBrains Mono", size: 11 } }
                    }
                },
                plugins: {
                    legend: {
                        labels: { color: TEXT_MUTED, boxWidth: 12, font: { family: "Inter", size: 12 } }
                    },
                    tooltip: {
                        backgroundColor: "#161B22",
                        borderColor: "rgba(230,230,230,0.15)",
                        borderWidth: 1,
                        titleColor: "#E6E6E6",
                        bodyColor: "#E6E6E6",
                        titleFont: { family: "Inter" },
                        bodyFont: { family: "JetBrains Mono" }
                    }
                }
            }
        };

        if (charts[canvasId]) {
            charts[canvasId].destroy();
        }
        charts[canvasId] = new Chart(canvas, config);
    }

    function append(canvasId, label, price, maxPoints) {
        const chart = charts[canvasId];
        if (!chart) {
            return;
        }

        chart.data.labels.push(label);
        chart.data.datasets[0].data.push(price);

        if (chart.data.datasets.length > 1) {
            // Keep the flat "24h avg" reference line the same length as the live series.
            chart.data.datasets[1].data.push(chart.data.datasets[1].data.at(-1));
        }

        while (chart.data.labels.length > maxPoints) {
            chart.data.labels.shift();
            chart.data.datasets.forEach(ds => ds.data.shift());
        }

        chart.update("none");
    }

    return { build, append };
})();
