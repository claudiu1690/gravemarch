# Setup picker, three directions: python setup.py a|b|c
import sys
from dlib import *

LOCKCLOTH = {"Hex": "#403a52", "Blood": "#4d363e"}
OPENS = "A Frost build from card one, before any Frost land."
SWEEP = "When a foe is close, you sweep low and Chill everything you hit."

def st_label(state):
    return {"open": ("", PARCH), "last": ("Last used", MUTED), "locked": ("Locked", MUTED), "new": ("New", GOLD)}[state]

def capd(label, x, y, w, ink, size=24):
    """Section caption: bronze words, the rule in the setup's Domain colour (the stroke takes the Domain colour)."""
    tw = len(label) * size * 0.66 + 12
    return (text(label, x, y, w, 26, size, BRONZE, "body", "left", "letter-spacing:1px;")
            + img("Sigil_Diamond_Medium_01", x + tw + 4, y + 8, 10, 10, ink) + rule(x + tw + 26, y + 7, max(20, w - tw - 26), ink, 12))

def sec_skill(x, y, w, bs, ns, ts, dm="Frost", skill="Rime Sweep", sent=SWEEP, gold="Frost cards from the first battle.", gap=None):
    """YOU BEGIN WITH: badge + skill name + sentence + gold line. Returns html, bottom y."""
    d = DOM[dm]; g = gap or bs + 28; tx = x + g
    o = capd("YOU BEGIN WITH", x, y, w, BRONZE)
    o += icon("FX_Glow_01", x + bs / 2 + 4, y + 50 + bs / 2, bs * 1.8, hexa(d["ink"], .25))
    o += badge(x + bs / 2 + 4, y + 50 + bs / 2, bs, skill, dm)
    o += text(skill, tx, y + 38, w - g, ns + 10, ns, PARCH, "disp", "left", "letter-spacing:1px;white-space:nowrap;")
    lh = int(ts * 1.22); nl = 2
    o += text(sent, tx, y + 42 + ns + 4, w - g, lh * nl + 6, ts, PARCH, "body", "left", valign="top")
    gy = y + 42 + ns + 8 + lh * nl + 6
    if not gold:
        return o, max(gy - 6, y + 50 + bs)
    o += icon(d["icon"], tx + 14, gy + 17, 28, d["ink"])
    o += text(gold, tx + 36, gy, w - g - 36, 34, ts, GOLD, "body", "left", "white-space:nowrap;")
    return o, gy + 34

def sec_sword(x, y, w, bs, ts, dm="Frost", nm="Greatsword"):
    """YOUR GREATSWORD: the main-attack change, the badge and rule in the Domain colour."""
    d = DOM[dm]; g = bs + 28; tx = x + g
    o = capd("YOUR GREATSWORD", x, y, w, d["ink"])
    o += icon("FX_Glow_01", x + bs / 2 + 4, y + 50 + bs / 2, bs * 1.8, hexa(d["ink"], .30))
    o += socket(x + bs / 2 + 4, y + 50 + bs / 2, bs, "Status_Attack_02", d["ink"], fill=d["dark"])
    o += text(MAIN[dm], tx, y + 44, w - g, bs + 12, ts + 2, PARCH, "body", "left")
    return o, y + 50 + bs

LOOKCLOTH = {"Frost": "#1f3442", "Bone": "#2e2519"}   # darker than the Domain banner so the pale look stands out

def look_box(x, y, w, h, dm="Frost", style="a"):
    """YOUR LOOK: caption, a dark recess plate (or cloth for B), the render, and the honesty note."""
    d = DOM[dm]
    o = capd("YOUR LOOK", x, y, w, BRONZE)
    py = y + 40; ph = h - 40
    if style == "b":
        o += cloth("Flag_01", x + 20, py, w - 40, ph - 40, LOOKCLOTH[dm], shade=1.1)
    elif style == "c":
        o += nine("Box_Medium_Parchment_01", x, py, w, ph, .3, "#121417")
        o += nine("Vignette_Box_Large_01", x + 8, py + 8, w - 16, ph - 16, .25, "rgba(0,0,0,.45)", tex=False)
    else:
        o += panel(x, py, w, ph, "#0c0f12", "Frame_Box_Medium_23_Variant_01", .1, inset=3)
    o += lookpic(dm, x + 16, py + 10, w - 32, ph - 52)
    o += text("Look preview", x, py + ph - 40, w, 34, 24, MUTED, "body", "center")
    return o

def setup_a():
    s = dim(.62)
    s += window(40, 40, 1840, 1000)
    s += titleplate(76, 64, 520, 64, "CHOOSE YOUR SETUP", 44)
    s += text("Knight-Marshal", 1424, 64, 400, 64, 28, MUTED, "body", "right")
    s += caption("SETUPS", 80, 158, 440, BRONZE, 24)
    for i, (nm, dm, held, state, short, sent) in enumerate(SETUPS):
        x, y, w, h = 80, 196 + i * 140, 440, 124
        d = DOM[dm]; locked = state == "locked"
        if state == "last": s += focusplate(x, y, w, h)
        else: s += panel(x, y, w, h)
        cy = y + h / 2
        if state == "new":
            s += icon("FX_Glow_01", x + 56, cy, 150, "rgba(242,194,90,.30)")
        s += badge(x + 56, cy, 72, held, dm, .35 if locked else 1.0, "focus" if state == "last" else "normal")
        s += text(nm, x + 104, cy - 46, 250, 48, 36, MUTED if locked else ("#fff3cf" if state == "last" else PARCH), "disp", "left", "white-space:nowrap;")
        s += text(short, x + 104, cy + 4, 230 if state == "open" else 190, 34, 24, MUTED, "body", "left", "white-space:nowrap;")
        if locked:
            s += lockicon(x + 404, cy, 36)
        else:
            lab, col = st_label(state)
            if lab:
                if state == "new":
                    s += icon("FX_Glow_Dot_01", x + 372, cy + 21, 20, GOLD)
                s += text(lab, x + 290, cy + 4, 134, 34, 24, col, "body", "right", "white-space:nowrap;")
    s += button(80, 940, 220, 56, "Back", size=24)
    # detail
    fr = DOM["Frost"]
    s += panel(548, 158, 1296, 838, frame="Frame_Box_Medium_05_Variant_02")
    s += icon("FX_Glow_04", 1000, 240, 520, hexa(fr["ink"], .08))
    s += text("RIMEBOUND", 584, 172, 520, 80, 64, PARCH, "disp", "left", "letter-spacing:2px;")
    s += icon(fr["icon"], 1004, 214, 34, fr["ink"])
    s += text("Frost", 1028, 196, 120, 36, 26, fr["ink"], "body", "left")
    o, by = sec_skill(584, 276, 760, 120, 40, 26)
    s += o
    o, by = sec_sword(584, by + 50, 760, 120, 26)
    s += o
    s += capd("WHAT IT OPENS UP", 584, by + 50, 760, BRONZE)
    s += text(OPENS, 584, by + 88, 760, 40, 26, PARCH, "body", "left")
    s += look_box(1380, 178, 432, 800, "Frost", "a")
    s += button(584, 912, 380, 64, "Begin the march", state="focus", size=28)
    page("setup_a.html", s, HALL, "Setup - A Iron Ledger")

def chains(cx, cy, w):
    """The pack's two chain ends meeting across a locked banner or niche (red studs dulled: red is for threats)."""
    hw = w / 2
    lh = hw * 482 / 740; rh = hw * 481 / 889 * 889 / 740
    f = "filter:saturate(.35) brightness(.85);"
    return (img("Greeble_Chain_01_Left", cx - hw, cy - lh / 2, hw, lh, style=f)
            + img("Greeble_Chain_01_Right", cx, cy - rh / 2, hw, rh, style=f))

SUMMARY = {"Frost": "Begin with a Frost skill and a sword that Chills."}

def look_locked(x, y, w, h, dm="Frost", cloth_col=None, cap=True, pic_h=None):
    """YOUR LOOK while the banner is not full: the setup's look dimmed under a lock, the banner count,
    the sentence that opens it, and what you wear until then."""
    d = DOM[dm]; got, of = BANNER[dm]
    o = capd("YOUR LOOK", x, y, w, BRONZE) if cap else ""
    py = y + 40
    ph = pic_h or (h - 40 - 196)
    o += cloth("Flag_01", x + 20, py, w - 40, ph, cloth_col or LOOKCLOTH[dm], shade=1.1)
    o += lookpic(dm, x + 30, py + 14, w - 60, ph - 40, glow=0, style=LOCKED_LOOK)
    o += icon("FX_Glow_01", x + w - 62, py + 52, 120, "rgba(0,0,0,.6)")
    o += lockicon(x + w - 62, py + 52, 56, .95)
    ty = py + ph + 14
    o += icon(d["icon"], x + 16, ty + 17, 28, d["ink"])
    o += text(f"{dm} Paths", x + 38, ty, 200, 34, 24, d["ink"], "body", "left", "white-space:nowrap;")
    o += text(f"{got} of {of}", x + w - 110, ty, 110, 34, 24, GOLD, "body", "right", "white-space:nowrap;")
    o += countbar(x + 4, ty + 42, w - 8, got / of)
    o += text(look_sentence(dm), x, ty + 72, w, 64, 24, PARCH, "body", "left", valign="top")
    o += text(OWN_ARMOUR, x, ty + 140, w, 64 if w < 420 else 34, 24, MUTED, "body", "left", valign="top")
    return o

def rule_plate(x, y, w, h, nm, ico, state, rl):  # h follows the rule's length
    """A rule setup: a short pennant of plain cloth with its badge, name, state and its one rule."""
    locked = state == "locked"
    o = nine("Box_Medium_Parchment_01", x, y, w, h, .22, "#332c22" if not locked else "#22252a")
    o += socket(x + 38, y + 40, 56, ico, hexa(GOLD, .6) if locked else GOLD, fill="#12151b")
    if locked: o += lockicon(x + 56, y + 58, 26)
    o += text(nm.upper(), x + 76, y + 6, w - 86, 40, 28, MUTED if locked else PARCH, "disp", "left", "letter-spacing:1px;white-space:nowrap;")
    o += text("Locked" if locked else "Open", x + 76, y + 40, w - 86, 30, 24, MUTED if locked else POS, "body", "left")
    o += text(rl, x + 16, y + 78, w - 30, h - 84, 24, PARCH if not locked else MUTED, "body", "left", valign="top")
    return o

def setup_b():
    s = dim(.62)
    s += window(40, 40, 1840, 1000)
    s += text("CHOOSE YOUR SETUP", 76, 54, 1768, 64, 52, PARCH, "disp", "center", "letter-spacing:2px;")
    s += text("Knight-Marshal", 76, 114, 1768, 36, 26, MUTED, "body", "center")
    s += caption("SETUPS", 80, 158, 966, BRONZE, 24)
    s += caption("RULE SETUPS", 1072, 158, 304, BRONZE, 24)
    s += rail(76, 194, 1300)
    P, W = 196, 184
    for i, (nm, dm, held, state, short, sent) in enumerate(SETUPS):
        x = 86 + i * P; w = W; y = 204; h = 380
        d = DOM[dm]; locked = state == "locked"; cx = x + w / 2
        if state == "last":
            s += img("FX_Glow_01", x - 100, y - 40, w + 200, h + 100, "rgba(242,194,90,.45)", fit=False)
        if state == "new":
            s += icon("FX_Glow_01", cx, 300, 300, "rgba(242,194,90,.30)")
        if locked:
            s += cloth("Flag_05", x, y, w, h, LOCKCLOTH[dm], shade=1.2)
        else:
            s += cloth("Flag_01", x, y, w, h, d["cloth"], shade=1.2)
        if state == "new":
            s += img("Beams_01", cx - 120, 204, 240, 190, "rgba(242,194,90,.35)", tex=False)
        if state == "last":
            s += img("Greeble_Stonework_01", x - 8, 194, w + 16, 18, style=GOLDF)
        s += badge(cx, 296, 100, held, dm, .35 if locked else 1.0, "focus" if state == "last" else "normal")
        if locked:
            s += chains(cx, 296, 178)
            s += lockicon(cx + 34, 328, 46, .95)
        col = MUTED if locked else ("#fff3cf" if state == "last" else PARCH)
        s += text(nm.upper(), x, 362, w, 48, 30, col, "disp", "center", "letter-spacing:1px;white-space:nowrap;")
        s += text(short, x, 408, w, 34, 24, MUTED if locked else d["ink"], "body", "center", "white-space:nowrap;")
        lab, lc = st_label(state)
        if state == "new":
            s += icon("Menu_Lock_Open_01", cx - 40, 464, 30, GOLD)
            s += text(lab, cx - 20, 448, 80, 34, 24, GOLD, "body", "left")
        elif lab:
            s += text(lab, x, 448, w, 34, 24, lc, "body", "center")
    ry = 204
    for (nm, ico, state, rl, how), rh in zip(RULES, (158, 214)):
        s += rule_plate(1072, ry, 304, rh, nm, ico, state, rl); ry += rh + 8
    # detail
    fr = DOM["Frost"]
    s += panel(76, 600, 1300, 396, frame="Frame_Box_Medium_05_Variant_02")
    s += text("RIMEBOUND", 104, 612, 400, 64, 52, PARCH, "disp", "left", "letter-spacing:2px;")
    s += icon(fr["icon"], 120, 694, 30, fr["ink"])
    s += text("Frost", 142, 678, 200, 34, 26, fr["ink"], "body", "left")
    s += text(SUMMARY["Frost"], 104, 720, 400, 96, 24, PARCH, "body", "left", valign="top")
    s += button(104, 840, 380, 62, "Begin the march", state="focus", size=28)
    s += button(104, 920, 220, 50, "Back", size=24)
    s += nine("Bar_Vertical_01", 528, 620, 24, 356, .2, slices=(0, 250, 0, 250))
    o, by = sec_skill(580, 626, 760, 96, 36, 24, sent="When a foe is close, you sweep low and Chill <nobr>everything you hit.</nobr>", gold=None)
    s += o
    o, by = sec_sword(580, by + 36, 760, 96, 24)
    s += o
    s += look_locked(1404, 150, 440, 846, "Frost")
    page("setup_b.html", s, HALL, "Setup - B Standards")

def setup_c():
    s = dim(.62)
    s += window(40, 40, 1840, 1000)
    s += text("CHOOSE YOUR SETUP", 76, 54, 1768, 64, 52, PARCH, "disp", "center", "letter-spacing:2px;")
    s += text("Knight-Marshal", 76, 114, 1768, 36, 26, MUTED, "body", "center")
    s += caption("SETUPS", 80, 158, 1220, BRONZE, 24)
    xs = [86, 322, 608, 844, 1080]
    for i, (nm, dm, held, state, short, sent) in enumerate(SETUPS):
        foc = state == "last"
        w = 266 if foc else 216; h = 318 if foc else 258
        x = xs[i]; y = 530 - h; cx = x + w / 2
        d = DOM[dm]; locked = state == "locked"
        if foc: s += img("FX_Glow_01", x - 100, y - 60, w + 200, h + 120, "rgba(242,194,90,.42)", fit=False)
        if state == "new": s += icon("FX_Glow_01", cx, y + h * .35, 300, "rgba(242,194,90,.30)")
        s += img("SPR_DarkFantasy_Frame_Arch_Large_01_Background", x + w * (117 - 95) / 834, y + h * (37 - 15) / 998,
                 w * (903 - 117) / 834, h * (1000 - 37) / 998, "#15171a" if locked else d["dark"])
        if state == "new":
            s += img("Beams_01", x + w * .1, y + h * .05, w * .8, h * .55, "rgba(242,194,90,.35)", tex=False)
        icy = y + h * .37
        s += icon(SKICON[held], cx, icy, w / 2, hexa(d["ink"], .35) if locked else d["ink"])
        s += img("SPR_DarkFantasy_Frame_Arch_Large_01", x, y, w, h, style=GOLDF if foc else "")
        if locked:
            s += chains(cx, icy, w * .86)
            s += lockicon(cx + w * .2, icy + w * .16, 48, .95)
        ny = y + h * .71; nh = h * .24
        col = MUTED if locked else ("#fff3cf" if foc else PARCH)
        s += text(nm.upper(), x + w * .1, ny, w * .8, nh, 34 if foc else 26, col, "disp", "center", "white-space:nowrap;letter-spacing:1px;")
        lab, lc = st_label(state)
        if state == "new":
            s += icon("Menu_Lock_Open_01", cx - 40, 554, 30, GOLD)
            s += text(lab, cx - 20, 538, 80, 32, 24, GOLD, "body", "left")
        elif lab:
            s += text(lab, x, 538, w, 32, 24, lc, "body", "center")
    fr = DOM["Frost"]
    s += sheet(76, 596, 1236, 400, "#25221e")
    s += text("RIMEBOUND", 108, 612, 400, 64, 52, PARCH, "disp", "left", "letter-spacing:2px;")
    s += icon(fr["icon"], 124, 694, 30, fr["ink"])
    s += text("Frost", 146, 678, 200, 34, 26, fr["ink"], "body", "left")
    s += text(OPENS, 108, 720, 380, 96, 24, PARCH, "body", "left", valign="top")
    s += button(108, 840, 380, 62, "Begin the march", state="focus", size=28)
    s += button(108, 920, 220, 50, "Back", size=24)
    s += nine("Bar_Vertical_01", 516, 620, 24, 356, .2, slices=(0, 250, 0, 250))
    o, by = sec_skill(564, 618, 700, 88, 34, 24)
    s += o
    o, by = sec_sword(564, by + 28, 700, 88, 24)
    s += o
    s += look_box(1340, 150, 484, 846, "Frost", "c")
    page("setup_c.html", s, HALL, "Setup - C Tome")

if __name__ == "__main__":
    for a in (sys.argv[1:] or ["a", "b", "c"]):
        globals()["setup_" + a]()
