"""CPU trace of the switcher's open path (Windows).

Usage: python scripts/perf/trace.py <tag>
  Measures idle CPU (20 s) and open latency (15 opens) with latency.ps1, then records a 22 s dotnet-trace
  while it opens the switcher 10 more times, and prints the UI-thread hot spots with summ.py.
  Writes trace-<tag>.nettrace and trace-<tag>.speedscope.json to %VAS_PERF_DIR%, or %TEMP%\\vas-perf.
Needs a running app and dotnet-trace (dotnet tool install --global dotnet-trace).
The run sends global key presses; do not type while it runs.
"""
import argparse
import os
import shutil
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
PERF = os.environ.get("VAS_PERF_DIR") or os.path.join(os.environ["TEMP"], "vas-perf")
TRACE = shutil.which("dotnet-trace") or os.path.join(os.environ["USERPROFILE"], ".dotnet", "tools", "dotnet-trace.exe")


def latency(runs, idle=0):
    r = subprocess.run(["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
                        os.path.join(HERE, "latency.ps1"), "-Runs", str(runs), "-IdleSeconds", str(idle)],
                       capture_output=True, text=True, encoding="utf-8", errors="replace")
    return r.returncode, (r.stdout or "") + (r.stderr or "")


def app_pid():
    r = subprocess.run(["powershell.exe", "-NoProfile", "-Command",
                        "(Get-Process VerticalAppSwitcher -ErrorAction SilentlyContinue | Select-Object -First 1).Id"],
                       capture_output=True, text=True)
    return r.stdout.strip()


def main():
    parser = argparse.ArgumentParser(description="Collect a CPU trace of the switcher's open path (Windows).")
    parser.add_argument("tag", nargs="?", default="run", help="Tag for trace-<tag> output files")
    tag = parser.parse_args().tag
    if not os.path.exists(TRACE):
        sys.exit(f"dotnet-trace not found: {TRACE}")
    os.makedirs(PERF, exist_ok=True)
    rc, out = latency(15, 20)
    print(out.strip())
    if rc != 0:
        sys.exit(rc)
    pid = app_pid()
    if not pid:
        sys.exit("VerticalAppSwitcher process not found; start the app before tracing.")
    base = os.path.join(PERF, f"trace-{tag}")
    for ext in (".nettrace", ".speedscope.json"):
        if os.path.exists(base + ext):
            os.remove(base + ext)
    tp = subprocess.Popen([TRACE, "collect", "--process-id", pid, "--duration", "00:00:22",
                           "--format", "Speedscope", "-o", base + ".nettrace"],
                          stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    time.sleep(4)
    rc2, _ = latency(10)
    print(f"traced opens exit={rc2}  trace exit={tp.wait()}")
    sys.exit(subprocess.run([sys.executable, os.path.join(HERE, "summ.py"), base]).returncode)


if __name__ == "__main__":
    main()
