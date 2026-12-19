# Performance scripts

Windows only. Run them from any folder with Python 3 and Windows PowerShell. Results go to
`%VAS_PERF_DIR%`, or `%TEMP%\vas-perf` when it is not set.

`audit.py`, `trace.py` and `searchopen.ps1` restart or open the switcher and send global key presses.
Do not type while they run.

| Script | What it does |
|---|---|
| `audit.py <tag> [--build]` | Measures every main path: startup, idle CPU, open latency, memory and handle growth, tab and row keys, scrolling, search open and typing. Saves `results-<tag>.json`. `--build` runs the tests and `windows/Build.ps1` first. |
| `compare.py [tag ...]` | Shows several `audit.py` runs side by side. |
| `trace.py <tag>` | Records a `dotnet-trace` CPU trace of 10 opens and prints the UI-thread hot spots. |
| `summ.py <prefix>` | Prints the hot spots of a saved `<prefix>.speedscope.json` trace. |
| `workload.ps1 -Mode <mode>` | The input driver that `audit.py` uses (`restart-normal`, `restart-trace`, `idle`, `open`, `growth`, `search`, `interact`). |
| `latency.ps1` | Open latency and idle CPU, used by `trace.py`. |
| `searchtype.ps1` | Types into and clears the search box, used by `audit.py`. |
| `searchopen.ps1` | Opens search 10 times, for the `perf` log lines. |

The app writes the `perf paint=…`, `perf show=…` and `perf poll=…` lines to
`%LOCALAPPDATA%\VerticalAppSwitcher\switcher.log` only when it starts with `VAS_PERF_TRACE=1`
(`SwitcherOverlay.PerfTrace`). `audit.py` sets this for its traced part.

## Performance budgets

Target budgets checked by `python scripts/perf/audit.py <tag> --check-budgets`:

| Metric | Budget |
|---|---:|
| `startup_ms` | <= 1500 ms |
| `idle_cpu_pct` | <= 1.0 % |
| `open_p95` | <= 150 ms |
| `growth_private_mb` (60 opens) | <= 25 MB |
| `growth_gdi` (60 opens) | <= 50 |
| `growth_handles` (60 opens) | <= 100 |
| `traced.paint.p95` | <= 16.7 ms |
| `traced.key_row.p95` | <= 30 ms |
| `traced.key_tab.p95` | <= 40 ms |
| `traced.search_filter.p95` | <= 15 ms |

Typical loop:


```text
python scripts/perf/audit.py before --build
# change the code
python scripts/perf/audit.py after --build
python scripts/perf/compare.py before after
```
