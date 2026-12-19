"""Per-path performance audit for Vertical App Switcher (Windows).

Usage: python scripts/perf/audit.py <tag> [--build]
  Restarts the developer app (bin/dev/win-x64/VerticalAppSwitcher.exe), drives every main path with
  synthetic keyboard and mouse input, prints the results, and saves results-<tag>.json. Compare runs
  with compare.py.
  --build first runs the UpdateChecksTests checks and windows/Build.ps1.
  Output folder: %VAS_PERF_DIR%, or %TEMP%\\vas-perf when it is not set.

Needs the opt-in app timing (VAS_PERF_TRACE=1, see SwitcherOverlay.PerfTrace).
The run sends global key presses for about two minutes; do not type while it runs.
"""
import argparse
import json
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
PERF = os.environ.get("VAS_PERF_DIR") or os.path.join(os.environ["TEMP"], "vas-perf")
LOG = os.path.join(os.environ["LOCALAPPDATA"], "VerticalAppSwitcher", "switcher.log")
OVERLAY = os.path.join(REPO, "windows", "src", "VerticalAppSwitcher", "UI", "SwitcherOverlay.cs")


def sh(args):
    r = subprocess.run(args, cwd=REPO, capture_output=True, text=True, encoding="utf-8", errors="replace")
    return r.returncode, (r.stdout or "") + (r.stderr or "")


def ps(script, *args):
    return sh(["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
               os.path.join(HERE, script), *args])


def workload(mode, **kw):
    args = ["-Mode", mode]
    for k, v in kw.items():
        args += ["-" + k, str(v)]
    rc, out = ps("workload.ps1", *args)
    vals = {}
    for line in out.splitlines():
        m = re.match(r"^(\w+)=(\S+)$", line.strip())
        if m:
            vals[m.group(1)] = m.group(2)
        elif line.strip():
            print("  [" + mode + "] " + line.strip())
    if rc != 0:
        print(f"  [{mode}] exit={rc}")
    return vals


def stats(values):
    v = sorted(values)
    if not v:
        return {"n": 0}
    pick = lambda q: v[min(len(v) - 1, max(0, -(-int(q * len(v) * 1000) // 1000) - 1))]  # noqa: E731
    return {"n": len(v), "p50": pick(0.5), "p95": pick(0.95), "max": v[-1]}


def parse(lines):
    """Groups the "perf ..." log lines that the app writes when VAS_PERF_TRACE=1."""
    groups = {k: [] for k in ("paint", "key_tab", "key_row", "key_search_open", "key_search_type",
                              "show", "show_catalog", "show_compose", "show_overlay", "poll", "poll_capture",
                              "search_filter")}
    keys = {"Left": "key_tab", "Right": "key_tab", "Up": "key_row", "Down": "key_row",
            "S": "key_search_open", "E": "key_search_type", "X": "key_search_type",
            "Back": "key_search_type", "SearchText": "key_search_type"}
    for line in lines:
        m = re.match(r"^\S+ perf (.*)$", line.strip())
        if not m:
            continue
        kv = dict(x.split("=", 1) for x in m.group(1).split() if "=" in x)
        if "paint" in kv:
            groups["paint"].append(float(kv["paint"]))
            cat = keys.get(kv.get("key"))
            if cat and kv.get("keyToPaint"):
                groups[cat].append(float(kv["keyToPaint"]))
        if "show" in kv and "catalog" in kv:
            for k in ("show", "catalog", "compose", "overlay"):
                groups["show" if k == "show" else "show_" + k].append(float(kv[k]))
        if "poll" in kv:
            groups["poll"].append(float(kv["poll"]))
        if "capture" in kv:
            groups["poll_capture"].append(float(kv["capture"]))
        if "search" in kv:
            groups["search_filter"].append(float(kv["search"]))
    return {k: stats(v) for k, v in groups.items()}


def build():
    rc, out = sh(["dotnet", "run", "--project", "windows/test/UpdateChecksTests/UpdateChecksTests.csproj", "--configuration", "Release"])
    print("tests: " + (out.strip().splitlines()[-1] if out.strip() else "") + f" exit={rc}")
    if rc != 0:
        print(out[-3000:])
        sys.exit(rc)
    rc, out = sh(["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "windows/Build.ps1"])
    print("build: " + " | ".join(l for l in out.splitlines() if "error" in l or "warning CS" in l or "Built " in l)
          + f" exit={rc}")
    if rc != 0:
        print(out[-3000:])
        sys.exit(rc)


BUDGETS = {
    "startup_ms": 1500.0,
    "startup_post_ms": 1500.0,
    "idle_cpu_pct": 1.0,
    "open_p95": 150.0,
    "growth_private_mb": 25.0,
    "growth_gdi": 50.0,
    "growth_handles": 100.0,
}

TRACED_P95_BUDGETS = {
    "paint": 16.7,
    "key_row": 30.0,
    "key_tab": 40.0,
    "search_filter": 15.0,
}


def check_budgets(results):
    failures = []
    for key, limit in BUDGETS.items():
        raw = results.get(key)
        if raw is None:
            failures.append(f"{key}=missing (expected <= {limit:.2f})")
            continue
        value = float(raw)
        if value > limit:
            failures.append(f"{key}={value:.2f} > {limit:.2f}")
    traced = results.get("traced")
    if not isinstance(traced, dict):
        failures.append("traced=missing")
        return failures
    for key, limit in TRACED_P95_BUDGETS.items():
        entry = traced.get(key)
        if not isinstance(entry, dict) or not entry.get("n"):
            failures.append(f"traced.{key}=empty (expected n > 0)")
            continue
        if float(entry["p95"]) > limit:
            failures.append(f"traced.{key}.p95={float(entry['p95']):.2f} > {limit:.2f}")
    return failures


def parse_args():
    parser = argparse.ArgumentParser(
        description="Run the per-path Windows performance audit for Vertical App Switcher.")
    parser.add_argument("tag", nargs="?", default="run", help="Tag for results-<tag>.json")
    parser.add_argument("--build", action="store_true",
                        help="Run UpdateChecksTests and windows/Build.ps1 before measuring")
    parser.add_argument("--check-budgets", action="store_true",
                        help="Exit non-zero if any documented performance budget is exceeded")
    return parser.parse_args()


def read_log_lines():
    if not os.path.exists(LOG):
        return []
    with open(LOG, encoding="utf-8", errors="replace") as handle:
        return handle.readlines()


def main():
    args = parse_args()
    tag = args.tag
    os.makedirs(PERF, exist_ok=True)
    with open(OVERLAY, encoding="utf-8") as handle:
        if "PerfTrace" not in handle.read():
            sys.exit("SwitcherOverlay.cs has no PerfTrace timing, so the traced results would be empty.")
    if args.build:
        build()

    results = {}
    results.update(workload("restart-normal"))
    results.update(workload("idle", Seconds=20))
    results.update(workload("open", Count=20))
    results.update(workload("growth", Count=60))
    offset = len(read_log_lines())
    results["startup_traced_ms"] = workload("restart-trace").get("startup_ms")
    workload("interact")
    results.update(workload("search"))
    ps("searchtype.ps1")
    traced = read_log_lines()[offset:]
    results["traced"] = parse(traced)
    results["startup_post_ms"] = workload("restart-normal").get("startup_ms")
    out = os.path.join(PERF, f"results-{tag}.json")
    with open(out, "w", encoding="utf-8") as handle:
        json.dump(results, handle, indent=1)

    print(f"\n===== {tag} ({out}) =====")
    for k in ("startup_ms", "idle_cpu_pct", "open_p50", "open_p95", "open_max", "open_cpu_ms_per_open",
              "growth_opens", "growth_private_mb", "growth_handles", "growth_gdi", "growth_user", "private_mb"):
        print(f"{k:24s} {results.get(k)}")
    for k, s in results["traced"].items():
        if s["n"]:
            print(f"{k:24s} n={s['n']:4d} p50={s['p50']:8.2f} p95={s['p95']:8.2f} max={s['max']:8.2f} ms")
        else:
            print(f"{k:24s} n=0")

    if args.check_budgets:
        failures = check_budgets(results)
        if failures:
            print("\nBUDGET FAILURES:")
            for item in failures:
                print("  - " + item)
            sys.exit(1)
        print("\nAll performance budgets passed.")


if __name__ == "__main__":
    main()
