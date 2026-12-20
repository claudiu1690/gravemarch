# Design 4, The War Roll: fourteen build cards on two shelves + one detail panel (charsel_designs_2026-12-19.md, section 4).
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

C = "Temp/charsel_now/save2/setupaudit/"
HALL = "Temp/charsel_now/hall/hall_knight_look0.png"
K_RIME = C + "setup_knight_unlocked_rimebound_1920x1080.png"
K_RED = C + "setup_knight_locked_redmarshal_1920x1080.png"
K_PEN = C + "setup_knight_rule_open_penitent_1920x1080.png"
K_OATH = C + "setup_knight_plain_oathsworn_1920x1080.png"
K_LONE = C + "setup_knight_rule_locked_lonehand_1920x1080.png"
S_OPEN = C + "setup_sorcerer_open_1920x1080.png"
S_UNB = C + "setup_sorcerer_plain_unbound_1920x1080.png"
S_WIN = C + "setup_sorcerer_locked_wintersworn_1920x1080.png"
S_TIDE = C + "setup_sorcerer_unlocked_tidecaller_1920x1080.png"
S_PEN = C + "setup_sorcerer_rule_open_penitent_1920x1080.png"
S_LONE = C + "setup_sorcerer_rule_locked_lonehand_1920x1080.png"

def cap(src, sx, sy, sw, sh, x, y, w, h, style="", mask=""):
    """Region (sx,sy,sw,sh) of a 1920x1080 game capture, drawn into (x,y,w,h)."""
    kx, ky = w / sw, h / sh
    return (f"<div style=\"position:absolute;left:{x:.1f}px;top:{y:.1f}px;width:{w:.1f}px;height:{h:.1f}px;"
            f"background:url('{url(src)}') {-sx*kx:.1f}px {-sy*ky:.1f}px/{1920*kx:.1f}px {1080*ky:.1f}px no-repeat;{mask}{style}\"></div>")
ROUND = "-webkit-mask:radial-gradient(circle closest-side,#000 86%,transparent 97%);"
def octo(src, cx, cy, r, x, y, size, style=""):
    """The game's own octagon setup/skill socket, cropped round from a capture."""
    return cap(src, cx - r, cy - r, 2 * r, 2 * r, x, y, size, size, style, ROUND)

# hero pictures: the YOUR LOOK panel of the setup picker (hero on the setup's cloth). 0.52 scale -> hero ~205 px.
PIC = (1440, 318, 330, 444)   # source box, 1920x1080 space
LOW = "filter:brightness(.5) saturate(.45);"
LOCKLOW = "filter:brightness(.5) saturate(.35);"

def card(x, y, name, skill, pic, oct_, state="open", ink=PARCH, chosen=False):
    w, h = 180, 380
    locked = state == "locked"
    s = ""
    if chosen:
        s += img("FX_Glow_01", x - 70, y - 60, w + 140, h + 120, "rgba(242,194,90,.75)", fit=False)
    s += panel(x, y, w, h, "#3a2a12" if chosen else "#161b21", "Frame_Box_Medium_05_Variant_01", .13, GOLDF if chosen else (DIMF if locked else ""), inset=5)
    # picture 168 x 228
    px, py, pw, ph = x + 6, y + 6, 168, 228
    s += cap(pic[0], *PIC, px, py, pw, ph, LOW if locked else "")
    s += box(px, py + ph - 40, pw, 40, "", "background:linear-gradient(transparent,rgba(10,12,15,.7));")
    # the game's own setup socket, top left of the picture
    s += octo(oct_[0], oct_[1], oct_[2], oct_[3], px + 4, py + 4, 54, LOCKLOW if locked else "")
    if locked:
        s += socket(px + pw - 26, py + 26, 44, fill="#0f1115")
        s += icon("Menu_Lock_Closed_01", px + pw - 26, py + 25, 22, PARCH)
    s += rule(x + 14, y + 236, w - 28, "#c9a35a" if chosen else "#6b6e75", 10)
    s += text(name, x + 6, y + 250, w - 12, 40, 28, (GOLD if chosen else (MUTED if locked else PARCH)), "disp", "center", "white-space:nowrap;")
    s += text(skill, x + 10, y + 294, w - 20, 64, 24, (MUTED if locked else ink), "body", "center", "line-height:1.18;", "top")
    return s

def shelf_head(y, hero, lords):
    return (text(hero, 40, y - 6, 400, 50, 40, PARCH, "disp", "left", "white-space:nowrap;letter-spacing:1px;")
            + text(lords, 40 + (322 if hero == "Knight-Marshal" else 190), y, 300, 44, 24, BRONZE, "body", "left", "letter-spacing:1px;"))

def bust(src, cx, cy, half, x, y, size, state="open", style=""):
    s = ""
    if state == "worn":
        s += img("FX_Glow_01", x - 26, y - 26, size + 52, size + 52, "rgba(242,194,90,.5)", fit=False)
    s += cap(src, cx - half, cy - half, 2 * half, 2 * half, x + 4, y + 4, size - 8, size - 8, style)
    fr = GOLDF if state == "worn" else (DIMF if state == "locked" else "")
    s += nine("Frame_Box_Medium_05_Variant_01", x, y, size, size, .09, style=fr)
    if state == "locked":
        s += socket(x + size - 16, y + 16, 34, fill="#0f1115") + icon("Menu_Lock_Closed_01", x + size - 16, y + 15, 17, PARCH)
    return s

from PIL import ImageFont
_MF = ImageFont.truetype(ROOT + "/Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold.ttf", 24)
def cap24(label, x, y, w, color=BRONZE):
    """Section caption (24 px, bronze, spaced) + diamond + rule, widths measured with the real font."""
    tw = _MF.getlength(label) + len(label) * 1 + 10
    s = text(label, x, y, w, 30, 24, color, "body", "left", "letter-spacing:1px;white-space:nowrap;")
    if w - tw > 40:
        s += img("Sigil_Diamond_Medium_01", x + tw + 4, y + 10, 11, 11, color) + rule(x + tw + 24, y + 9, w - tw - 24, color, 12)
    return s

def war_roll():
    # backdrop: the Muster Hall, blurred and darkened (its baked-in UI is blurred away and covered by the window)
    s = (f"<div style=\"position:absolute;left:-40px;top:-40px;width:2000px;height:1160px;background:url('{url(HALL)}') 40px 40px/1920px 1080px no-repeat;"
         f"filter:blur(18px) brightness(.45);\"></div>")
    s += dim(.35)
    s += window(22, 16, 1876, 1050)
    # top row
    s += button(28, 20, 170, 52, "BACK", size=24, ico="Button_Arrow_05_Left")
    s += button(210, 20, 200, 52, "DEEDS", size=24, ico="Menu_Trophy_01")

    # ---- shelf 1: Knight-Marshal ----
    s += shelf_head(92, "Knight-Marshal", "Lords beaten 3")
    FR, BL, HX, BN = INK["Frost"], "#da8da3", "#b9a3e8", INK["Bone"]
    ko = K_PEN   # banner sockets from a capture with no banner chosen
    k = [("Oathsworn", "Greatsword only", (K_OATH,), (ko, 178, 295, 50), "open", GOLD),
         ("Rimebound", "Rime Sweep", (K_RIME,), (K_RIME, 373, 295, 50), "open", FR),
         ("Headsman", "Marking Thrust", (K_OATH,), (ko, 570, 295, 50), "open", HX),
         ("Red Marshal", "Rending Flurry", (K_RED,), (ko, 765, 295, 50), "locked", BL),
         ("Gravebreaker", "Bonebreaker", (K_OATH,), (ko, 962, 295, 50), "locked", BN),
         ("The Penitent", "Rule setup", (K_PEN,), (K_RIME, 1110, 243, 30), "open", GOLD),
         ("The Lone Hand", "Rule setup", (K_LONE,), (K_RIME, 1110, 400, 30), "locked", GOLD)]
    for i, (n, sk, pic, oc, st, ink) in enumerate(k):
        s += card(40 + i * 188, 140, n, sk, pic, oc, st, ink, chosen=(n == "Rimebound"))

    # ---- shelf 2: Sorcerer ----
    s += shelf_head(560, "Sorcerer", "Lords beaten 0")
    so = S_PEN
    sc = [("Unbound", "Staff Bolt only", (S_UNB,), (so, 178, 295, 50), "open", GOLD),
          ("Winter-Sworn", "Hoarfrost Field", (S_WIN,), (so, 373, 295, 50), "locked", FR),
          ("Witch-Marked", "Witchmark", (S_OPEN,), (so, 570, 295, 50), "locked", HX),
          ("Tide-Caller", "Red Tide", (S_TIDE,), (so, 765, 295, 50), "open", BL),
          ("Bone-Reader", "Charnel Skull", (S_OPEN,), (so, 962, 295, 50), "locked", BN),
          ("The Penitent", "Rule setup", (S_PEN,), (S_TIDE, 1110, 243, 30), "open", GOLD),
          ("The Lone Hand", "Rule setup", (S_LONE,), (S_TIDE, 1110, 400, 30), "locked", GOLD)]
    for i, (n, sk, pic, oc, st, ink) in enumerate(sc):
        s += card(40 + i * 188, 608, n, sk, pic, oc, st, ink)

    # ---- detail panel ----
    PX, PY, PW, PH = 1380, 40, 500, 1012
    s += panel(PX, PY, PW, PH, "#151a20", "Frame_Box_Medium_05_Variant_01", .16, inset=7)
    X, W = 1408, 446
    s += text("Rimebound", X, 58, W, 64, 52, PARCH, "disp", "left", "letter-spacing:1px;")
    s += icon(DICON["Frost"], X + 13, 138, 26, FR) + text("Knight-Marshal · <span style='color:%s;display:inline'>Frost</span>" % FR, X + 34, 122, W - 34, 32, 24, PARCH)
    # LOOK
    lw = _MF.getlength("LOOK") + 14
    s += (text("LOOK", X, 170, 100, 30, 24, BRONZE, "body", "left", "letter-spacing:1px;") + img("Sigil_Diamond_Medium_01", X + lw + 4, 180, 11, 11, BRONZE)
          + text("Rimebound armour", X + lw + 26, 170, W - lw - 26, 30, 24, PARCH, "body", "left", "white-space:nowrap;"))
    ty, ts, gap = 208, 82, (W - 5 * 82) / 4
    bx = [X + i * (ts + gap) for i in range(5)]
    s += bust(K_OATH, 1592, 452, 92, bx[0], ty, ts)                                          # Worn soldier
    s += bust(K_OATH, 1592, 452, 92, bx[1], ty, ts, style="filter:saturate(.25) brightness(.82) contrast(1.12);")  # Knight (stand-in)
    s += bust(K_OATH, 1592, 452, 92, bx[2], ty, ts, "locked", "filter:brightness(.14) saturate(0);")    # Dark knight
    s += bust(K_OATH, 1592, 452, 92, bx[3], ty, ts, "locked", "filter:brightness(.14) saturate(0);")    # Grave champion
    s += bust(K_RIME, 1592, 448, 92, bx[4], ty, ts, "worn")                                   # Rimebound armour
    s += text("<i>Locked:</i> Beat 8 Lords · Beat 20 Lords", X, 298, W, 30, 24, MUTED, "body", "left", "white-space:nowrap;")
    # KIT
    s += cap24("YOU BEGIN WITH", X, 344, W)
    s += img("FX_Glow_01", X - 18, 362, 112, 112, "rgba(143,215,255,.35)", fit=False)
    s += octo(K_RIME, 632, 722, 52, X, 382, 76)
    s += text("Rime Sweep", X + 92, 376, W - 92, 40, 32, PARCH, "disp", "left")
    s += text("A low sweep that Chills every foe it hits.", X + 92, 414, W - 92, 62, 24, PARCH, "body", "left", "line-height:1.2;", "top")
    s += cap24("YOUR GREATSWORD", X, 488, W)
    s += octo(K_RIME, 632, 905, 52, X + 6, 524, 64)
    s += text("Your sword hits Chill foes.", X + 92, 524, W - 92, 64, 24, PARCH)
    # armour progress
    s += icon(DICON["Frost"], X + 13, 616, 26, FR) + text("Frost Paths", X + 34, 600, 260, 32, 24, FR)
    s += text("6 of 6", X + W - 120, 600, 120, 32, 24, GOLD, "body", "right")
    s += nine("Frame_Bar_Small_01_Background", X, 638, W, 14, .1, "#0e1116", slices=(40, 40, 40, 40))
    s += nine("Frame_Bar_Small_01_Background", X + 2, 640, W - 4, 10, .08, FR, slices=(40, 40, 40, 40))
    # RUNES
    s += cap24("RUNES", X, 670, W)
    s += socket(X + 28, 734, 56, "Currency_Rune_01", GOLD, fill="#15120f")
    s += text("HILT SOCKET · <b>Echo</b>", X + 62, 706, W - 62, 30, 24, BRONZE, "body", "left", "letter-spacing:.5px;white-space:nowrap;")
    s += text("The strike repeats 0.4 s later at 60%.", X + 62, 736, W - 62, 30, 24, PARCH, "body", "left", "white-space:nowrap;")
    s += socket(X + 28, 808, 56, fill="#15120f")
    s += text("TIP SOCKET · <span style='color:%s;display:inline'>Empty</span>" % PARCH, X + 62, 780, W - 62, 30, 24, BRONZE, "body", "left", "letter-spacing:.5px;white-space:nowrap;")
    s += text("Win runes from Captains on the march.", X + 62, 810, W - 62, 30, 24, MUTED, "body", "left", "white-space:nowrap;letter-spacing:-.4px;")
    # DIFFICULTY
    s += text("DIFFICULTY", X, 872, 160, 52, 24, BRONZE, "body", "left", "letter-spacing:1px;")
    s += button(X + 154, 872, 142, 52, "Night", state="focus", size=24)
    s += button(X + 304, 872, 142, 52, "Storm", state="disabled", size=24, ico="Menu_Lock_Closed_01")
    s += text("Defeat the Pale Regent to open the Storm.", X, 928, W, 30, 24, MUTED, "body", "left", "white-space:nowrap;")
    # MARCH
    s += button(X, 974, W, 66, "MARCH", state="focus", size=34)
    page("design4_war_roll.html", s, None, "Design 4 - The War Roll")
    open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "design4_used.txt"), "w").write("\n".join(sorted(USED)) + "\n")

if __name__ == "__main__": war_roll()
