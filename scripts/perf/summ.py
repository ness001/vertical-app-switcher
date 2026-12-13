import json, sys, glob, collections
path = (glob.glob(sys.argv[1] + "*.speedscope.json") or [None])[0]
if not path: print("no speedscope file"); sys.exit(2)
d = json.load(open(path, encoding="utf-8"))
names = [f["name"] for f in d["shared"]["frames"]]
incl = collections.Counter(); excl = collections.Counter(); total = 0.0; ui = None
for p in d["profiles"]:
    if p.get("type") == "evented":
        stack, last, inc_p, exc_p = [], None, collections.Counter(), collections.Counter()
        for ev in p["events"]:
            t = ev["at"]
            if stack and last is not None:
                dt = t - last
                exc_p[stack[-1]] += dt
                for f in set(stack): inc_p[f] += dt
            last = t
            if ev["type"] == "O": stack.append(ev["frame"])
            elif stack: stack.pop()
    else:
        inc_p, exc_p = collections.Counter(), collections.Counter()
        for s, w in zip(p["samples"], p["weights"]):
            if s: exc_p[s[-1]] += w
            for f in set(s): inc_p[f] += w
    busy = sum(exc_p.values())
    # The UI thread is the one that runs the overlay code.
    if any("SwitcherApplicationContext.ShowSwitcher" in names[f] for f in inc_p):
        ui = (p.get("name"), busy, inc_p, exc_p)
    total += busy
if not ui: print("UI thread with ShowSwitcher not found"); sys.exit(3)
name, busy, inc_p, exc_p = ui
print(f"UI thread: {name}  busy={busy:.0f} {d['profiles'][0].get('unit','')}")
show = lambda f: next((names[k] for k in f if True), "")
root = max((v for k, v in inc_p.items() if "ShowSwitcher" in names[k]), default=0)
print(f"ShowSwitcher inclusive={root:.0f}")
print("\n-- top inclusive (app, Process, Icon, Registry, Win32) --")
keys = ("VerticalAppSwitcher", "System.Diagnostics.Process", "Icon", "Registry", "EnumWindows", "Graphics", "Interop")
for k, v in inc_p.most_common(400):
    n = names[k]
    if any(x in n for x in keys):
        print(f"{v:9.0f}  {100*v/max(root,1):5.1f}%  {n[:150]}")
        keys_shown = True
print("\n-- top exclusive --")
for k, v in exc_p.most_common(15):
    print(f"{v:9.0f}  {names[k][:150]}")
