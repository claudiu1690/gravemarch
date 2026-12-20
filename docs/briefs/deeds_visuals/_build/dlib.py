# Deeds and Setups mockups: shared data and the four helpers from design.md section 8 (seal, cloth, sheet, rows).
from lib import *

BD = "docs/briefs/deeds_visuals/_build/backdrops/"
HALL = BD + "hall.png"
BATTLE = BD + "battle_nokeys.png"     # key caps painted out (nokeys.py)
MAP = BD + "map.png"
RESULT = BD + "result_nokeys.png"

GOLDINK = "#f2c25a"
DOM = {
    "None":  dict(ink="#f2c25a", dark="#3a2c12", cloth="#50545a", icon="Status_Attack_02", name="No Domain"),
    "Frost": dict(ink="#8fd7ff", dark="#1d3340", cloth="#3d6d86", icon="Status_Cold_01", name="Frost"),
    "Hex":   dict(ink="#b18df7", dark="#2a2147", cloth="#54408a", icon="Status_Cursed_01", name="Hex"),
    "Blood": dict(ink="#da8da3", dark="#3d1a24", cloth="#7a2a3c", icon="Status_Bleeding_01", name="Blood"),
    "Bone":  dict(ink="#f2e6c4", dark="#3b372b", cloth="#5e563f", icon="Status_BrokenBones_01", name="Bone"),
}
ORDER = ["None", "Frost", "Hex", "Blood", "Bone"]
SEL = "#4a3513"

# (skill, Domain, icon, [(path, done), (path, done)])
SKILLS = [
    ("Greatsword", "None", "Status_Attack_02", [("Marshal's Cleave", 1), ("Sundering Blow", 0)]),
    ("Bulwark", "None", "Status_FortifiedDefense_01", [("Second Ward", 1), ("Breaking Ward", 1)]),
    ("Rime Sweep", "Frost", "Status_Cold_01", [("Rime Wake", 1), ("Winter Edge", 1)]),
    ("Shatterblow", "Frost", "Element_Ice_01", [("Cold Snap", 1), ("Avalanche", 0)]),
    ("Rime Stomp", "Frost", "Status_Cold_01", [("Deep Freeze", 0), ("Frost Road", 1)]),
    ("Marking Thrust", "Hex", "Status_Cursed_01", [("Deep Mark", 0), ("Black Lane", 0)]),
    ("Headsman's Leap", "Hex", "Status_Cursed_03", [("Final Stroke", 0), ("Long Leap", 0)]),
    ("Dooming Blow", "Hex", "Status_Cursed_01", [("Spreading Doom", 0), ("Death Sentence", 0)]),
    ("Grave Circle", "Hex", "Status_Cursed_03", [("Grave Pulse", 0), ("Planted Circle", 0)]),
    ("Red Harvest", "Blood", "Status_Bleeding_01", [("Blood Tide", 0), ("Flying Blades", 0)]),
    ("Rending Flurry", "Blood", "Status_Bleeding_01", [("Deep Cuts", 0), ("Reaping Flurry", 0)]),
    ("War Cry", "Blood", "Status_Vampiric_01", [("Bloodlust", 0), ("Commanding Roar", 0)]),
    ("Crimson Aegis", "Blood", "Status_Vampiric_01", [("Seeping Shield", 0), ("Blood Debt", 0)]),
    ("Bonebreaker", "Bone", "Status_BrokenBones_01", [("Scatter", 0), ("Bone Spray", 1)]),
    ("Grave Quake", "Bone", "Status_Dead_01", [("Aftershock", 1), ("Bone Garden", 0)]),
]
FOCUS = ("Rime Sweep", 1)   # Winter Edge
SKICON = {s[0]: s[2] for s in SKILLS}

# (name, Domain, skill held, state, short "what you hold", sentence)
SETUPS = [
    ("Oathsworn", "None", "Greatsword", "open", "Greatsword only", "All six skill slots are your choice."),
    ("Rimebound", "Frost", "Rime Sweep", "last", "Rime Sweep", "Each hit Chills the foe."),
    ("Headsman", "Hex", "Marking Thrust", "locked", "Marking Thrust", "Finish any Hex Path with the Knight-Marshal."),
    ("Red Marshal", "Blood", "Rending Flurry", "locked", "Rending Flurry", "Finish any Blood Path with the Knight-Marshal."),
    ("Gravebreaker", "Bone", "Bonebreaker", "new", "Bonebreaker", "When your third swing hits, a bone circles you."),
]
# What the setup does to the Knight's greatsword (setup_infusion_2026-12-18.md, owner decisions 18 Dec)
MAIN = {"None": "Greatsword only. All six skill slots are your choice.",
        "Frost": "Each hit Chills the foe.",
        "Blood": "Your hits heal you for 5% of their damage.",
        "Bone": "When your third swing hits, a bone circles you. Each one cuts the damage you take. A blow that hurts you breaks one.",
        "Hex": "When your sword lands a critical hit, the swing strikes again."}
# Rule setups (deeds_setups_detail_2026-12-17.md section 2; build plan A8). Opened by their Feats.
# (name, icon, state, rule, how it opens)
RULES = [("The Penitent", "Inventory_Potions_01", "open", "No flask. Each kill heals you a little.", "Win a march without drinking a flask."),
         ("The Lone Hand", "Hand_01", "locked", "Three skills, not six. Your main attack hits half again as hard.", "Finish both Paths of your main attack.")]

# The setup's own look is worn once its whole Domain banner is full (owner, 18 Dec). Knight banner sizes 6/8/8/4.
BANNER = {"Frost": (4, 6), "Hex": (0, 8), "Blood": (0, 8), "Bone": (2, 4)}
def look_sentence(dm, hero="Knight-Marshal"):
    return f"Finish every {dm} Path with the <nobr>{hero}.</nobr>"
OWN_ARMOUR = "Until then you wear your own armour."

# Deed catalogue (deeds_setups_detail_2026-12-17.md section 1): the header count is computed, never typed.
CATALOGUE = {"Paths": {"Knight": 30, "Sorcerer": 24},
             "Lords": {"Both": 8, "Knight": 3, "Sorcerer": 3},          # 8 Lord kills + 3 look milestones per hero
             "Domains": {"Both": 12},
             "Feats": {"Both": 7, "Knight": 2, "Sorcerer": 2}}       # Regent + Regent in the Storm per hero
DEED_TOTAL = sum(v for c in CATALOGUE.values() for v in c.values())
def deed_count(hero):
    return sum(c.get(hero, 0) + c.get("Both", 0) for c in CATALOGUE.values())

LOOKPNG = {"Frost": "docs/briefs/deeds_visuals/_build/looks/look_frost_cut.png",
           "Bone": "docs/briefs/deeds_visuals/_build/looks/look_bone_cut.png"}

def lookpic(domain, x, y, w, h, glow=.20, style=""):
    """The setup's new look (Blender render of the owned Sidekick parts), fitted in the box, feet on the bottom."""
    p = LOOKPNG[domain]; W, H, _ = info(p)
    k = min(w / W, h / H); iw, ih = W * k, H * k
    o = icon("FX_Glow_04", x + w / 2, y + h * .45, min(w, h) * 1.1, hexa(DOM[domain]["ink"], glow)) if glow else ""
    return o + img(p, x + (w - iw) / 2, y + h - ih, iw, ih, style=style, fit=False)

LOCKED_LOOK = "filter:grayscale(.55) brightness(.5) contrast(.95);"

def _k(cat): c = CATALOGUE[cat]; return c.get("Knight", 0) + c.get("Both", 0)
TABS = [("PATHS", f"9 of {_k('Paths')}", "Status_DamageUp_04"), ("LORDS", f"5 of {_k('Lords')}", "Icon_Helmet_01"),
        ("DOMAINS", f"6 of {_k('Domains')}", "Sigil_02"), ("FEATS", f"3 of {_k('Feats')}", "Menu_Trophy_01")]

# ---------- helpers ----------
def canvas(ref, cx, cy, size):
    """Rect of a sprite's full canvas so that its opaque box (largest side = size) is centred on cx, cy."""
    W, H, (l, t, r, b) = info(ref)
    k = size / max(r - l, b - t)
    return cx - (l + r) / 2 * k, cy - (t + b) / 2 * k, W * k, H * k, k

def pair(frame, bg, cx, cy, size, fill, fstyle="", tex=True):
    """Frame + its _Background tinted, drawn on the same canvas so they line up as in the game."""
    x, y, w, h, k = canvas(frame, cx, cy, size)
    return (img(bg, x, y, w, h, fill, fit=False, tex=tex) + img(frame, x, y, w, h, style=fstyle, fit=False))

def bgcentre(bg, frame, cx, cy, size):
    x, y, w, h, k = canvas(frame, cx, cy, size)
    W, H, (l, t, r, b) = info(bg)
    return x + (l + r) / 2 * k, y + (t + b) / 2 * k, (b - t) * k

MOUNTS = {"ring12": ("Ring_Small_12_Variant_01", "Ring_Small_12_Background"),
          "diamond": ("SPR_DarkFantasyMenus_Frame_Diamond_04", "SPR_DarkFantasyMenus_Frame_Diamond_04_Background"),
          "ring": ("Frame_Ring_01", "Frame_Ring_01_Background")}

def seal(cx, cy, s, domain, state="lit", mount="ring12", glow=True, ring_fx=None):
    """Deed seal. state: lit, empty, locked. Lit = Domain dark fill + Sigil_06 mark in ink + sheen + glow."""
    d = DOM[domain]; fr, bg = MOUNTS[mount]
    o = ""
    if state == "lit" and glow:
        o += icon("FX_Glow_01", cx, cy, s * 1.6, hexa(d["ink"], .30))
    if ring_fx:
        o += icon(ring_fx[0], cx, cy, ring_fx[1], hexa(d["ink"], ring_fx[2]))
    if state == "lit":
        o += pair(fr, bg, cx, cy, s, SEALFILL.get(domain, d["dark"]), fstyle=SEALMOUNT.get(domain, ""))
        mx, my, mh = bgcentre(bg, fr, cx, cy, s)
        o += mark(mx, my, mh * .66, d["ink"])
        o += img("FX_Gem_Sheen_01", mx - mh * .38, my - mh * .36, mh * .76, mh * .2, "rgba(255,255,255,.22)", tex=False)
    else:
        o += pair(fr, bg, cx, cy, s, "#111316", fstyle="filter:brightness(.55);")
        mx, my, mh = bgcentre(bg, fr, cx, cy, s)
        if state == "locked":
            o += icon("Menu_Lock_Closed_01", mx, my, s * .45, hexa(MUTED, .85))
        else:
            ds = max(7, s * .14)
            o += img("Sigil_Diamond_Medium_01", mx - ds / 2, my - ds / 2, ds, ds, hexa(d["ink"], .55))
    return o

# Bone and gold seals must part at 34-60 px: gold gets a bright gilt mount, Bone a dark brown-iron mount and fill.
SEALMOUNT = {"None": "filter:sepia(1) saturate(2.6) hue-rotate(-12deg) brightness(1.3);",
             "Bone": "filter:sepia(.9) saturate(1.3) hue-rotate(-12deg) brightness(.48) contrast(1.2);"}
SEALFILL = {"Bone": "#241a12"}

def mark(cx, cy, h, ink):
    W, H, (l, t, r, b) = info("Sigil_06")
    w = h * (r - l) / (b - t)
    return img("Sigil_06", cx - w / 2, cy - h / 2, w, h, ink)

def hexa(hx, a):
    hx = hx.lstrip("#"); r, g, b = int(hx[0:2], 16), int(hx[2:4], 16), int(hx[4:6], 16)
    return f"rgba({r},{g},{b},{a})"

def cloth(name, x, y, w, h, colour, shade=1.5, style="", fit=True, wrapstyle=""):
    """Grey pack cloth: tinted mask x leather grain, then the sprite's own folds multiplied back on top."""
    inner = img(name, x, y, w, h, colour, fit=fit, tex=True)
    inner += img(name, x, y, w, h, style=f"mix-blend-mode:multiply;filter:grayscale(1) brightness({shade}) contrast(1.15);", fit=fit)
    return f"<div style=\"position:absolute;left:0;top:0;width:0;height:0;isolation:isolate;{wrapstyle}\">{inner}</div>"

def sheet(x, y, w, h, tint, scale=.5, vig=.35):
    """Torn page: Box_Medium_Parchment_01 9-sliced, tinted x leather, pack vignette on top."""
    return (nine("Box_Medium_Parchment_01", x, y, w, h, scale, tint)
            + nine("Vignette_Box_Large_01", x + 8, y + 8, w - 16, h - 16, .25, f"rgba(0,0,0,{vig})", tex=False))

def badge(cx, cy, s, skill_or_icon, domain, alpha=1.0, state="normal"):
    ico = SKICON.get(skill_or_icon, skill_or_icon)
    ink = DOM[domain]["ink"]
    return socket(cx, cy, s, ico, hexa(ink, alpha) if alpha < 1 else ink, state=state, fill="#12151b")

def focusplate(x, y, w, h, frame="Frame_Box_Medium_05_Variant_01", fscale=.14, glow=True):
    o = ""
    if glow: o += img("FX_Glow_01", x - 40, y - 30, w + 80, h + 60, "rgba(242,194,90,.42)", fit=False)
    return o + panel(x, y, w, h, SEL, frame, fscale, fstyle=GOLDF)

def segment(x, y, w, h, label, sel=False):
    sc = h / 245.0
    o = nine("Frame_Bar_Medium_07_Background", x + 4, y + 4, w - 8, h - 8, sc, SEL if sel else "#1a1f25")
    o += nine("Frame_Bar_Medium_07", x, y, w, h, sc, style=GOLDF if sel else DIMF)
    return o + text(label, x + 8, y, w - 16, h, 24, "#fff3cf" if sel else MUTED, "body", "center", "white-space:nowrap;")

def header(ex, ey, tx, ty, cx, cy, bx, by, bw, capx, capy, segy, segx, capw=230):
    """Deeds header: scroll emblem, DEEDS, count, count bar, SHOW DEEDS FOR + three segments."""
    o = img("ICON_SM_Prop_Scroll_01_DarkFantasy", ex - 36, ey - 36, 72, 72, fit=False)
    o += text("DEEDS", tx, ty, 220, 64, 52, PARCH, "disp", "left", "letter-spacing:2px;")
    o += text(f"23 of {DEED_TOTAL}", cx, cy, 150, 64, 30, GOLD, "body", "left", "white-space:nowrap;")
    o += countbar(bx, by, bw, .26)
    o += text("SHOW DEEDS FOR", capx, capy, capw, 52, 24, BRONZE, "body", "right", "letter-spacing:2px;white-space:nowrap;")
    for i, (lab, sel) in enumerate([("Knight-Marshal", True), ("Sorcerer", False), ("Both", False)]):
        o += segment(segx[i], segy, 232, 52, lab, sel)
    return o

def countbar(x, y, w, frac, h=16):
    """Count bar: the pack's thin bar as a dark rim, a recess, then the gold fill."""
    o = nine("Frame_Bar_Small_01", x - 3, y - 4, w + 6, h + 8, .16, style="filter:brightness(.42);")
    o += nine("Frame_Bar_Small_01_Background", x, y, w, h, .12, "#0a0c0f", slices=(50, 40, 50, 40))
    return o + nine("Frame_Bar_Small_01_Background", x + 2, y + 3, (w - 4) * frac, h - 6, .08, GOLD, slices=(50, 40, 50, 40))

def lockicon(cx, cy, s, a=.85):
    return icon("Menu_Lock_Closed_01", cx, cy, s, hexa(MUTED, a))

def rail(x, y, w, h=18):
    """Iron rail: Greeble_Stonework_01 repeated along x at its own aspect."""
    W, H, _ = info("Greeble_Stonework_01"); tw = W * h / H
    return f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;background:url('{url('Greeble_Stonework_01')}') 0 0/{tw:.1f}px {h}px repeat-x;\"></div>"

def banner_head(x, y, w, h, colour, top=100, bottom=700, tail=None):
    """Greeble_Banner_02 sliced so its ragged tail keeps a sane shape at a short height."""
    W, H, (l, t, r, b) = info("Greeble_Banner_02")
    k = w / (r - l)
    tb = tail if tail else bottom * k
    tt = top * k
    inner = ""
    for i, extra in enumerate(("", "")):
        pass
    base = (f"position:absolute;box-sizing:border-box;left:{x - l * k:.1f}px;top:{y:.1f}px;width:{W * k:.1f}px;height:{h:.1f}px;")
    sl = f"{top} 0 {bottom} 0"; wd = f"{tt:.1f}px 0 {tb:.1f}px 0"
    m = f"-webkit-mask-box-image:url('{url('Greeble_Banner_02')}') {sl} fill / {wd} stretch;"
    a = f"<div style=\"{base}{m}{fillcss(colour)}\"></div>"
    bimg = (f"<div style=\"{base}border-style:solid;border-width:{wd};border-image:url('{url('Greeble_Banner_02')}') {sl} fill / {wd} stretch;"
            f"mix-blend-mode:multiply;filter:grayscale(1) brightness(1.5) contrast(1.15);\"></div>")
    return f"<div style=\"position:absolute;left:0;top:0;width:0;height:0;isolation:isolate;\">{a}{bimg}</div>"
