# Design 3 v2, The Two Steps: v2_1 step 1 first launch, v2_2 step 2 first launch, v2_3 step 2 mid-progress.
# Spec: docs/briefs/charsel_design3_v2_2026-12-19.md (sections 1-7). Copied from design3.py; only v2 changes.
#
# Capture source: Temp/charsel_now/ (the v1 captures) was wiped when Unity reopened the project (Temp recreated
# 2026-12-19 12:48). The only surviving copies of those game captures are the approved v1 stills, design3_step1.png
# (hero portraits at 1:1) and design3_step2.png (card pictures, setup medallions and kit badges at the size v2 uses),
# plus the cleaned hall plate _build/design1_hall.png (from the same hall capture). This file crops the capture pixels
# out of those, never their v1 text or plates.
import os
from lib import *
from PIL import Image, ImageFont
V1S1 = "docs/briefs/charsel_redesign/design3_step1.png"
V1S2 = "docs/briefs/charsel_redesign/design3_step2.png"
HALLP = "docs/briefs/charsel_redesign/_build/design1_hall.png"
NB = "&#8209;"                      # non-breaking hyphen: "Knight-Marshal" never splits over two lines
KM = "Knight" + NB + "Marshal"
FONT = ROOT + "/Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold.ttf"
BAL = "text-wrap:balance;"

def cap(src, sx, sy, sw, sh, x, y, w, h, style=""):
    """Region (sx,sy,sw,sh) of a capture, given in 1920x1080 space, drawn into box (x,y,w,h)."""
    fx, fy = w / sw, h / sh
    return (f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;overflow:hidden;{style}\">"
            f"<div style=\"position:absolute;left:{-sx*fx:.1f}px;top:{-sy*fy:.1f}px;width:{1920*fx:.1f}px;height:{1080*fy:.1f}px;"
            f"background:url('{url(src)}') 0 0/100% 100% no-repeat;\"></div></div>")
OCT = "clip-path:polygon(29% 0,71% 0,100% 29%,100% 71%,71% 100%,29% 100%,0 71%,0 29%);"
def octo(src, cx, cy, s, x, y, d, style=""):
    """An octagon icon socket cut from a capture (centre cx,cy, size s) drawn at (x,y) size d."""
    return cap(src, cx - s / 2, cy - s / 2, s, s, x, y, d, d, OCT + style)
def blurhall(bright=.4, blur=9):
    # the cleaned hall plate (no baked UI), blurred and darkened; region kept under 1.5x
    return (cap(HALLP, 240, 236, 1344, 756, -40, -24, 2000, 1125, f"filter:blur({blur}px) brightness({bright});")
            + img("Background_Vignette_01", 0, 0, 1920, 1080, "rgba(0,0,0,.7)", fit=False))
def lockicon(cx, cy, size):
    return (icon("ICON_DarkFantasyMenus_Menu_Lock_Closed_01_Underlay", cx, cy, size * 1.25, "rgba(0,0,0,.85)")
            + icon("Menu_Lock_Closed_01", cx, cy, size, PARCH))
def topbar(step):
    s = button(28, 24, 170, 56, "BACK", size=26)
    s += button(210, 24, 200, 56, "DEEDS", size=26, ico="Menu_Trophy_01")
    if step == 1:
        s += button(440, 24, 200, 56, "HERO", state="focus", size=26)
        s += img("Sigil_Diamond_Medium_01", 650, 46, 12, 12, BRONZE)
        s += button(672, 24, 200, 56, "LOADOUT", state="disabled", size=26)
    else:
        s += button(440, 24, 320, 56, "HERO · " + KM, size=24)
        s += img("Sigil_Diamond_Medium_01", 768, 46, 12, 12, BRONZE)
        s += button(788, 24, 200, 56, "LOADOUT", state="focus", size=26)
    return s

# ---------------- Step 1: HERO ----------------
def hero_half(c, name, line, vows, hover):
    X, Y, W, H = c - 300, 112, 600, 928
    s = ""
    if hover: s += img("FX_Glow_01", X - 90, Y - 70, W + 180, H + 140, "rgba(242,194,90,.42)", fit=False)
    s += window(X, Y, W, H, "#262b2e")
    if hover: s += nine("Frame_Box_Large_04", X - 22, Y - 22, W + 44, H + 44, .2, style=GOLDF)
    px, py, pw, ph = c - 240, Y + 32, 480, 640
    s += cap(V1S1, px, py, pw, ph, px, py, pw, ph)        # the v1 portrait, 1:1 (hall capture + its shading)
    s += nine("Frame_Box_Medium_05_Variant_01", px - 6, py - 6, pw + 12, ph + 12, .14, style=GOLDF if hover else "")
    ty = py + ph + 14
    s += text(name, X + 20, ty, W - 40, 76, 64, GOLD if hover else PARCH, "disp", "center", "letter-spacing:1px;")
    s += rule(c - 200, ty + 78, 400, BRONZE, 12)
    s += text(line, X + 40, ty + 94, W - 80, 64, 26, PARCH, "body", "center", BAL)
    my = ty + 174
    s += panel(c - 150, my, 300, 56, "#181d24", "Frame_Box_Medium_23_Variant_01", .08, inset=3)
    s += text(f"Loadouts open <b>{vows}</b>", c - 150, my, 300, 56, 24, PARCH, "body", "center", "white-space:nowrap;")
    return s
def step1(fname):
    s = blurhall(.45, 8)
    s += topbar(1)
    s += hero_half(480, KM, "Fights in the thick of the crowd with a two" + NB + "handed greatsword.", "1 of 7", True)
    s += hero_half(1440, "Sorcerer", "Keeps his distance and kills with bolts and spells.", "1 of 7", False)
    page(fname + ".html", s, None, "Gravemarch - Loadout select v2 - " + fname)

# ---------------- Step 2: LOADOUT ----------------
# v1 card geometry (design3_step2.png): card i at x 72+256i; picture 216 wide from y0 (102 chosen Rimebound, else 122).
def v1pic(i): return 72 + i * 256 + 12, (102 if i == 1 else 122)
CARD_Y, CARD_H = 130, 640
# key: (v1 index, kind, dom, open line, lock sentence, baked state in v1: "lit" or "low")
LOADOUTS = [
    ("Oathsworn", 0, "plain", None, "Greatsword only", None, "lit"),
    ("Rimebound", 1, "domain", "Frost", "Rime Sweep", f"Finish any Frost Path with the {KM}.", "lit"),
    ("Headsman", 2, "domain", "Hex", "Marking Thrust", f"Finish any Hex Path with the {KM}.", "lit"),
    ("Red Marshal", 3, "domain", "Blood", None, f"Finish any Blood Path with the {KM}.", "low"),
    ("Gravebreaker", 4, "domain", "Bone", None, f"Finish any Bone Path with the {KM}.", "low"),
    ("The Penitent", 5, "strict", None, "No flask. Each kill heals you a little.", "Win a march without drinking a flask.", "lit"),
    ("The Lone Hand", 6, "strict", None, None, "Finish both Paths of your main attack.", "low"),
]
# lit low: v1-lit pictures get the v1 locked filter; the Headsman capture is already dimmed by the game (DimLook)
LOWBY = {"Headsman": "filter:brightness(.78) saturate(.7);"}
LOW = "filter:brightness(.42) saturate(.55);"
def cap2(label, x, y, w, color=BRONZE, size=24, tail=True):
    """Caption: spaced bronze words, diamond, rule (width measured for LT Museum Bold caps)."""
    f = ImageFont.truetype(FONT, size)
    tw = f.getlength(label) + len(label) * 1 + 6
    s = (text(label, x, y, tw + 20, 30, size, color, "body", "left", "letter-spacing:1px;white-space:nowrap;")
         + img("Sigil_Diamond_Medium_01", x + tw + 8, y + 10, 11, 11, color))
    if tail and w - tw - 28 >= 24: s += rule(x + tw + 28, y + 9, w - tw - 28, color, 12)
    return s
def card(slot, vow, state, look=None, pic=None):
    name, vi, kind, dom, line, lock, baked = vow
    x, y, w, h = 72 + slot * 256, CARD_Y, 240, CARD_H
    s = ""
    if state == "chosen": s += img("FX_Glow_01", x - 60, y - 50, w + 120, h + 100, "rgba(242,194,90,.45)", fit=False)
    s += panel(x, y, w, h, "#1a1f25" if state != "locked" else "#15181c", "Frame_Box_Medium_05_Variant_01", .14,
               GOLDF if state == "chosen" else "")
    # picture: the v1 card picture (game capture), bottom-trimmed by 20 px; lit low when locked
    sx, sy = v1pic(vi)
    qx, qy = v1pic(pic) if pic is not None else (sx, sy)   # picture stand-in (own look) when the armour is not earned
    px, py, pw, ph = x + 12, y + 12, 216, 336
    pst = LOWBY.get(name, LOW) if (state == "locked" and baked == "lit") else ""
    s += cap(V1S2, qx, qy, pw, ph, px, py, pw, ph, pst)
    if state == "locked": s += lockicon(x + w - 40, y + 40, 34)
    # the Loadout's socket medallion, cut from the game's own picker (via v1)
    d = 80
    s += icon("FX_Glow_01", x + w / 2, py + ph, d * 1.6, "rgba(0,0,0,.8)")
    if state == "chosen": s += icon("FX_Glow_01", x + w / 2, py + ph, d * 1.9, "rgba(242,194,90,.45)")
    mst = "filter:brightness(.6) saturate(.2);" if (state == "locked" and baked == "lit") else ""
    s += octo(V1S2, sx + 108, sy + 356, 80, x + w / 2 - d / 2, py + ph - d / 2, d, mst)
    ty = py + ph + d / 2 + 6
    s += text(name, x + 6, ty, w - 12, 44, 34, GOLD if state == "chosen" else (MUTED if state == "locked" else PARCH), "disp", "center", "white-space:nowrap;")
    ty += 48
    s += rule(x + 40, ty, w - 80, "#6d6458", 10)
    ty += 18
    if state == "locked":
        s += text(lock, x + 14, ty, w - 28, 96, 24, MUTED, "body", "center", "line-height:1.2;" + BAL, valign="top")
    elif kind == "strict":
        s += text(line, x + 14, ty, w - 28, 90, 24, PARCH, "body", "center", "line-height:1.2;" + BAL, valign="top")
    else:
        s += text(line, x + 10, ty, w - 20, 34, 26, GOLD if state == "chosen" else PARCH, "body", "center", "white-space:nowrap;")
    if state == "chosen":
        ly2 = ty + 40
        s += text("LOOK", x, ly2, w, 28, 24, BRONZE, "body", "center", "letter-spacing:2px;")
        ay = ly2 + 30
        # arrows sit on the card's side frames so the look's name keeps one row
        s += img("Button_Arrow_05_Left", x - 13, ay + 8, 23, 32)
        s += img("Button_Arrow_05_Right", x + w - 10, ay + 8, 23, 32)
        s += text(look, x + 18, ay, w - 36, 48, 24, PARCH, "body", "center", "white-space:nowrap;")
    # footer: Domain icon + word, bottom-aligned on every card
    fy = y + h - 58
    s += rule(x + 22, fy, w - 44, "#4d4a46", 10)
    fy += 12
    col = MUTED if state == "locked" else (INK[dom] if dom else BRONZE)
    if dom:
        ww = len(dom) * 13 + 36
        s += icon(DICON[dom], x + w / 2 - ww / 2 + 14, fy + 16, 28, col)
        s += text(dom, x + w / 2 - ww / 2 + 34, fy, ww, 32, 24, col, "body", "left", "white-space:nowrap;")
    else:
        s += text("No Domain" if kind == "plain" else "Hard loadout", x, fy, w, 32, 24, col, "body", "center", "letter-spacing:1px;")
    return s
def badge(cx, cy, size, ico, ink=PARCH):
    """Kit badge the picker draws from owned sprites: ring + recess + icon."""
    return icon("FX_Glow_01", cx, cy, size * 1.6, "rgba(0,0,0,.55)") + socket(cx, cy, size, ico, ink, fill="#10131a")
def kitband(mode):
    X, Y, W, H = 72, 800, 700, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    c1, c2, dv = X + 28, X + 406, X + 390
    s += img("Line_Horizontal_02", dv - 90, Y + H / 2 - 6, 180, 12, "#5a5d66", style="transform:rotate(90deg);")
    if mode == "plain":
        # GMSetupPicker.BuildDetail, plain branch: Weapon(hero) + SkillText("cleave") | YOUR SKILLS + slot sentence
        s += cap2("YOU BEGIN WITH", c1, Y + 24, dv - c1 - 20)
        s += badge(c1 + 44, Y + 140, 88, "Status_Attack_02")
        s += text("GREATSWORD", c1 + 100, Y + 74, 260, 46, 36, PARCH, "disp", "left", "white-space:nowrap;")
        s += text("You swing your weapon at nearby foes.", c1 + 100, Y + 122, 252, 96, 24, "#e6dcc2", "body", "left", BAL, valign="top")
        s += cap2("YOUR SKILLS", c2, Y + 24, X + W - 26 - c2)
        s += badge(c2 + 44, Y + 140, 88, "Sigil_06")
        s += text("No skill in hand. All six skill slots are your choice.", c2 + 100, Y + 92, 170, 120, 24, "#e6dcc2", "body", "left", BAL)
    else:   # Rimebound: Domain branch; badges are the picker's own (cut from the capture via v1)
        s += cap2("YOU BEGIN WITH", c1, Y + 24, dv - c1 - 20)
        s += icon("FX_Glow_01", c1 + 44, Y + 140, 150, "rgba(120,190,240,.25)")
        s += octo(V1S2, 148, 940, 92, c1, Y + 96, 88)
        s += text("RIME SWEEP", c1 + 100, Y + 74, 260, 46, 36, PARCH, "disp", "left", "white-space:nowrap;")
        s += text("A low sweep that Chills every foe it hits.", c1 + 100, Y + 122, 252, 96, 24, "#e6dcc2", "body", "left", BAL, valign="top")
        s += cap2("YOUR GREATSWORD", c2, Y + 24, X + W - 26 - c2)
        s += icon("FX_Glow_01", c2 + 44, Y + 120, 150, "rgba(120,190,240,.25)")
        s += octo(V1S2, 558, 940, 92, c2, Y + 76, 88)
        s += text("Your sword hits<br>Chill foes.", c2 + 100, Y + 84, 170, 76, 24, "#e6dcc2", "body", "left")
        fy = Y + 184
        s += icon(DICON["Frost"], c2 + 14, fy + 17, 28, INK["Frost"])
        s += text("Frost Paths", c2 + 36, fy, 140, 34, 24, INK["Frost"], "body", "left", "white-space:nowrap;")
        s += text("6 of 6", c2 + 160, fy, 100, 34, 24, GOLD, "body", "left", "white-space:nowrap;")
    return s
def runes(mode):
    X, Y, W, H = 788, 800, 440, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += cap2("RUNES", X + 26, Y + 24, W - 52)
    if mode == "none":
        s += text("No runes yet. Win them from Lords and Captains on the march.", X + 30, Y + 66, W - 60, 150, 24, MUTED, "body", "center", BAL)
        return s
    # HILT holds the Rune of the First Blow (Hex stone = Currency_Gem_02, RuneTabArt stones[1]); TIP is empty
    ry = Y + 66
    s += socket(X + 62, ry + 38, 66, "ICON_DarkFantasyMenus_Currency_Gem_02_Clean", INK["Hex"], fill="#10131a")
    s += text("HILT <i>·</i> <b>Rune of the First Blow</b>", X + 110, ry + 20, W - 130, 36, 24, BRONZE, "body", "left", "white-space:nowrap;")
    ry = Y + 150
    s += socket(X + 62, ry + 38, 66, None, fill="#10131a")
    s += text("TIP <i>· Empty</i>", X + 110, ry + 4, W - 130, 34, 24, BRONZE, "body", "left", "white-space:nowrap;")
    s += text("Socket a rune on the march.", X + 110, ry + 36, W - 130, 34, 24, MUTED, "body", "left", "white-space:nowrap;")
    return s
def difficulty():
    X, Y, W, H = 1244, 800, 604, 156
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += cap2("DIFFICULTY", X + 24, Y + 36, 200, tail=False)
    s += button(X + 206, Y + 22, 182, 52, "Night", state="focus", size=26)
    s += button(X + 400, Y + 22, 182, 52, "Storm", state="disabled", size=26, ico="Menu_Lock_Closed_01")
    s += text("Defeat the Pale Regent to open the Storm.", X + 24, Y + 88, W - 48, 40, 24, MUTED, "body", "center", "white-space:nowrap;")
    return s
def marchrow(summary):
    X, W = 1244, 604
    s = text(summary, X, 960, W, 34, 24, PARCH, "body", "center", "white-space:nowrap;")
    s += button(X, 996, W, 64, "MARCH", state="focus", size=34)
    return s
def step2(fname, states, looks, band, rune_mode, summary, pics={}):
    s = blurhall(.4, 9)
    s += topbar(2)
    s += cap2("LOADOUTS", 72, 94, 1264)
    s += cap2("HARD LOADOUTS", 1352, 94, 496)
    order = sorted(range(7), key=lambda i: states[i] == "chosen")   # chosen card last, so its glow sits on top
    for i in order:
        s += card(i, LOADOUTS[i], states[i], looks, pics.get(i))
    s += kitband(band) + runes(rune_mode) + difficulty() + marchrow(summary)
    page(fname + ".html", s, None, "Gravemarch - Loadout select v2 - " + fname)

if __name__ == "__main__":
    step1("v2_1_step1_first_launch")
    step2("v2_2_step2_first_launch", ["chosen"] + ["locked"] * 6, "Worn soldier", "plain", "none",
          f"{KM} · Oathsworn · Night")
    step2("v2_3_step2_mid", ["open", "chosen", "open", "locked", "locked", "open", "locked"], "Rimebound armour", "rime", "held",
          f"{KM} · Rimebound · Night", pics={2: 0})   # Headsman open, armour not earned: his own look (Oathsworn picture)
    open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "v2_a_used.txt"), "w").write("\n".join(sorted(USED)) + "\n")
