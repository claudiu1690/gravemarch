# Design 1, The Banner Hall: 1920x1080 still. Run: python _build/design1.py, then bash _build/render.sh design1_banner_hall
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
import numpy as np

B = OUT + "/_build/"
CAPS = "Temp/charsel_now/save2/setupaudit/"
HALL = "Temp/charsel_now/hall/hall_knight_look0.png"
RIME = CAPS + "setup_knight_unlocked_rimebound_1920x1080.png"
PEN = CAPS + "setup_knight_rule_open_penitent_1920x1080.png"
LONE = CAPS + "setup_knight_rule_locked_lonehand_1920x1080.png"
REDM = CAPS + "setup_knight_locked_redmarshal_1920x1080.png"
HEAD = CAPS + "setup_knight_new_headsman_1280x720.png"
CAPTURES = set()

def cap(p):
    CAPTURES.add(p); return Image.open(ROOT + "/" + p).convert("RGB")

# Hall placement: the capture at 80 %, so the Worn soldier's feet (665, 785) land at (832, 880).
S, OX, OY = 0.8, 300, 252

# ---------------------------------------------------------------- prepared images (from real captures only)
def prep_hall():
    src = cap(HALL)
    a = np.asarray(src).copy()
    # 1. today's BACK / DEEDS and the badge behind them sit on the dark ceiling: fill with the ceiling row above them
    top = a[0:14, 0:410].mean(axis=0, keepdims=True)
    a[0:150, 0:410] = np.repeat(top, 150, axis=0) * np.linspace(1, 1.25, 150)[:, None, None]
    # 2. today's LOOK panel -> the floor to its left; hero strip -> the floor below the LOOK panel; BEGIN / right panel foot -> floor to the left
    a[830:956, 480:852] = a[830:956, 104:476]
    a[956:1080, 878:1282] = a[956:1080, 478:882]
    a[800:1080, 1488:1920] = a[800:1080, 1056:1488]
    # 2b. today's right-hand panel (hidden by the march plate, but the mirrored extensions would show it): dark wall rows
    wall = a[196:286, 1488:1920].astype(float) * 0.75
    for y0 in range(280, 800, 90):
        h = min(90, 800 - y0); a[y0:y0 + h, 1488:1920] = wall[:h]
    # 2c. the two Domain crests on the upper wall would peek between the banners: the wall / pillar beside them
    a[28:150, 918:1028] = a[150:272, 918:1028]
    a[0:150, 1520:1690] = a[0:150, 1350:1520]
    # 3. the Worn soldier's blade tip (the Rimebound knight covers the rest of him)
    for y in range(222, 312):
        bx = int(515 + (y - 235) * 60 / 325)
        a[y, bx - 14:bx + 14] = a[y, bx + 26:bx + 54]
    for y in range(312, 500):
        bx = int(515 + (y - 235) * 60 / 325)
        a[y, bx - 12:bx + 14] = a[y, bx - 44:bx - 18]
    a[396:440, 644:668] = a[396:440, 676:700]          # the hood edge that shows beside his helmet
    # 3b. the Worn soldier's legs and boots: the dark wall behind him (from just right of him, mirrored) and the floor below
    y0, y1, x0, x1 = 612, 808, 574, 770
    fill = a[y0:y1, x0:x1].astype(float).copy()
    wall = a[y0:756, 760:860].astype(float)
    fill[0:756 - y0, 0:96] = wall[:, ::-1][:, 4:]
    fill[0:756 - y0, 96:] = wall[:, :100]
    fl = Image.fromarray(a[800:830, x0:x1]).resize((x1 - x0, y1 - 756), Image.BICUBIC)   # floor just in front of him, stretched back
    fill[756 - y0:, :] = np.asarray(fl)
    m = np.zeros((y1 - y0, x1 - x0)); m[6:-6, 8:-26] = 1
    m = np.asarray(Image.fromarray((m * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(7))) / 255.0
    m = np.maximum(m, np.pad(np.ones((y1 - y0 - 24, 150)), ((12, 12), (12, x1 - x0 - 162))))
    a[y0:y1, x0:x1] = (a[y0:y1, x0:x1] * (1 - m[..., None]) + fill * m[..., None]).astype("uint8")
    # 4. fire dimmer than the faces
    yy, xx = np.mgrid[0:1080, 0:1920]
    fire = np.exp(-(((xx - 200) / 260.0) ** 2 + ((yy - 600) / 220.0) ** 2))
    a = a * (1 - 0.45 * fire)[..., None]
    a = np.clip(a, 0, 255).astype("uint8")
    hall = Image.fromarray(a)
    sw, sh = int(1920 * S), int(1080 * S)
    hs = hall.resize((sw, sh), Image.LANCZOS)
    can = Image.new("RGB", (1920, 1080))
    can.paste(hs, (OX, OY))
    # extensions: mirror the hall outwards (left, right, top), then darken them
    left = hs.crop((0, 0, OX, sh)).transpose(Image.FLIP_LEFT_RIGHT); can.paste(left, (0, OY))
    rw = 1920 - (OX + sw)
    if rw > 0: can.paste(hs.crop((sw - rw, 0, sw, sh)).transpose(Image.FLIP_LEFT_RIGHT), (OX + sw, OY))
    band = can.crop((0, OY, 1920, OY + 190)).transpose(Image.FLIP_TOP_BOTTOM); can.paste(band, (0, OY - 190))
    band2 = can.crop((0, OY - 190, 1920, OY - 190 + (OY - 190))).transpose(Image.FLIP_TOP_BOTTOM); can.paste(band2, (0, 0))
    c = np.asarray(can).astype(float)
    yy, xx = np.mgrid[0:1080, 0:1920]
    k = np.ones((1080, 1920))
    k *= np.clip(0.12 + 0.88 * (yy / float(OY + 60)), 0, 1) ** 1.3          # ceiling in shadow
    k *= np.clip(0.35 + 0.65 * (xx / float(OX + 40)), 0, 1)                  # left extension
    k *= np.clip(0.45 + 0.55 * ((1920 - xx) / 140.0), 0, 1)                  # right edge
    k *= 1 - 0.35 * np.clip((yy - 900) / 180.0, 0, 1)                        # floor falls off to the bottom edge
    c = c * k[..., None]
    Image.fromarray(np.clip(c, 0, 255).astype("uint8")).save(B + "design1_hall.png")

def prep_knight():
    im = np.asarray(cap(RIME)).astype(float)
    reg = im[230:780, 1430:1800]
    R, G, Bc = reg[..., 0], reg[..., 1], reg[..., 2]
    ratio = R / (Bc + 1); lum = (R + G + Bc) / 3
    m = ((ratio > 0.6) & (lum > 30)) | (lum > 110)
    mi = Image.fromarray((m * 255).astype("uint8")).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))
    ImageDraw.floodfill(mi, (170, 330), 128)
    mi = Image.fromarray(((np.asarray(mi) == 128) * 255).astype("uint8")).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    inv = mi.point(lambda v: 0 if v > 127 else 255); ImageDraw.floodfill(inv, (0, 0), 128)
    full = (np.asarray(mi) > 127) | (np.asarray(inv) == 255)
    mi = Image.fromarray((full * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(0.7))
    out = Image.fromarray(reg.astype("uint8")).convert("RGBA"); out.putalpha(mi)
    out = out.crop(mi.getbbox())
    out.save(B + "design1_knight.png")
    return mi.getbbox()

FLAG = path("SPR_DarkFantasyMenus_Flag_01")
def prep_banner(name, capfile, x0, x1, strip=(349, 366), oct_from=None, lock=False):
    """Real banner cloth from the setup picker: top with its icon, a text-free strip stretched down (the folds run
    vertically), cut to the pack's ragged flag silhouette (SPR_DarkFantasyMenus_Flag_01)."""
    im = cap(capfile)
    W, H = x1 - x0, 400
    topc = im.crop((x0, 207, x1, strip[1]))
    mid = im.crop((x0, strip[0], x1, strip[1])).resize((W, H - topc.height), Image.BICUBIC)
    ban = Image.new("RGB", (W, H)); ban.paste(topc, (0, 0)); ban.paste(mid, (0, topc.height))
    if oct_from:   # rule setups: the game's own octagon from the rule detail, laid over the plain cloth icon
        o = cap(oct_from).crop((580, 670, 684, 774)).convert("RGBA")
        msk = Image.new("L", o.size, 0); d = ImageDraw.Draw(msk)
        cx, cy, r = 52, 52, 47.5
        import math
        d.polygon([(cx + r * math.cos(math.radians(22.5 + 45 * i)), cy + r * math.sin(math.radians(22.5 + 45 * i))) for i in range(8)], fill=255)
        o.putalpha(msk.filter(ImageFilter.GaussianBlur(0.8)))
        ocx = (W) // 2 + 2
        ban.paste(o, (ocx - 52, 296 - 207 - 52), o)
    fl = Image.open(FLAG).convert("RGBA").crop((205, 60, 819, 1003)).getchannel("A").resize((W, H), Image.LANCZOS)
    out = ban.convert("RGBA"); out.putalpha(fl)
    out.save(B + f"design1_banner_{name}.png")

def prep_all():
    prep_hall(); kb = prep_knight()
    prep_banner("oathsworn", PEN, 86, 274)
    prep_banner("rimebound", PEN, 282, 470)
    prep_banner("headsman", PEN, 478, 666)
    prep_banner("redmarshal", PEN, 672, 860)
    prep_banner("gravebreaker", PEN, 866, 1054)
    prep_banner("penitent", PEN, 86, 274, oct_from=PEN)
    prep_banner("lonehand", PEN, 86, 274, oct_from=LONE)
    return kb

# ---------------------------------------------------------------- page parts
def pimg(file, x, y, w, h, style=""):
    return f"<img src=\"{url(file)}\" style=\"position:absolute;left:{x:.1f}px;top:{y:.1f}px;width:{w:.1f}px;height:{h:.1f}px;{style}\">"

def ccrop(capf, sx, sy, sw, sh, x, y, w, h, CW=1920, CH=1080, style=""):
    """Region (sx,sy,sw,sh) of a capture of size CWxCH shown in the box (x,y,w,h)."""
    CAPTURES.add(capf); k = w / sw
    return (f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;overflow:hidden;{style}\">"
            f"<div style=\"position:absolute;left:{-sx*k:.1f}px;top:{-sy*k:.1f}px;width:{CW*k:.1f}px;height:{CH*k:.1f}px;"
            f"background:url('{url(capf)}') 0 0/100% 100% no-repeat;\"></div></div>")

def cap24(label, x, y, w, color=BRONZE):
    """Caption at 24 px: label, diamond, rule (lib's caption() width guess is for 20 px)."""
    tw = len(label) * 24 * 0.66 + 10
    return (text(label, x, y, w, 30, 24, color, "body", "left", "letter-spacing:1px;white-space:nowrap;")
            + img("Sigil_Diamond_Medium_01", x + tw + 6, y + 10, 10, 10, color) + rule(x + tw + 28, y + 9, max(20, w - tw - 28), color, 12))

def banners():
    s = ""
    # iron rods the banners hang from (pack bar, greyed to iron)
    rod = "filter:grayscale(1) brightness(.62) contrast(1.15);"
    s += img("SPR_DarkFantasyMenus_Bar_11", 392, 98, 816, 22, style=rod)
    s += img("SPR_DarkFantasyMenus_Bar_11", 1246, 98, 338, 22, style=rod)
    items = [("oathsworn", "OATHSWORN", 480, "open"), ("rimebound", "RIMEBOUND", 640, "chosen"), ("headsman", "HEADSMAN", 800, "open"),
             ("redmarshal", "RED MARSHAL", 960, "locked"), ("gravebreaker", "GRAVEBREAKER", 1120, "locked"),
             ("penitent", "THE PENITENT", 1330, "open"), ("lonehand", "THE LONE HAND", 1500, "locked")]
    for key, label, cx, st in items:
        x, y, w, h = cx - 70, 112, 140, 298
        if st == "chosen":
            s += img("FX_Glow_01", x - 90, y - 50, w + 180, h + 120, "rgba(242,194,90,.55)", fit=False)
        style = {"open": "filter:brightness(.92);", "chosen": "filter:brightness(1.12) saturate(1.1) drop-shadow(0 0 6px rgba(242,194,90,.55));",
                 "locked": "filter:brightness(.8) saturate(.85);"}[st]
        s += pimg(B + f"design1_banner_{key}.png", x, y, w, h, "filter:drop-shadow(0 8px 10px rgba(0,0,0,.7));" + style)
        if key == "lonehand":   # padlock on the octagon, as the locked Domain banners carry it
            s += icon("Menu_Lock_01", cx + 22, y + 92, 30, "#d9d2c3")
        # name tag
        col = GOLD if st == "chosen" else (MUTED if st == "locked" else PARCH)
        s += panel(cx - 76, 414, 152, 40, "#14181d", "Frame_Box_Medium_23_Variant_01", .07, fstyle=(GOLDF if st == "chosen" else ""), inset=3)
        s += text(label, cx - 76, 414, 152, 40, 26, col, "disp", "center", "letter-spacing:.5px;white-space:nowrap;")
    return s

def herotags():
    s = panel(722, 888, 220, 44, "#2a2112", "Frame_Box_Medium_23_Variant_01", .07, fstyle=GOLDF, inset=3)
    s += text("KNIGHT-MARSHAL", 722, 888, 220, 44, 26, GOLD, "disp", "center", "white-space:nowrap;")
    s += panel(1238, 888, 180, 44, "#14181d", "Frame_Box_Medium_23_Variant_01", .07, inset=3)
    s += text("SORCERER", 1238, 888, 180, 44, 26, PARCH, "disp", "center")
    return s

def lookrow():
    X, Y, W, H = 572, 940, 478, 134
    s = panel(X, Y, W, H, "#171b21")
    s += text("LOOK", X + 22, Y + 10, 80, 30, 24, BRONZE, "body", "left", "letter-spacing:2px;")
    s += img("Sigil_Diamond_Medium_01", X + 104, Y + 21, 9, 9, BRONZE)
    s += text("Rimebound armour", X + 122, Y + 10, 300, 30, 24, GOLD)
    busts = [  # (capture, sx, sy, size, CW, CH, state)
        (PEN, 1532, 368, 136, 1920, 1080, "open"),          # Worn soldier
        (HEAD, 1016, 246, 96, 1280, 720, "open"),            # Knight (stand-in: Headsman armour)
        (REDM, 1536, 384, 136, 1920, 1080, "locked"),        # Dark knight (stand-in: Red Marshal armour)
        (PEN, 1532, 368, 136, 1920, 1080, "locked"),         # Grave champion (stand-in: Worn soldier, unlit)
        (RIME, 1522, 356, 136, 1920, 1080, "chosen"),        # Rimebound armour (worn)
    ]
    bx, by, bs, gap = X + 20, Y + 44, 80, 9
    for i, (cf, sx, sy, sz, CW, CH, st) in enumerate(busts):
        x = bx + i * (bs + gap)
        if st == "chosen": s += img("FX_Glow_01", x - 30, by - 30, bs + 60, bs + 60, "rgba(242,194,90,.5)", fit=False)
        flt = {"open": "", "chosen": "", "locked": "filter:brightness(.32) saturate(.4);"}[st]
        s += nine("SPR_DarkFantasy_Frame_Box_Medium_23_Background", x + 3, by + 3, bs - 6, bs - 6, .05, "#0f1216", slices=(120, 120, 120, 120))
        s += ccrop(cf, sx, sy, sz, sz, x + 4, by + 4, bs - 8, bs - 8, CW, CH, flt)
        s += nine("Frame_Box_Medium_05_Variant_01", x, by, bs, bs, .07, style=GOLDF if st == "chosen" else ("filter:brightness(.7);" if st == "locked" else ""))
        if st == "locked": s += icon("Menu_Lock_01", x + bs / 2, by + bs / 2, 30, "#d9d2c3")
    return s

def setupcard():
    X, Y, W, H = 40, 470, 430, 446
    s = panel(X, Y, W, H, "#1a1e24")
    s += text("RIMEBOUND", X + 26, Y + 18, W - 52, 54, 46, PARCH, "disp", "left", "letter-spacing:1px;")
    s += icon(DICON["Frost"], X + 42, Y + 92, 28, INK["Frost"]) + text("Frost", X + 64, Y + 76, 200, 32, 24, INK["Frost"])
    s += cap24("YOU BEGIN WITH", X + 26, Y + 124, W - 52)
    # the game's own octagon socket with the Rime Sweep icon
    s += ccrop(RIME, 582, 672, 100, 100, X + 22, Y + 160, 76, 76, style="border-radius:50%;")
    s += text("RIME SWEEP", X + 110, Y + 158, W - 130, 36, 30, PARCH, "disp")
    s += text("A low sweep that Chills every foe it hits.", X + 110, Y + 194, W - 132, 62, 24, "#e6dcc2", valign="top")
    s += cap24("YOUR GREATSWORD", X + 26, Y + 272, W - 52)
    s += text("Your sword hits Chill foes.", X + 26, Y + 306, W - 52, 32, 24, "#e6dcc2")
    s += rule(X + 26, Y + 352, W - 52, "#5a5d66", 12)
    s += icon(DICON["Frost"], X + 40, Y + 386, 26, INK["Frost"])
    s += text("Frost Paths", X + 62, Y + 370, 220, 32, 24, INK["Frost"])
    s += text("6 of 6", X + W - 150, Y + 370, 124, 32, 24, GOLD, "body", "right")
    s += nine("Frame_Bar_Small_01_Background", X + 28, Y + 410, W - 56, 14, .1, "#0e1116", slices=(40, 40, 40, 40))
    s += nine("Frame_Bar_Small_01_Background", X + 30, Y + 412, W - 60, 10, .08, INK["Frost"], slices=(40, 40, 40, 40))
    return s

def marchplate():
    X, Y, W, H = 1496, 470, 384, 448
    s = panel(X, Y, W, H, "#1a1e24")
    s += cap24("RUNES", X + 24, Y + 20, W - 48)
    def row(y, title, name, line, filled):
        r = socket(X + 54, y + 34, 60, None, fill="#12151b")
        if filled: r += img("ICON_SM_Env_Rune_Rounded_01_Dungeon", X + 36, y + 16, 36, 36, style="filter:grayscale(1) sepia(.7) brightness(1.05);")
        r += text(f"{title}  ·  " + (f"<b>{name}</b>" if filled else f"<i>{name}</i>"), X + 96, y, W - 112, 30, 24, BRONZE, "body", "left", "white-space:nowrap;letter-spacing:1px;")
        r += text(line, X + 96, y + 30, W - 112, 60, 24, "#e6dcc2" if filled else MUTED, valign="top")
        return r
    s += row(Y + 58, "HILT SOCKET", "Echo", "The strike repeats 0.4 s later at 60%.", True)
    s += row(Y + 158, "TIP SOCKET", "Empty", "Win runes from Captains on the march.", False)
    s += cap24("DIFFICULTY", X + 24, Y + 262, W - 48)
    bw = 162
    s += img("FX_Glow_01", X + 4, Y + 282, bw + 40, 92, "rgba(242,194,90,.35)", fit=False)
    s += panel(X + 24, Y + 302, bw, 52, "#3a2a12", "Frame_Box_Medium_23_Variant_01", .08, fstyle=GOLDF, inset=3)
    s += text("Night", X + 24, Y + 302, bw, 52, 24, "#fff3cf", "body", "center")
    s += panel(X + W - 24 - bw, Y + 302, bw, 52, "#16181c", "Frame_Box_Medium_23_Variant_01", .08, fstyle=DIMF, inset=3)
    s += icon("Menu_Lock_01", X + W - 24 - bw + 40, Y + 328, 24, "#bdb7aa")
    s += text("Storm", X + W - 24 - bw + 56, Y + 302, bw - 70, 52, 24, MUTED, "body", "left")
    s += text("Defeat the Pale Regent to open the Storm.", X + 24, Y + 366, W - 48, 62, 24, MUTED, valign="top")
    return s

def build():
    kb = prep_all()
    s = ""
    # knight in Rimebound armour over the hall's Worn soldier: feet (crop bottom, x 1610 in the capture) -> (832, 880)
    kx0, ky0, kx1, ky1 = kb
    KS, FX = 0.9, 810   # a touch larger than the hall's scale so he covers the Worn soldier standing there in the capture
    kw, kh = (kx1 - kx0) * KS, (ky1 - ky0) * KS
    fx = (1610 - 1430 - kx0) * KS
    # light: the Sorcerer cooler and lower, the chosen Knight under a warm key
    s += box(1130, 440, 400, 470, "", "background:radial-gradient(ellipse at 50% 55%,rgba(70,92,128,.55),rgba(70,92,128,0) 70%);mix-blend-mode:multiply;")
    s += box(640, 470, 380, 440, "", "background:radial-gradient(ellipse at 50% 50%,rgba(255,190,110,.16),rgba(255,190,110,0) 70%);mix-blend-mode:screen;")
    s += box(730, 838, 210, 40, "", "background:radial-gradient(ellipse at 50% 50%,rgba(0,0,0,.55),rgba(0,0,0,0) 70%);")   # contact shadow
    s += pimg(B + "design1_knight.png", FX - fx, 862 - kh, kw, kh,
              "filter:sepia(.22) saturate(1.05) brightness(.97) drop-shadow(0 0 1px rgba(0,0,0,.6));")
    s += banners()
    s += cap24("SETUP", 432, 64, 776) + cap24("RULE SETUPS", 1254, 64, 330)
    s += button(28, 28, 170, 56, "BACK", size=24, ico="Button_Arrow_05_Left")
    s += button(210, 28, 200, 56, "DEEDS", size=24, ico="Menu_Trophy_01")
    s += herotags() + lookrow() + setupcard() + marchplate()
    s += button(1500, 950, 380, 76, "MARCH", state="focus", size=32)
    page("design1_banner_hall.html", s, B + "design1_hall.png", "Character select - Design 1, The Banner Hall")
    used = sorted(USED | CAPTURES | {FLAG.replace(ROOT + "/", "")})
    open(B + "design1_used.txt", "w").write("\n".join(used) + "\n")

if __name__ == "__main__": build()
