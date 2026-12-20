# Design 2, The Armoury: one hero in the hall on the left, one window on the right (SETUP, RUNES, DIFFICULTY, MARCH).
# Hall plate and hero cut-out are made here from real captures and embedded as data URIs (no extra files written).
import base64, io, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
from lib import *

HALL = "Temp/charsel_now/hall/hall_knight_look0.png"
HALL_S = "Temp/charsel_now/hall/hall_sorcerer_look0.png"
RIME = "Temp/charsel_now/save2/setupaudit/setup_knight_unlocked_rimebound_1920x1080.png"
LONE = "Temp/charsel_now/save2/setupaudit/setup_knight_rule_locked_lonehand_1920x1080.png"


def datauri(im, fmt="PNG", q=92):
    b = io.BytesIO()
    im.save(b, fmt, quality=q) if fmt == "JPEG" else im.save(b, fmt)
    return f"data:image/{fmt.lower()};base64," + base64.b64encode(b.getvalue()).decode()


def load(p):
    USED.add(p)
    return Image.open(ROOT + "/" + p).convert("RGB")


# ---------- hall plate: today's hall with the old hero and the old UI taken out, 40% darker ----------
def rowfill(a, mask):
    """Fill masked pixels from their surroundings (normalized convolution at two radii), then add a little grain."""
    out = a.copy()
    valid = (~mask).astype(np.float32)
    for rad in (28, 12):
        num = np.stack([np.asarray(Image.fromarray(np.clip(out[..., c] * valid, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(rad)), dtype=np.float32) for c in range(3)], -1)
        den = np.asarray(Image.fromarray((valid * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(rad)), dtype=np.float32)[..., None] / 255
        fill = num / np.maximum(den, 1e-3)
        out[mask] = fill[mask]
        valid = np.maximum(valid, (den[..., 0] > .35) * .999 * mask)  # second pass refines from the first
    rng = np.random.default_rng(3)
    out[mask] += rng.normal(0, 2.0, out[mask].shape)
    return out


def hall_plate():
    a = np.asarray(load(HALL), dtype=np.float32)
    s = np.asarray(load(HALL_S), dtype=np.float32)
    # old LOOK panel: the floor there is clean in the Sorcerer capture (same camera)
    a[826:958, 478:852] = s[826:958, 478:852]
    # old HERO bar (left part, under the new window edge): copy the floor from just left of it
    a[952:1080, 880:1280] = a[952:1080, 480:880]
    m = Image.new("L", (1920, 1080), 0)
    d = ImageDraw.Draw(m)
    body = [(600, 398), (668, 394), (684, 456), (704, 478), (710, 520), (716, 578), (736, 612), (746, 690), (742, 730),
            (748, 798), (706, 802), (688, 740), (660, 676), (634, 704), (630, 766), (586, 772), (574, 720), (580, 650),
            (560, 622), (538, 592), (538, 556), (564, 516), (584, 478), (594, 432)]
    d.polygon(body, fill=255)
    d.line([(512, 232), (548, 430), (586, 626)], fill=255, width=18)   # old greatsword
    d.rectangle((340, 8, 380, 34), fill=255)                           # old DEEDS badge peeking above the new button
    mk = np.asarray(m.filter(ImageFilter.MaxFilter(9))) > 0
    a = rowfill(a, mk)
    a *= 0.6                                                           # 40% darker than today
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    return im


# ---------- hero cut-out: Rimebound Knight from the setup picker's YOUR LOOK render ----------
def knight_cut(scale):
    src = load(RIME).crop((1440, 236, 1800, 770))
    a = np.asarray(src, dtype=np.int16)
    mx = a.max(2)
    fg = (mx > 44) | ((mx > 34) & (a[..., 2] - a[..., 0] < 12))
    m = Image.fromarray((fg * 255).astype(np.uint8))
    m = m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    # fill holes: flood the outside, everything not outside is the knight
    inv = Image.fromarray(255 - np.asarray(m)).copy()
    ImageDraw.floodfill(inv, (2, 2), 128)
    ImageDraw.floodfill(inv, (inv.width - 3, inv.height - 3), 128)
    inside = np.asarray(inv) != 128
    m = Image.fromarray((inside * 255).astype(np.uint8))
    # keep the largest blob only (drops banner specks)
    m = m.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.1))
    bb = m.point(lambda v: 255 if v > 60 else 0).getbbox()
    src = src.crop(bb); m = m.crop(bb)
    rgba = src.convert("RGBA"); rgba.putalpha(m)
    W, H = rgba.size
    rgba = rgba.resize((round(W * scale), round(H * scale)), Image.LANCZOS)
    # feet: lowest opaque rows, centre x
    al = np.asarray(rgba.getchannel("A")) > 100
    ys = np.where(al.any(1))[0]; foot = ys[-1]
    xs = np.where(al[foot - 24:foot + 1].any(0))[0]
    return rgba, (xs.min() + xs.max()) / 2, foot, bb


def capcrop(cap, sx, sy, sw, sh, x, y, w, h, style=""):
    """Crop a region of a 1920x1080 capture into the box (x,y,w,h)."""
    kx, ky = w / sw, h / sh
    return (f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;"
            f"background:url('{url(cap)}') {-sx*kx:.1f}px {-sy*ky:.1f}px/{1920*kx:.1f}px {1080*ky:.1f}px no-repeat;{style}\"></div>")


def caption(label, x, y, w, color=BRONZE, size=24, rest=True):
    """Caption: label, pip, then a rule to the end of the box (laid out by the browser, so the pip never touches the text)."""
    dia = f"<div style=\"width:10px;height:10px;flex:none;margin:0 12px 0 10px;-webkit-mask:url('{url('Sigil_Diamond_Medium_01')}') center/contain no-repeat;background:{color};\"></div>"
    ln = (f"<div style=\"flex:1;height:12px;-webkit-mask:url('{url('Line_Horizontal_02')}') 0 0/100% 100% no-repeat;background:{color};\"></div>" if rest else "")
    return (f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:30px;display:flex;align-items:center;\">"
            f"<span class=\"body\" style=\"font-size:{size}px;color:{color};letter-spacing:1px;white-space:nowrap;text-shadow:0 2px 3px rgba(0,0,0,.85);\">{label}</span>{dia}{ln}</div>")


OCT = "clip-path:polygon(30% 0,70% 0,100% 30%,100% 70%,70% 100%,30% 100%,0 70%,0 30%);"
CIRC = "clip-path:circle(50% at 50% 50%);"


def octicon(cx, cy, size, ccx, ccy, cs=98, cap=RIME, style=""):
    """The game's own octagon skill/setup socket, cropped from the setup picker capture."""
    return capcrop(cap, ccx - cs / 2, ccy - cs / 2, cs, cs, cx - size / 2, cy - size / 2, size, size, OCT + style)


# ---------- screen parts ----------
def setup_row(y, name, oct_xy, state="open", rule_icon=False, cap=RIME):
    x, w, h = 990, 290, 60
    s = ""
    if state == "chosen":
        s += img("FX_Glow_01", x - 30, y - 18, w + 60, h + 36, "rgba(242,194,90,.30)", fit=False)
        s += panel(x, y, w, h, "#3a2a14", fstyle=GOLDF)
    else:
        s += panel(x, y, w, h, "#161b21", fstyle=DIMF if state == "locked" else "")
    dimst = "filter:brightness(.6) saturate(.7);" if state == "locked" else ""
    if rule_icon:
        s += capcrop(cap, oct_xy[0] - 27, oct_xy[1] - 27, 54, 54, x + 12, y + 6, 48, 48, CIRC + dimst)
    else:
        s += octicon(x + 36, y + h / 2, 48, *oct_xy, style=dimst)
    col = {"chosen": GOLD, "open": PARCH, "locked": "#8e8a82"}[state]
    s += text(name, x + 72, y, w - 72 - (40 if state == "locked" else 12), h, 28, col, "disp", "left", "letter-spacing:.5px;white-space:nowrap;")
    if state == "locked":
        s += icon("Menu_Lock_01", x + w - 26, y + h / 2, 26, "#a59f93")
    return s


def detail():
    x, y, w, h = 1310, 110, 540, 474
    s = panel(x, y, w, h, "#121820", "Frame_Box_Medium_23_Variant_01", .1, inset=3)
    px = x + 28; iw = w - 56
    s += text("Rimebound", px, y + 12, iw, 58, 48, PARCH, "disp", "left", "letter-spacing:1px;")
    s += icon(DICON["Frost"], px + 14, y + 92, 28, INK["Frost"]) + text("Frost", px + 38, y + 76, 200, 32, 26, INK["Frost"])
    s += caption("YOU BEGIN WITH", px, y + 124, iw, BRONZE, 24)
    s += img("FX_Glow_01", px - 30, y + 140, 140, 140, "rgba(143,215,255,.16)", fit=False)
    s += octicon(px + 40, y + 210, 80, 632, 722)
    s += text("Rime Sweep", px + 100, y + 160, iw - 100, 42, 34, PARCH, "disp", "left")
    s += text("A low sweep that Chills every foe it hits.", px + 100, y + 200, iw - 100, 64, 24, "#e6dcc2", valign="top")
    s += caption("YOUR GREATSWORD", px, y + 276, iw, BRONZE, 24)
    s += octicon(px + 40, y + 346, 64, 632, 905)
    s += text("Your sword hits Chill foes.", px + 100, y + 314, iw - 100, 64, 24, "#e6dcc2")
    s += rule(px, y + 392, iw, "#4a4f57", 12)
    s += icon(DICON["Frost"], px + 12, y + 425, 24, INK["Frost"]) + text("Frost Paths", px + 34, y + 410, 260, 32, 24, PARCH)
    s += text("6 of 6", px + iw - 160, y + 410, 160, 32, 24, GOLD, "body", "right")
    s += nine("Frame_Bar_Small_01_Background", px, y + 446, iw, 16, .12, "#0b0e12", slices=(40, 40, 40, 40))
    s += nine("Frame_Bar_Small_01_Background", px + 2, y + 448, iw - 4, 12, .1, INK["Frost"], slices=(40, 40, 40, 40))
    return s


def rune_tile(x, label, name, line, filled):
    y, w, h = 646, 420, 160
    s = panel(x, y, w, h, "#161b22", "Frame_Box_Medium_23_Variant_01", .08, inset=3)
    s += socket(x + 56, y + h / 2, 76, "Currency_Rune_01" if filled else None, GOLD, fill="#101319")
    tx = x + 110; tw = w - 110 - 16
    s += text(label, tx, y + 12, tw, 30, 24, BRONZE, "body", "left", "letter-spacing:2px;")
    s += text(name, tx, y + 42, tw, 40, 32, GOLD if filled else MUTED, "disp", "left")
    s += text(line, tx, y + 84, tw, 64, 24, "#e6dcc2" if filled else MUTED, valign="top")
    return s


def look_tile(x, y, w, h, kind, label=None):
    s = ""
    if kind == "rime":
        s += img("FX_Glow_01", x - 24, y - 20, w + 48, h + 40, "rgba(242,194,90,.34)", fit=False)
    s += panel(x, y, w, h, "#10141a", fstyle=GOLDF if kind == "rime" else "")
    ix, iy, iw, ih = x + 7, y + 7, w - 14, h - 14
    if kind == "rime":
        s += capcrop(RIME, 1512, 338, 168, ih * 168 / iw, ix, iy, iw, ih)
    elif kind == "worn":
        s += capcrop(HALL, 556, 376, 150, ih * 150 / iw, ix, iy, iw, ih)
    else:  # locked: the look's silhouette, as today's tiles show it
        s += capcrop(HALL, 556, 376, 150, ih * 150 / iw, ix, iy, iw, ih, "filter:brightness(.12) saturate(0);")
        s += icon("Menu_Lock_01", x + w / 2, y + 22, 22, "#bdb7aa")
        s += text(label, x + 2, y + 34, w - 4, h - 38, 24, PARCH, "body", "center", "line-height:1.0;")
    return s


def build():
    hall = hall_plate()
    KS = 1.11
    cut, fx, fy, bb = knight_cut(KS)
    FX_, FY_ = 540, 900
    kx, ky = FX_ - fx, FY_ - fy
    s = "<style>.t span{text-wrap:balance;}</style>"
    s += f"<img src=\"{datauri(hall, 'JPEG', 93)}\" style=\"position:absolute;left:0;top:0;width:1920px;height:1080px;\">"
    # scene light: a soft pool where the hero stands, darker toward the edges (a light, not a panel)
    s += ("<div style=\"position:absolute;left:0;top:0;width:960px;height:1080px;background:"
          "radial-gradient(ellipse 380px 520px at 540px 640px,rgba(255,190,120,.10),rgba(0,0,0,0) 70%),"
          "linear-gradient(180deg,rgba(4,5,8,.55) 0,rgba(4,5,8,.15) 250px,rgba(4,5,8,0) 420px,rgba(4,5,8,0) 820px,rgba(4,5,8,.45) 1080px);\"></div>")
    s += img("Background_Vignette_01", 0, 0, 1920, 1080, "rgba(0,0,0,.55)", fit=False)
    # contact shadow, then the hero
    s += f"<div style=\"position:absolute;left:{FX_-150}px;top:{FY_-26}px;width:300px;height:52px;border-radius:50%;background:radial-gradient(closest-side,rgba(0,0,0,.72),rgba(0,0,0,0));\"></div>"
    s += f"<img src=\"{datauri(cut)}\" style=\"position:absolute;left:{kx:.0f}px;top:{ky:.0f}px;width:{cut.width}px;height:{cut.height}px;filter:drop-shadow(0 0 18px rgba(143,215,255,.18));\">"
    USED.add(RIME + f"  (hero cut-out, crop x {1440+bb[0]}-{1440+bb[2]}, y {236+bb[1]}-{236+bb[3]}, scaled {KS})")
    # top left: BACK, DEEDS
    s += button(28, 28, 170, 56, "BACK", ico="Button_Arrow_05_Left")
    s += button(210, 28, 200, 56, "DEEDS", ico="Menu_Trophy_01")
    # HERO tabs
    s += caption("HERO", 150, 127, 100, BRONZE, 24, rest=False)
    s += img("FX_Glow_01", 220, 90, 340, 104, "rgba(242,194,90,.28)", fit=False)
    s += panel(250, 110, 280, 64, "#3a2a14", fstyle=GOLDF)
    s += text("Knight-Marshal", 250, 110, 280, 64, 32, GOLD, "disp", "center", "letter-spacing:1px;")
    s += panel(546, 110, 220, 64, "#161b21")
    s += text("Sorcerer", 546, 110, 220, 64, 32, MUTED, "disp", "center", "letter-spacing:1px;")
    s += text("Fights in the thick of the crowd with a two-handed greatsword.", 200, 196, 700, 64, 24, PARCH, valign="top",
              style="text-shadow:0 2px 4px #000,0 0 10px rgba(0,0,0,.9);")
    # LOOK row
    s += caption("LOOK", 250, 922, 600, BRONZE, 24, rest=False).replace("</div></div>", "</div><span class=\"body\" style=\"font-size:24px;color:#f1e3c2;text-shadow:0 2px 3px #000;\">Rimebound armour</span></div>")
    tw, gap, ty = 104, 20, 958
    kinds = [("worn", None), ("worn", None), ("lock", "Beat 8<br>Lords"), ("lock", "Beat 20<br>Lords"), ("rime", None)]
    for i, (k, lab) in enumerate(kinds):
        s += look_tile(250 + i * (tw + gap), ty, tw, 96, k, lab)
    # ---------- the window ----------
    s += "<div style=\"position:absolute;left:930px;top:0;width:990px;height:1080px;background:linear-gradient(90deg,rgba(5,6,9,0),rgba(5,6,9,.82) 34px);\"></div>"
    s += window(960, 40, 920, 1000)
    s += caption("SETUP", 1000, 70, 850, BRONZE, 24)
    rows = [("Oathsworn", (178, 296), "open"), ("Rimebound", (374, 296), "chosen"), ("Headsman", (570, 296), "open"),
            ("Red Marshal", (766, 296), "locked"), ("Gravebreaker", (962, 296), "locked")]
    y = 108
    for n, xy, st in rows:
        s += setup_row(y, n, xy, st); y += 64
    s += caption("RULE SETUPS", 994, y + 2, 286, BRONZE, 24)
    y += 36
    s += setup_row(y, "The Penitent", (1110, 243), "open", True); y += 64
    s += setup_row(y, "The Lone Hand", (1110, 400), "locked", True, cap=LONE)
    s += detail()
    # RUNES
    s += caption("RUNES", 1000, 610, 856, BRONZE, 24)
    s += rune_tile(1000, "HILT SOCKET", "Echo", "The strike repeats 0.4 s later at 60%.", True)
    s += rune_tile(1436, "TIP SOCKET", "Empty", "Win runes from Captains on the march.", False)
    # DIFFICULTY
    s += caption("DIFFICULTY", 1000, 836, 370, BRONZE, 24)
    s += button(1000, 876, 180, 56, "Night", state="focus", size=26)
    s += button(1190, 876, 180, 56, "Storm", state="disabled", size=26, ico="Menu_Lock_01")
    s += text("Defeat the Pale Regent to open the Storm.", 1000, 946, 420, 64, 24, MUTED, valign="top")
    # MARCH
    s += button(1440, 890, 416, 88, "", state="focus")
    s += text("March", 1440, 890, 416, 88, 52, "#fff3cf", "disp", "center", "letter-spacing:3px;")
    page("design2_armoury.html", s, None, "Design 2 - The Armoury")
    open(os.path.join(os.path.dirname(__file__), "design2_used.txt"), "w").write("\n".join(sorted(USED)) + "\n")


if __name__ == "__main__":
    build()
