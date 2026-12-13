"""Compare audit.py runs side by side.

Usage: python scripts/perf/compare.py [tag ...]
  With no tags, shows every results-<tag>.json in %VAS_PERF_DIR% (or %TEMP%\\vas-perf), oldest first.
"""
import glob
import json
import os
import sys

PERF = os.environ.get("VAS_PERF_DIR") or os.path.join(os.environ["TEMP"], "vas-perf")
if sys.argv[1:]:
    runs = sys.argv[1:]
else:
    files = sorted(glob.glob(os.path.join(PERF, "results-*.json")), key=os.path.getmtime)
    runs = [os.path.basename(f)[len("results-"):-len(".json")] for f in files]
if not runs:
    sys.exit(f"no results-*.json in {PERF}")
r = {t: json.load(open(os.path.join(PERF, f"results-{t}.json"))) for t in runs}
w = max(10, *(len(t) + 2 for t in runs))
print(f"{'metric':24s}" + "".join(f"{t:>{w}s}" for t in runs))
for k in ("startup_ms", "idle_cpu_pct", "open_p50", "open_p95", "open_cpu_ms_per_open", "growth_private_mb",
          "growth_gdi", "growth_handles"):
    print(f"{k:24s}" + "".join(f"{str(r[t].get(k)):>{w}s}" for t in runs))
for k in ("paint", "key_tab", "key_row", "key_search_open", "key_search_type", "search_filter", "show", "poll",
          "poll_capture"):
    f = lambda s: f"{s['p95']:.1f}" if s and s.get("n") else "-"  # noqa: E731
    print(f"{k + ' p95':24s}" + "".join(f"{f(r[t]['traced'].get(k)):>{w}s}" for t in runs))
