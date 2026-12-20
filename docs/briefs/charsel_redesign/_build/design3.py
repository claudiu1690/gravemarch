# Design 3, The Two Steps: HERO step (step 1) and SETUP step (step 2). Brief: docs/briefs/charsel_designs_2026-12-19.md
import os
from lib import *
from PIL import Image
CN = "Temp/charsel_now"
HALL = CN + "/hall/hall_knight_look0.png"
SA = CN + "/save2/setupaudit/"
RIME = SA + "setup_knight_unlocked_rimebound_1920x1080.png"
RED_ = SA + "setup_knight_locked_redmarshal_1920x1080.png"
HEAD = SA + "setup_knight_new_headsman_1280x720.png"
OATH = SA + "setup_knight_plain_oathsworn_1920x1080.png"
PEN = SA + "setup_knight_rule_open_penitent_1920x1080.png"
LONE = SA + "setup_knight_rule_locked_lonehand_1920x1080.png"

def cap(src, sx, sy, sw, sh, x, y, w, h, style=""):
    """Region (sx,sy,sw,sh) of a capture, given in 1920x1080 space, drawn into box (x,y,w,h)."""
    W, H = Image.open(path(src)).size
    k = W / 1920.0  # source pixels per 1080p pixel
    fx, fy = w / sw, h / sh
    return (f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;overflow:hidden;{style}\">"
            f"<div style=\"position:absolute;left:{-sx*fx:.1f}px;top:{-sy*fy:.1f}px;width:{1920*fx:.1f}px;height:{1080*fy:.1f}px;"
            f"background:url('{url(src)}') 0 0/100% 100% no-repeat;\"></div></div>")
OCT = "clip-path:polygon(29% 0,71% 0,100% 29%,100% 71%,71% 100%,29% 100%,0 71%,0 29%);"
def octo(src, cx, cy, s, x, y, d, style=""):
    """An octagon icon socket cut from a capture (centre cx,cy, size s) drawn at (x,y) size d."""
    return cap(src, cx - s / 2, cy - s / 2, s, s, x, y, d, d, OCT + style)
def blurhall(bright=.4, blur=9):
    # only the clean part of the hall capture (no baked UI), blurred and darkened
    return (cap(HALL, 100, 80, 1337, 752, -40, -24, 2000, 1125, f"filter:blur({blur}px) brightness({bright});")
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
        s += button(672, 24, 200, 56, "SETUP", state="disabled", size=26)
    else:
        s += button(440, 24, 320, 56, "HERO · Knight-Marshal", size=24)
        s += img("Sigil_Diamond_Medium_01", 768, 46, 12, 12, BRONZE)
        s += button(788, 24, 200, 56, "SETUP", state="focus", size=26)
    return s

# ---------------- Step 1: HERO ----------------
def hero_half(c, src_x, name, line, lords, setups, hover):
    X, Y, W, H = c - 300, 112, 600, 928
    s = ""
    if hover: s += img("FX_Glow_01", X - 90, Y - 70, W + 180, H + 140, "rgba(242,194,90,.42)", fit=False)
    s += window(X, Y, W, H, "#262b2e")
    if hover: s += nine("Frame_Box_Large_04", X - 22, Y - 22, W + 44, H + 44, .2, style=GOLDF)
    px, py, pw, ph = c - 240, Y + 32, 480, 640
    s += cap(HALL, src_x, 190, 480, 640, px, py, pw, ph)
    s += box(px, py, pw, ph, "", "background:linear-gradient(180deg,rgba(0,0,0,.25),rgba(0,0,0,0) 30%,rgba(0,0,0,0) 80%,rgba(0,0,0,.35));")
    s += nine("Frame_Box_Medium_05_Variant_01", px - 6, py - 6, pw + 12, ph + 12, .14, style=GOLDF if hover else "")
    ty = py + ph + 14
    s += text(name, X + 20, ty, W - 40, 76, 64, GOLD if hover else PARCH, "disp", "center", "letter-spacing:1px;")
    s += rule(c - 200, ty + 78, 400, BRONZE, 12)
    s += text(line, X + 40, ty + 94, W - 80, 64, 26, PARCH, "body", "center")
    my = ty + 174
    for i, (lab, val) in enumerate([("Lords beaten", lords), ("Setups open", setups)]):
        mx = c - 266 + i * 276
        s += panel(mx, my, 256, 56, "#181d24", "Frame_Box_Medium_23_Variant_01", .08, inset=3)
        s += text(f"{lab} <b>{val}</b>", mx, my, 256, 56, 24, PARCH, "body", "center", "white-space:nowrap;")
    return s
def step1():
    s = blurhall(.45, 8)
    s += topbar(1)
    s += hero_half(480, 400, "Knight-Marshal", "Fights in the thick of the crowd with a two-handed greatsword.", "3", "4 of 7", True)
    s += hero_half(1440, 1000, "Sorcerer", "Keeps his distance and kills with bolts and spells.", "0", "3 of 7", False)
    page("design3_step1.html", s, None, "Design 3 - The Two Steps - HERO step")

# ---------------- Step 2: SETUP ----------------
LOOKBOX = (1405, 205, 355, 585)   # the YOUR LOOK render (cloth + posed hero) in the setup picker captures
CARDS = [
    # name, picture capture, socket (capture, cx, cy, size), domain, ink, line, state
    ("Oathsworn", OATH, (RIME, 178, 295, 96), "No Domain", None, "Greatsword only", "open"),
    ("Rimebound", RIME, (RIME, 373, 295, 100), "Frost", "Frost", "Rime Sweep", "chosen"),
    ("Headsman", HEAD, (RIME, 569, 295, 96), "Hex", "Hex", "Marking Thrust", "open"),
    ("Red Marshal", RED_, (RIME, 765, 295, 96), "Blood", "Blood", "Finish any Blood Path with the Knight-Marshal.", "locked"),
    ("Gravebreaker", OATH, (RIME, 961, 295, 96), "Bone", "Bone", "Finish any Bone Path with the Knight-Marshal.", "locked"),
    ("The Penitent", PEN, (RIME, 1110, 243, 54), "Rule setup", None, "No flask. Each kill heals you a little.", "open"),
    ("The Lone Hand", LONE, (RIME, 1110, 400, 54), "Rule setup", None, "Finish both Paths of your main attack.", "locked"),
]
def cap2(label, x, y, w, color=BRONZE, size=24):
    """Caption: spaced bronze words, diamond, rule (width measured for LT Museum Bold caps)."""
    from PIL import ImageFont
    f = ImageFont.truetype(ROOT + "/Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold.ttf", size)
    tw = f.getlength(label) + len(label) * 1 + 6
    return (text(label, x, y, tw + 20, 30, size, color, "body", "left", "letter-spacing:1px;white-space:nowrap;")
            + img("Sigil_Diamond_Medium_01", x + tw + 8, y + 10, 11, 11, color) + rule(x + tw + 28, y + 9, max(20, w - tw - 28), color, 12))
def card(i, name, pic, sock, dword, dom, line, state):
    x = 72 + i * 256
    y = 90 if state == "chosen" else 110
    w, h = 240, 660
    s = ""
    if state == "chosen": s += img("FX_Glow_01", x - 60, y - 50, w + 120, h + 100, "rgba(242,194,90,.45)", fit=False)
    s += panel(x, y, w, h, "#1a1f25" if state != "locked" else "#15181c", "Frame_Box_Medium_05_Variant_01", .14,
               GOLDF if state == "chosen" else "")
    px, py, pw, ph = x + 12, y + 12, 216, 356
    lx, ly, lw, lh = LOOKBOX
    pst = "filter:brightness(.42) saturate(.55);" if state == "locked" else ""
    if name == "Gravebreaker": pst = "filter:brightness(.36) saturate(.25) sepia(.35);"
    s += cap(pic, lx, ly, lw, lh, px, py, pw, ph, pst)
    s += box(px, py, pw, ph, "", "background:linear-gradient(180deg,rgba(0,0,0,0) 68%,rgba(0,0,0,.6));")
    if state == "locked": s += lockicon(x + w - 40, y + 40, 34)
    # setup socket medallion, cut from the game's own picker
    sc, scx, scy, ss = sock
    d = 80
    s += icon("FX_Glow_01", x + w / 2, py + ph, d * 1.6, "rgba(0,0,0,.8)")
    if state == "chosen": s += icon("FX_Glow_01", x + w / 2, py + ph, d * 1.9, "rgba(242,194,90,.45)")
    s += octo(sc, scx, scy, ss, x + w / 2 - d / 2, py + ph - d / 2, d, "filter:brightness(.6);" if state == "locked" else "")
    ty = py + ph + d / 2 + 6
    s += text(name, x + 6, ty, w - 12, 44, 34, GOLD if state == "chosen" else (MUTED if state == "locked" else PARCH), "disp", "center", "white-space:nowrap;")
    ty += 48
    s += rule(x + 40, ty, w - 80, "#6d6458", 10)
    ty += 18
    if state == "locked" or name == "The Penitent":
        s += text(line, x + 14, ty, w - 28, 90, 24, MUTED if state == "locked" else PARCH, "body", "center", "line-height:1.2;", valign="top")
    else:
        s += text(line, x + 10, ty, w - 20, 34, 26, GOLD if state == "chosen" else PARCH, "body", "center", "white-space:nowrap;")
    if state == "chosen":
        ly2 = ty + 40
        s += text("LOOK", x, ly2, w, 28, 24, BRONZE, "body", "center", "letter-spacing:2px;")
        ay = ly2 + 30
        s += img("Button_Arrow_05_Left", x + 14, ay + 4, 32, 42)
        s += img("Button_Arrow_05_Right", x + w - 46, ay + 4, 32, 42)
        s += text("Rimebound armour", x + 48, ay, w - 96, 50, 24, PARCH, "body", "center", "line-height:1.02;")
    # footer: Domain icon + word, bottom-aligned on every card
    fy = y + h - 58
    s += rule(x + 22, fy, w - 44, "#4d4a46", 10)
    fy += 12
    col = MUTED if state == "locked" else (INK[dom] if dom else BRONZE)
    if dom:
        ww = len(dword) * 13 + 36
        s += icon(DICON[dom], x + w / 2 - ww / 2 + 14, fy + 16, 28, col)
        s += text(dword, x + w / 2 - ww / 2 + 34, fy, ww, 32, 24, col, "body", "left", "white-space:nowrap;")
    else:
        s += text(dword, x, fy, w, 32, 24, col, "body", "center", "letter-spacing:1px;")
    return s
def detail():
    X, Y, W, H = 72, 800, 820, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    c1, c2 = X + 30, X + 440
    s += cap2("YOU BEGIN WITH", c1, Y + 24, 364)
    s += icon("FX_Glow_01", c1 + 46, Y + 140, 150, "rgba(120,190,240,.25)")
    s += octo(RIME, 632, 722, 92, c1, Y + 94, 92)
    s += text("RIME SWEEP", c1 + 108, Y + 74, 260, 46, 36, PARCH, "disp", "left", "white-space:nowrap;")
    s += text("A low sweep that Chills every foe it hits.", c1 + 108, Y + 122, 256, 96, 24, "#e6dcc2", "body", "left", valign="top")
    s += img("Line_Horizontal_02", X + 412 - 90, Y + H / 2 - 6, 180, 12, "#5a5d66", style="transform:rotate(90deg);")
    s += cap2("YOUR GREATSWORD", c2, Y + 24, 350)
    s += icon("FX_Glow_01", c2 + 46, Y + 140, 150, "rgba(120,190,240,.25)")
    s += octo(RIME, 632, 905, 92, c2, Y + 94, 92)
    s += text("Your sword hits<br>Chill foes.", c2 + 108, Y + 96, 240, 90, 24, "#e6dcc2", "body", "left")
    return s
def runes():
    X, Y, W, H = 920, 800, 480, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += cap2("RUNES", X + 26, Y + 24, W - 52)
    rows = [("HILT SOCKET", "Echo", "The strike repeats<br>0.4 s later at 60%.", True),
            ("TIP SOCKET", "Empty", "Win runes from Captains<br>on the march.", False)]
    for i, (lab, nm, ln, full) in enumerate(rows):
        ry = Y + 60 + i * 86
        s += socket(X + 54, ry + 40, 58, "ICON_DarkFantasyMenus_Currency_Rune_01_Clean" if full else None, GOLD, fill="#10131a")
        s += text(lab, X + 96, ry, 170, 28, 24, BRONZE, "body", "left", "letter-spacing:1px;white-space:nowrap;line-height:1.1;")
        s += text(nm, X + 270, ry, 180, 28, 24, GOLD if full else MUTED, "body", "left", "white-space:nowrap;line-height:1.1;")
        s += text(ln, X + 96, ry + 28, W - 116, 56, 24, "#e6dcc2" if full else MUTED, "body", "left", "line-height:1.1;", valign="top")
    return s
def difficulty():
    X, Y, W, H = 1430, 784, 418, 168
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += cap2("DIFFICULTY", X + 22, Y + 20, W - 44)
    s += button(X + 14, Y + 54, 190, 52, "Night", state="focus", size=26)
    s += button(X + W - 204, Y + 54, 190, 52, "Storm", state="disabled", size=26, ico="Menu_Lock_Closed_01")
    s += text("Defeat the Pale Regent<br>to open the Storm.", X + 24, Y + 108, W - 48, 54, 24, MUTED, "body", "center", "line-height:1.1;")
    return s
def step2():
    s = blurhall(.4, 9)
    s += topbar(2)
    for i, c in enumerate(CARDS):
        if c[6] != "chosen": s += card(i, *c)
    for i, c in enumerate(CARDS):
        if c[6] == "chosen": s += card(i, *c)
    s += detail() + runes() + difficulty()
    s += button(1430, 964, 418, 78, "MARCH", state="focus", size=36)
    page("design3_step2.html", s, None, "Design 3 - The Two Steps - SETUP step")

if __name__ == "__main__":
    step1(); step2()
    open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "design3_used.txt"), "w").write("\n".join(sorted(USED)) + "\n")
