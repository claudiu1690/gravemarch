# Design 3 v2, screens 7 and 8: step 2 (LOADOUT) in running mode, and in start-anew mode with the confirm dialog up.
# Spec: docs/briefs/charsel_design3_v2_2026-12-19.md (sec. 3, 4-7). Started as a copy of design3.py (the approved v1).
# Run: python _build/v2_c.py, then render v2_7_step2_continue / v2_8_step2_start_anew with Edge (see render.sh).
#
# The Temp/charsel_now captures were wiped when Unity restarted (Temp is rebuilt on launch), so every hero picture,
# Loadout medallion and kit octagon here is cut 1:1 out of the approved v1 render (design3_step2.png), which was drawn
# from those captures. prep() writes the cut pieces to _build/v2_c_*.png. The hall backdrop is the real hall capture
# kept in docs/briefs/deeds_visuals/_build/backdrops/hall.png.
import os
import numpy as np
from lib import *
from PIL import Image, ImageFilter, ImageDraw

B = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/") + "/"
V1 = OUT + "/design3_step2.png"
HALL = "docs/briefs/deeds_visuals/_build/backdrops/hall.png"

def cap(src, sx, sy, sw, sh, x, y, w, h, style=""):
    """Region (sx,sy,sw,sh) of a 1920x1080 capture drawn into box (x,y,w,h)."""
    fx, fy = w / sw, h / sh
    return (f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;overflow:hidden;{style}\">"
            f"<div style=\"position:absolute;left:{-sx*fx:.1f}px;top:{-sy*fy:.1f}px;width:{1920*fx:.1f}px;height:{1080*fy:.1f}px;"
            f"background:url('{url(src)}') 0 0/100% 100% no-repeat;\"></div></div>")
OCT = "clip-path:polygon(29% 0,71% 0,100% 29%,100% 71%,71% 100%,29% 100%,0 71%,0 29%);"
def pimg(p, x, y, w, h, style=""):
    return img(p, x, y, w, h, style=style, fit=False)
def blurhall(bright=.4, blur=9):
    return (cap(HALL, 100, 80, 1337, 752, -40, -24, 2000, 1125, f"filter:blur({blur}px) brightness({bright});")
            + img("Background_Vignette_01", 0, 0, 1920, 1080, "rgba(0,0,0,.7)", fit=False))

# ---------------- prep: cut the v1 pieces (1:1, no scaling) ----------------
CX = lambda i: 72 + i * 256          # v1 card x
PIC = (216, 356)
def v1pic_box(i, chosen=False):
    x, y = CX(i) + 12, (90 if chosen else 110) + 12
    return (x, y, x + PIC[0], y + PIC[1])
def v1oct_box(i, chosen=False):
    cx, cy = CX(i) + 120, (90 if chosen else 110) + 12 + 356
    return (cx - 40, cy - 40, cx + 40, cy + 40)
def undo_glow(a, cx, cy, size, rgb, alpha):
    """Remove one icon('FX_Glow_01', cx, cy, size, rgba(rgb, alpha)) layer from array a (out = prev(1-k) + rgb k)."""
    g = Image.open(path("FX_Glow_01")).convert("RGBA").getchannel("A").resize((size, size), Image.BILINEAR)
    k = np.zeros(a.shape[:2]); x0, y0 = int(cx - size / 2), int(cy - size / 2)
    gx0, gy0 = max(0, -x0), max(0, -y0); x0c, y0c = max(0, x0), max(0, y0)
    gw, gh = min(size - gx0, a.shape[1] - x0c), min(size - gy0, a.shape[0] - y0c)
    k[y0c:y0c + gh, x0c:x0c + gw] = np.asarray(g).astype(float)[gy0:gy0 + gh, gx0:gx0 + gw] / 255 * alpha
    return np.clip((a - k[..., None] * np.array(rgb, float)) / (1 - k[..., None]), 0, 255)
def own_on_cloth(pic, hue_deg, sat_k, val_k):
    """His own look on another Loadout's cloth: keep the figure, turn the plain start's cloth to that Loadout's colour."""
    a = np.asarray(pic).astype(float)
    m = Image.fromarray(((a.mean(2) > 48) * 255).astype("uint8")).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    inv = m.point(lambda v: 0 if v > 127 else 255)
    for seed in [(2, 2), (213, 2), (2, 300), (213, 300), (108, 2)]:
        if inv.getpixel(seed) == 255: ImageDraw.floodfill(inv, seed, 128)
    fig = Image.fromarray((~(np.asarray(inv) == 128) * 255).astype("uint8")).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(1.2))
    w = 1 - np.asarray(fig).astype(float) / 255
    hsv = np.asarray(pic.convert("HSV")).astype(float)
    h2 = (hsv[..., 0] + hue_deg / 360 * 255) % 255
    rec = np.asarray(Image.fromarray(np.stack([h2, hsv[..., 1] * sat_k, np.clip(hsv[..., 2] * val_k, 0, 255)], 2).astype("uint8"), "HSV").convert("RGB")).astype(float)
    return Image.fromarray((a * (1 - w[..., None]) + rec * w[..., None]).astype("uint8"))
def prep():
    im = Image.open(V1).convert("RGB")
    names = ["oath", "rime", "head", "red", "grave", "pen", "lone"]
    for i, n in enumerate(names):
        ch = n == "rime"
        im.crop(v1pic_box(i, ch)).save(B + f"v2_c_pic_{n}.png")
        im.crop(v1oct_box(i, ch)).save(B + f"v2_c_oct_{n}.png")
    # Rimebound was the chosen card in v1: take its gold medallion glow back out so it can stand unchosen.
    x0, y0, _, _ = v1pic_box(1, True)
    a = np.asarray(im).astype(float)
    a = undo_glow(a, CX(1) + 120, 90 + 12 + 356, 152, (242, 194, 90), .45)
    Image.fromarray(a.astype("uint8")).crop(v1pic_box(1, True)).save(B + "v2_c_pic_rime.png")
    # His own look on the Headsman's violet cloth (the hue/sat/value step measured from the two v1 cloths).
    own_on_cloth(im.crop(v1pic_box(0)), 231, .72, 1.1).save(B + "v2_c_pic_own_hex.png")
    # Kit band octagons: Rime Sweep and the Frost sword sentence (v1 detail band, 92 px).
    im.crop((102, 894, 194, 986)).save(B + "v2_c_kit_rimesweep.png")
    sw = im.crop((512, 894, 604, 986)); sw.save(B + "v2_c_kit_sword_frost.png")
    hsv = np.asarray(sw.convert("HSV")).astype(float)   # the same badge in the Hex ink, as the picker tints it
    hsv[..., 0] = (hsv[..., 0] + 64 / 360 * 255) % 255
    Image.fromarray(hsv.astype("uint8"), "HSV").convert("RGB").save(B + "v2_c_kit_sword_hex.png")

# ---------------- shared pieces ----------------
def cap2(label, x, y, w, color=BRONZE, size=24, extra=None):
    """Caption: spaced bronze words (+ optional parchment clause), diamond, rule."""
    from PIL import ImageFont
    f = ImageFont.truetype(ROOT + "/Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold.ttf", size)
    tw = f.getlength(label) + len(label) * 1 + 6
    s = text(label, x, y, tw + 20, 30, size, color, "body", "left", "letter-spacing:1px;white-space:nowrap;")
    if extra:
        ew = f.getlength(extra) + 6
        s += text(extra, x + tw + 2, y, ew + 10, 30, size, PARCH, "body", "left", "white-space:nowrap;")
        tw += ew + 4
    s += img("Sigil_Diamond_Medium_01", x + tw + 8, y + 10, 11, 11, color)
    return s + (rule(x + tw + 28, y + 9, w - tw - 28, color, 12) if w - tw - 28 >= 48 else "")
def button2(x, y, w, h, label, state="normal", size=24):
    """lib.button with a narrower inner pad (h*.32), for the 220 px second button."""
    s = ""
    if state == "focus": s += img("FX_Glow_01", x - 50, y - 30, w + 100, h + 60, "rgba(242,194,90,.42)", fit=False)
    fill = {"normal": "#1c232b", "focus": "#4a3513"}[state]
    sc = h / 377.0
    s += nine("Frame_Bar_Large_17_Background", x + 5, y + 4, w - 10, h - 8, sc, fill)
    s += nine("Frame_Bar_Large_17", x, y, w, h, sc, style=GOLDF if state == "focus" else "")
    col = "#fff3cf" if state == "focus" else PARCH
    return s + text(label, x + h * .32, y, w - h * .64, h, size, col, "body", "center", "white-space:nowrap;")
def topbar():
    s = button(28, 24, 170, 56, "BACK", size=26)
    s += button(210, 24, 200, 56, "DEEDS", size=26, ico="Menu_Trophy_01")
    s += button(440, 24, 320, 56, "HERO · Knight-Marshal", size=24)
    s += img("Sigil_Diamond_Medium_01", 768, 46, 12, 12, BRONZE)
    s += button(788, 24, 170, 56, "LOADOUT", state="focus", size=26)
    return s

# ---------------- the seven Loadout cards ----------------
KM = "<nobr>Knight-Marshal.</nobr>"
CARDS = {  # key: name, picture, medallion, foot word, domain, line, kind
    "oath": ("Oathsworn", "oath", "oath", "No Domain", None, "Greatsword only", "open"),
    "rime": ("Rimebound", "rime", "rime", "Frost", "Frost", "Rime Sweep", "open"),
    "head": ("Headsman", "own_hex", "head", "Hex", "Hex", "Marking Thrust", "open"),
    "red": ("Red Marshal", "red", "red", "Blood", "Blood", f"Finish any Blood Path with the {KM}", "locked"),
    "grave": ("Gravebreaker", "grave", "grave", "Bone", "Bone", f"Finish any Bone Path with the {KM}", "locked"),
    "pen": ("The Penitent", "pen", "pen", "Hard loadout", None, "No flask. Each kill heals you a little.", "open"),
    "lone": ("The Lone Hand", "lone", "lone", "Hard loadout", None, "Finish both Paths of your main attack.", "locked"),
}
ORDER = ["oath", "rime", "head", "red", "grave", "pen", "lone"]
CY, CH = 130, 640
def card(i, key, chosen, look):
    name, pic, oct_, dword, dom, line, kind = CARDS[key]
    x, y, w, h = 72 + i * 256, CY, 240, CH
    long_line = kind == "locked" or dword == "Hard loadout"
    s = ""
    if chosen: s += img("FX_Glow_01", x - 60, y - 50, w + 120, h + 100, "rgba(242,194,90,.45)", fit=False)
    s += panel(x, y, w, h, "#1a1f25" if kind != "locked" else "#15181c", "Frame_Box_Medium_05_Variant_01", .14,
               GOLDF if chosen else "")
    px, py = x + 12, y + 12
    s += pimg(B + f"v2_c_pic_{pic}.png", px, py, 216, 356)      # 1:1; locked pictures carry their v1 dim + padlock
    d = 80; mx, my = x + w / 2 - d / 2, py + 356 - d / 2
    if chosen: s += icon("FX_Glow_01", x + w / 2, py + 356, d * 1.9, "rgba(242,194,90,.45)")
    s += pimg(B + f"v2_c_oct_{oct_}.png", mx, my, d, d, OCT)
    ty = py + 356 + d / 2 + 4
    s += text(name, x + 6, ty, w - 12, 40, 34, GOLD if chosen else (MUTED if kind == "locked" else PARCH), "disp", "center", "white-space:nowrap;")
    ty += 42
    s += rule(x + 40, ty, w - 80, "#6d6458", 10)
    ty += 14
    if long_line:
        s += text(line, x + 14, ty, w - 28, 96, 24, MUTED if kind == "locked" else PARCH, "body", "center", "line-height:1.2;", valign="top")
    else:
        s += text(line, x + 10, ty, w - 20, 32, 26, GOLD if chosen else PARCH, "body", "center", "white-space:nowrap;")
    if chosen:
        ly = ty + 34
        s += text("LOOK", x, ly, w, 26, 24, BRONZE, "body", "center", "letter-spacing:2px;")
        ay = ly + 28
        s += img("Button_Arrow_05_Left", x + 14, ay + 5, 32, 42)
        s += img("Button_Arrow_05_Right", x + w - 46, ay + 5, 32, 42)
        s += text(look, x + 48, ay, w - 96, 52, 24, PARCH, "body", "center", "line-height:1.02;")
    fy = y + h - 54
    s += rule(x + 22, fy, w - 44, "#4d4a46", 10)
    fy += 12
    col = MUTED if kind == "locked" else (INK[dom] if dom else BRONZE)
    if dom:
        ww = len(dword) * 13 + 36
        s += icon(DICON[dom], x + w / 2 - ww / 2 + 14, fy + 16, 28, col)
        s += text(dword, x + w / 2 - ww / 2 + 34, fy, ww, 32, 24, col, "body", "left", "white-space:nowrap;")
    else:
        s += text(dword, x, fy, w, 32, 24, col, "body", "center", "letter-spacing:1px;")
    return s
def cards(chosen_key, look):
    s = cap2("LOADOUTS", 72, 96, 4 * 256 + 240) + cap2("HARD LOADOUTS", 72 + 5 * 256, 96, 256 + 240)
    for i, k in enumerate(ORDER):
        if k != chosen_key: s += card(i, k, False, look)
    s += card(ORDER.index(chosen_key), chosen_key, True, look)
    return s

# ---------------- bottom row ----------------
def kitband(skill_oct, skill, skill_text, sword_oct, sword_text, glow, foot=None):
    X, Y, W, H = 72, 800, 700, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    c1, c2, d = X + 26, X + 366, 84
    s += cap2("YOU BEGIN WITH", c1, Y + 24, 312)
    s += icon("FX_Glow_01", c1 + d / 2, Y + 76 + d / 2, 140, glow)
    s += pimg(B + skill_oct, c1, Y + 76, d, d, OCT)
    s += text(skill, c1 + d + 14, Y + 62, 238, 46, 36 if len(skill) < 12 else 32, PARCH, "disp", "left", "white-space:nowrap;")
    s += text(skill_text, c1 + d + 14, Y + 110, 212, 110, 24, "#e6dcc2", "body", "left", "line-height:1.15;", valign="top")
    s += img("Line_Horizontal_02", X + 352 - 90, Y + H / 2 - 6, 180, 12, "#5a5d66", style="transform:rotate(90deg);")
    s += cap2("YOUR GREATSWORD", c2, Y + 24, 308)
    s += icon("FX_Glow_01", c2 + d / 2, Y + 76 + d / 2, 140, glow)
    s += pimg(B + sword_oct, c2, Y + 76, d, d, OCT)
    s += text(sword_text, c2 + d + 14, Y + 66, 206, 120, 24, "#e6dcc2", "body", "left", "line-height:1.15;")
    if foot:
        s += rule(c2 + d + 14, Y + 186, 200, "#4d4a46", 10)
        s += text(foot, c2 + d + 14, Y + 194, 216, 30, 24, GOLD, "body", "left", "white-space:nowrap;")
    return s
def runes(extra=None):
    X, Y, W, H = 788, 800, 440, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += cap2("RUNES" + (" ·" if extra else ""), X + 26, Y + 24, W - 52, extra=extra)
    ry = Y + 66
    s += socket(X + 56, ry + 28, 58, "Status_Targeted_01", INK["Hex"], fill="#10131a")
    s += text("HILT", X + 98, ry, 70, 56, 24, BRONZE, "body", "left", "letter-spacing:1px;white-space:nowrap;")
    s += text("Rune of the First Blow", X + 172, ry, W - 190, 56, 24, GOLD, "body", "left", "white-space:nowrap;")
    ry = Y + 140
    s += socket(X + 56, ry + 36, 58, None, fill="#10131a")
    s += text("TIP", X + 98, ry, 70, 32, 24, BRONZE, "body", "left", "letter-spacing:1px;white-space:nowrap;")
    s += text("Empty", X + 172, ry, 160, 32, 24, MUTED, "body", "left", "white-space:nowrap;")
    s += text("Socket a rune on the march.", X + 98, ry + 34, W - 116, 32, 24, MUTED, "body", "left", "white-space:nowrap;")
    return s
def difficulty(line):
    X, Y, W, H = 1244, 800, 604, 108
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += cap2("DIFFICULTY", X + 24, Y + 26, 180)
    s += button(X + 232, Y + 14, 170, 52, "Night", state="focus", size=26)
    s += button(X + 414, Y + 14, 170, 52, "Storm", state="disabled", size=26, ico="Menu_Lock_Closed_01")
    s += text(line, X + 24, Y + 66, W - 48, 32, 24, MUTED, "body", "center", "white-space:nowrap;")
    return s
def actions(summary, main, second):
    s = text(summary, 1248, 916, 372, 52, 24, PARCH, "body", "left", "white-space:nowrap;")
    s += button2(1628, 916, 220, 52, second, size=24)
    s += button(1244, 976, 604, 64, main, state="focus", size=34)
    return s

# ---------------- the START ANEW dialog (GMMusterHall.Confirm, Storm-closed geometry: 760 x 460) ----------------
def dialog():
    W, H = 760, 440   # today's Storm-closed dialog is 760 x 460; with no difficulty pick it needs no third row
    X, Y = (1920 - W) // 2, (1080 - H) // 2
    s = dim(.6)
    # backing under the whole frame, so nothing behind shows between the window's inner plate and its rail
    s += nine("Frame_Box_Large_04_Background", X - 2, Y - 2, W + 4, H + 4, .2, "#191b1e", slices=(200, 200, 200, 200))
    s += window(X, Y, W, H, "#191b1e")
    s += plate(X + 54, Y + 36, 304, 80, "#191b1e")
    s += text("START ANEW", X + 54, Y + 36, 304, 80, 40, PARCH, "disp", "center", "letter-spacing:1px;")
    s += text("This ends the Knight-Marshal’s campaign at battle 5. His Deeds and looks are kept. His runes are lost.",
              X + 54, Y + 132, W - 108, 156, 27, PARCH, "body", "center", "line-height:1.3;")
    s += button(X + 32, Y + 310, 432, 64, "END IT AND START ANEW", size=26)
    s += button(X + 480, Y + 310, 244, 64, "KEEP IT", state="focus", size=26)
    return s

# ---------------- the two screens ----------------
def v2_7():
    s = blurhall(.4, 9) + topbar() + cards("rime", "Rimebound armour")
    s += kitband("v2_c_kit_rimesweep.png", "RIME SWEEP", "A low sweep that Chills every foe <nobr>it hits.</nobr>",
                 "v2_c_kit_sword_frost.png", "Your sword hits <nobr>Chill foes.</nobr>", "rgba(120,190,240,.25)", foot="Frost Paths 6 of 6")
    s += runes() + difficulty("This campaign: Night")
    s += actions("Battle 5 of 14 · Level 12 · Rimebound", "CONTINUE", "START ANEW")
    page("v2_7_step2_continue.html", s, None, "Design 3 v2 - 7 - step 2, CONTINUE (march running)")
def v2_8():
    s = blurhall(.4, 9) + topbar() + cards("head", "Knight")
    s += kitband("v2_c_oct_head.png", "MARKING THRUST", "A long thrust that Curses every foe in <nobr>its path.</nobr>",
                 "v2_c_kit_sword_hex.png", "When your sword lands a critical hit, the swing <nobr>strikes again.</nobr>", "rgba(177,141,247,.22)")
    s += runes("lost when you start anew") + difficulty("Defeat the Pale Regent to open the Storm.")
    s += actions("Ends your march at battle 5.", "MARCH", "KEEP MY MARCH")
    s += dialog()
    page("v2_8_step2_start_anew.html", s, None, "Design 3 v2 - 8 - step 2, START ANEW confirm")

if __name__ == "__main__":
    prep(); v2_7(); v2_8()
    open(B + "v2_c_used.txt", "w").write("\n".join(sorted(USED)) + "\n")
