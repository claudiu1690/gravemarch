"""Render docs/plan/plan.json into docs/plan/index.html (the owner's Early Access tracker page).
Usage: python Tools/plan_page.py   (then republish docs/plan/index.html to the artifact)"""
import html, json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "docs", "plan", "plan.json")
OUT = os.path.join(ROOT, "docs", "plan", "index.html")
d = json.load(open(SRC, encoding="utf-8"))
e = html.escape

LABEL = {"done": "Done", "doing": "In progress", "next": "Next up", "todo": "Not started", "blocked": "Waiting on you"}
MARK = {"done": "&#10003;", "doing": "&#9679;", "todo": "", "blocked": "!"}

items = [i for s in d["steps"] for i in s["items"]]
done = sum(1 for st, _ in items if st == "done")
doing = sum(1 for st, _ in items if st == "doing")
pct = round(100 * done / len(items))
steps_done = sum(1 for s in d["steps"] if s["status"] == "done")
open_dec = [x for x in d["decisions"] if x[2] == "open"]
cur = next((s for s in d["steps"] if s["status"] in ("doing", "next")), None)

strip = "".join(
    f'<a class="pip {s["status"]}" href="#step-{s["n"]}" title="{e(s["name"])}: {LABEL[s["status"]]}"><span>{s["n"]}</span></a>'
    for s in d["steps"])

cards = []
for s in d["steps"]:
    n_done = sum(1 for st, _ in s["items"] if st == "done")
    lis = "".join(f'<li class="it {st}"><span class="box">{MARK.get(st, "")}</span><span>{e(t)}</span></li>' for st, t in s["items"])
    cards.append(f'''<section class="card {s["status"]}" id="step-{s["n"]}">
  <header><span class="num">{s["n"]}</span><h2>{e(s["name"])}</h2><span class="chip {s["status"]}">{LABEL[s["status"]]}</span></header>
  <p class="goal"><b>Done when:</b> {e(s["goal"])} <span class="count">{n_done}/{len(s["items"])}</span></p>
  <ul>{lis}</ul>
</section>''')

ASSET_LABEL = {"have": "We have it", "missing": "Need to buy", "optional": "Optional"}
asset_rows = "".join(
    f'<tr class="{st}"><td><span class="chip {"done" if st == "have" else ("blocked" if st == "missing" else "todo")}">{ASSET_LABEL[st]}</span></td><td><b>{e(what)}</b></td><td>{e(det)}</td></tr>'
    for st, what, det in d.get("assets", []))
removed = "".join(f"<li>{e(r)}</li>" for r in d.get("removed", []))

sc = d.get("scope")
def _sl(rows, empty):
    return "".join(f'<li><b>{e(a)}</b> {e(t)}</li>' for a, t in rows) or f'<li class="muted">{e(empty)}</li>'
EA_LABEL = {"done": "Done", "doing": "Now", "next": "Next", "todo": "Not started"}
ea_cards = []
ea_steps = sc.get("steps", []) if sc else []
for s in ea_steps:
    rows = [x for x in sc["ship"] if x[0].split(".")[0].strip() == str(s["n"])]
    sts = [sc.get("item_state", {}).get(t[:40], "done" if s["state"] == "done" else "todo") for _, t in rows]
    lis = "".join(f'<li class="it {st}"><span class="box">{MARK.get(st, "")}</span><span>{e(t)}</span></li>' for st, (_, t) in zip(sts, rows))
    nd = sum(1 for st in sts if st == "done")
    cls = "doing" if s["state"] == "doing" else s["state"]
    ea_cards.append(f'''<section class="card {cls}" id="ea-{s["n"]}">
  <header><span class="num">{s["n"]}</span><h2>{e(s["name"])}</h2><span class="chip {cls}">Priority {s["n"]} · {EA_LABEL[s["state"]]}</span></header>
  <p class="goal"><b>Done when:</b> {e(s["goal"])} <span class="count">{nd}/{len(rows)}</span></p>
  <ul>{lis}</ul>
</section>''')
ea_strip = "".join(f'<a class="pip {s["state"]}" href="#ea-{s["n"]}" title="{e(s["name"])}: {EA_LABEL[s["state"]]}"><span>{s["n"]}. {e(s["name"])}</span></a>' for s in ea_steps)
ea_cur = next((s for s in ea_steps if s["state"] in ("doing", "next")), None)
ea_done = sum(1 for s in ea_steps if s["state"] == "done")
scope_html = "" if not sc else f'''<nav class="strip ea" aria-label="Early Access steps">{ea_strip}</nav>
<h3 class="sec">Early Access steps, in priority order</h3>
<p class="goal">{e(sc["note"])}</p>
{"".join(ea_cards)}
<div class="scope">
<section class="card"><header><h2>After launch</h2></header><ul class="sl">{_sl(sc["later"], "")}</ul></section>
<section class="card"><header><h2>Noticed, to sort</h2></header><ul class="sl">{_sl([("", x) for x in sc["inbox"]], "Empty: send the lead what you noticed")}</ul></section>
</div>'''

dec_rows = "".join(
    f'<tr class="{st}"><td class="tn">{e(w)}</td><td>{e(t)}</td><td><span class="chip {"blocked" if st == "open" else "done"}">{"Open" if st == "open" else "Decided"}</span></td></tr>'
    for w, t, st in sorted(d["decisions"], key=lambda x: (x[2] != "open",)))

page = f'''<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Gravemarch Early Access Plan</title>
<link rel="preconnect" href="https://fonts.googleapis.com"><link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
<link href="https://fonts.googleapis.com/css2?family=Pirata+One&family=Alegreya+Sans:wght@400;500;700&display=swap" rel="stylesheet">
<style>
:root {{
  /* Gravemarch's own world: indigo banner cloth, bone text, ember-gold metal, crimson for what needs you. One dark theme by choice. */
  --bg:#141020; --panel:#1e1830; --line:#342a4d; --ink:#ece3d0; --muted:#a99cbc;
  --gold:#e3a548; --crimson:#c63d48; --good:#6fbf8e; --todo:#5d5274;
  --display:"Pirata One", "UnifrakturCook", Georgia, serif; --body:"Alegreya Sans", "Segoe UI", system-ui, sans-serif;
  color-scheme: dark;
}}
* {{ box-sizing:border-box; }}
html,body {{ margin:0; background:var(--bg); color:var(--ink); font-family:var(--body); font-size:17px; line-height:1.45; }}
a {{ color:inherit; }}
.wrap {{ max-width:980px; margin:0 auto; padding:28px max(16px,3vw) 60px; display:grid; gap:22px; }}
h1 {{ font-family:var(--display); font-weight:400; font-size:clamp(2rem,5vw,3rem); margin:0; letter-spacing:.01em; text-wrap:balance; color:var(--gold); }}
.sub {{ color:var(--muted); margin:2px 0 0; }}
.now {{ background:var(--panel); border-left:4px solid var(--crimson); padding:12px 16px; border-radius:6px; }}
.now b {{ color:var(--crimson); text-transform:uppercase; font-size:.78rem; letter-spacing:.08em; display:block; }}
.stats {{ display:grid; grid-template-columns:repeat(auto-fit,minmax(170px,1fr)); gap:12px; }}
.stat {{ background:var(--panel); border:1px solid var(--line); border-radius:8px; padding:12px 14px; }}
.stat .v {{ font-size:1.7rem; font-weight:700; font-variant-numeric:tabular-nums; }}
.stat .k {{ color:var(--muted); font-size:.85rem; }}
.bar {{ height:10px; background:var(--line); border-radius:6px; overflow:hidden; margin-top:8px; }}
.bar i {{ display:block; height:100%; width:{pct}%; background:linear-gradient(90deg,var(--good),var(--gold)); }}
.strip {{ display:flex; flex-wrap:wrap; gap:6px; }}
.pip {{ flex:1 1 52px; min-width:44px; text-align:center; text-decoration:none; padding:8px 0; border-radius:6px; font-weight:700; font-variant-numeric:tabular-nums; border:1px solid var(--line); background:var(--panel); color:var(--muted); }}
.pip.done {{ background:color-mix(in srgb,var(--good) 28%,var(--panel)); color:var(--ink); border-color:var(--good); }}
.pip.doing,.pip.next {{ background:color-mix(in srgb,var(--crimson) 30%,var(--panel)); color:var(--ink); border-color:var(--crimson); }}
.pip:focus-visible,.pip:hover {{ outline:2px solid var(--gold); outline-offset:1px; }}
h3.sec {{ font-family:var(--display); font-weight:400; font-size:1.7rem; margin:10px 0 0; color:var(--gold); }}
.card {{ background:var(--panel); border:1px solid var(--line); border-left:5px solid var(--todo); border-radius:8px; padding:14px 18px; }}
.card.done {{ border-left-color:var(--good); }} .card.next,.card.doing {{ border-left-color:var(--crimson); }}
.card header {{ display:flex; align-items:center; gap:12px; flex-wrap:wrap; }}
.num {{ font-family:var(--display); font-size:1.8rem; color:var(--gold); min-width:1.4em; }}
.card h2 {{ margin:0; font-size:1.2rem; flex:1; text-wrap:balance; }}
.chip {{ font-size:.75rem; font-weight:700; text-transform:uppercase; letter-spacing:.07em; padding:3px 9px; border-radius:20px; white-space:nowrap; background:var(--line); color:var(--muted); }}
.chip.done {{ background:color-mix(in srgb,var(--good) 25%,transparent); color:var(--good); }}
.chip.next,.chip.doing,.chip.blocked {{ background:color-mix(in srgb,var(--crimson) 25%,transparent); color:#f08a91; }}
.goal {{ margin:8px 0 6px; color:var(--muted); }} .goal b {{ color:var(--ink); font-weight:500; }}
.count {{ float:right; font-variant-numeric:tabular-nums; }}
ul {{ list-style:none; margin:0; padding:0; display:grid; gap:5px; }}
.it {{ display:flex; gap:10px; align-items:flex-start; }}
.box {{ flex:0 0 20px; height:20px; border-radius:4px; border:1.5px solid var(--todo); display:grid; place-items:center; font-size:.8rem; margin-top:2px; }}
.it.done .box {{ border-color:var(--good); background:var(--good); color:var(--bg); font-weight:700; }}
.it.done span:last-child {{ color:var(--muted); }}
.it.doing .box {{ border-color:var(--gold); color:var(--gold); }}
.it.blocked .box {{ border-color:var(--crimson); color:var(--crimson); }}
.tablewrap {{ overflow-x:auto; }}
table {{ width:100%; border-collapse:collapse; background:var(--panel); border-radius:8px; overflow:hidden; }}
th,td {{ text-align:left; padding:9px 12px; border-bottom:1px solid var(--line); vertical-align:top; }}
th {{ color:var(--muted); font-weight:500; font-size:.85rem; }}
td.tn {{ font-variant-numeric:tabular-nums; color:var(--gold); white-space:nowrap; }}
tr.decided td {{ color:var(--muted); }}
footer {{ color:var(--muted); font-size:.85rem; }}
.removed {{ list-style:disc; padding-left:22px; color:var(--muted); }} .removed li {{ text-decoration:line-through; text-decoration-color:color-mix(in srgb,var(--muted) 60%,transparent); }}
tr.missing b {{ color:#f08a91; }}
.scope {{ display:grid; grid-template-columns:repeat(auto-fit,minmax(280px,1fr)); gap:14px; }}
.sl {{ list-style:none; padding:0 16px 14px; margin:0; }} .sl li {{ padding:6px 0; border-top:1px solid var(--line); }} .sl li:first-child {{ border-top:0; }}
details.hist {{ display:grid; gap:12px; }} details.hist summary {{ cursor:pointer; color:var(--muted); font-size:1.05rem; padding:6px 0; }} details.hist[open] > * + * {{ margin-top:12px; }}
.strip.ea .pip {{ flex:1 1 110px; font-weight:500; font-size:.9rem; padding:8px 6px; }}
.pip.todo {{ }}
.sl b {{ color:var(--gold); margin-right:6px; }} .muted {{ color:var(--muted); }}
@media (max-width:420px) {{ html,body {{ font-size:16px; }} .count {{ float:none; display:block; }} }}
@media (prefers-reduced-motion:reduce) {{ * {{ transition:none !important; }} }}
</style></head>
<body><main class="wrap">
<div><h1>Gravemarch: road to Early Access</h1>
<p class="sub">Updated {e(d["updated"])} · {len(ea_steps)} steps in priority order · design: docs/BUILD_DESIGN.md</p></div>
<div class="now"><b>Right now</b>{e(d["now"])}</div>
<div class="stats">
  <div class="stat"><div class="v">{e(str(ea_cur["n"]) + ". " + ea_cur["name"]) if ea_cur else "None"}</div><div class="k">current step</div></div>
  <div class="stat"><div class="v">{ea_done} / {len(ea_steps)}</div><div class="k">Early Access steps finished</div></div>
  <div class="stat"><div class="v">{len(open_dec)}</div><div class="k">decisions waiting on you</div></div>
</div>
{scope_html}
<details class="hist"><summary>Earlier build rounds 0 to 17 (record only: everything still open was moved into the steps above)</summary>
<nav class="strip" aria-label="Steps">{strip}</nav>
{"".join(cards)}
</details>
<h3 class="sec">Your decisions</h3>
<div class="tablewrap"><table><thead><tr><th>Step</th><th>Decision</th><th>State</th></tr></thead><tbody>{dec_rows}</tbody></table></div>
<h3 class="sec">What we have</h3>
<div class="tablewrap"><table><thead><tr><th>State</th><th>For</th><th>What</th></tr></thead><tbody>{asset_rows}</tbody></table></div>
<h3 class="sec">Removed from the plan</h3>
<ul class="removed">{removed}</ul>
<footer>No dates: nothing has been estimated yet. Items marked in progress are being built now; nothing is bought, posted or published without your yes.</footer>
</main></body></html>'''
open(OUT, "w", encoding="utf-8").write(page)
print("wrote", OUT, f"{done}/{len(items)} items, {pct}%")
