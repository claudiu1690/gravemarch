# Small pieces, one 3840 x 2160 sheet per direction (four true-size quarters): python pieces.py a|b|c
import sys
from dlib import *
from setup import capd, look_box, look_locked

MOUNT = {"a": "ring12", "b": "diamond", "c": "ring"}
INKT = "#2a1d12"

def quarter(qx, qy, inner, bg=None, bgstyle=""):
    b = f"<img src=\"{url(bg)}\" style=\"position:absolute;left:0;top:0;width:1920px;height:1080px;{bgstyle}\">" if bg else ""
    return f"<div style=\"position:absolute;left:{qx}px;top:{qy}px;width:1920px;height:1080px;overflow:hidden;\">{b}{inner}</div>"

def scaled(x, y, k, inner):
    return f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:0;height:0;transform:scale({k});transform-origin:0 0;\">{inner}</div>"

# ---------- 1. battle plate ----------
def battle_plate(v, X=1456, Y=36):
    o = ""
    if v == "a":
        o += nine("Background_EventLog_01", X, Y, 440, 84, .66, "rgba(20,26,32,.92)", slices=(180, 0, 260, 0))
        o += img("Line_Horizontal_02", X + 40, Y + 80, 380, 12, GOLD)
        o += seal(X + 46, Y + 42, 60, "Bone", "lit", "ring12")
        tc, sh = GOLD, ""
        nc = PARCH
        tx = X + 84
    elif v == "b":
        o += f"<div style=\"position:absolute;left:0;top:0;width:0;height:0;transform:scaleX(-1);transform-origin:{X + 232}px 0;\">"
        o += banner5(X, Y, 464, 84, DOM["Bone"]["cloth"]) + "</div>"
        o += seal(X + 64, Y + 42, 60, "Bone", "lit", "diamond")
        tc, sh, nc = GOLD, "", PARCH
        tx = X + 102
    else:
        o += nine("Bar_Scroll_01", 1440, 20, 470, 132, 132 / 222.0, slices=(524, 0, 490, 0), tex=False)
        o += seal(1480, 80, 64, "Bone", "lit", "ring", glow=False)
        tc, sh, nc = "#5a3a12", "text-shadow:none;", INKT
        tx = 1562; Y = 32
    o += text("DEED DONE", tx, Y + 6, 330, 30, 24, tc, "body", "left", "letter-spacing:2px;" + sh)
    o += text("Aftershock", tx, Y + 34, 330, 44, 34, nc, "disp", "left", "letter-spacing:1px;" + sh)
    return o

def banner5(x, y, w, h, colour):
    """Greeble_Banner_05 torn pennant, 9-sliced on its own border, tinted cloth x leather with its folds kept."""
    W, H, (l, t, r, b) = info("Greeble_Banner_05")
    k = h / (b - t)
    base = (f"position:absolute;box-sizing:border-box;left:{x - l * k:.1f}px;top:{y - t * k:.1f}px;width:{w + (l + W - r) * k:.1f}px;height:{H * k:.1f}px;")
    sl = "0 720 0 80"; wd = f"0 {720 * k:.1f}px 0 {80 * k:.1f}px"
    a = f"<div style=\"{base}-webkit-mask-box-image:url('{url('Greeble_Banner_05')}') {sl} fill / {wd} stretch;{fillcss(colour)}\"></div>"
    bimg = (f"<div style=\"{base}border-style:solid;border-width:{wd};border-image:url('{url('Greeble_Banner_05')}') {sl} fill / {wd} stretch;"
            f"mix-blend-mode:multiply;filter:grayscale(1) brightness(1.45) contrast(1.1);\"></div>")
    return f"<div style=\"position:absolute;left:0;top:0;width:0;height:0;isolation:isolate;\">{a}{bimg}</div>"

# ---------- 2. reward page ----------
REWARDS = [("Finish Aftershock on Grave Quake.", "Bone", "Setup: Gravebreaker", GOLD),
           ("Earn Brittle Bones.", "Bone", "Seal", MUTED),
           ("Defeat Vael Marrowcrown.", "None", "Seal", MUTED)]

def reward_page(v):
    s = dim(.45)
    X, Y, W, H = 150, 130, 1620, 808
    s += window(X, Y, W, H)
    s += panel(194, 164, 520, 68, "#0d1513", "Frame_Box_Medium_23_Variant_01", .1, inset=3)
    s += mark(236, 198, 44, GOLD)
    s += text("DEEDS DONE", 268, 164, 430, 68, 42, PARCH, "disp", "left", "letter-spacing:1px;")
    s += text("Marrowgate  ·  Battle 6 of 14", 740, 164, 500, 68, 24, MUTED)
    s += rule(194, 246, 1532, BRONZE, 16)
    m = MOUNT[v]
    if v == "c":
        s += sheet(184, 262, 770, 566, "#25221e")
    for i, (sent, dm, sub, col) in enumerate(REWARDS):
        x, y, w, h = 194, 268 + i * 190, 750, 176
        if v == "a":
            s += nine("Bar_Parchment_01", x, y, w, h, .9, "#1b2026" if i % 2 == 0 else "#20262d", slices=(300, 40, 80, 20))
        elif v == "b":
            s += nine("Box_Medium_Parchment_01", x, y, w, h, .3, "#161a20")
        else:
            if i: s += img("Line_Horizontal_02", x + 30, y - 10, w - 60, 10, hexa(BRONZE, .35))
        s += seal(x + 92, y + h / 2, 110, dm, "lit", m)
        s += text(sent, x + 180, y + h / 2 - 42, w - 200, 40, 26, PARCH, "body", "left", "white-space:nowrap;")
        s += text(sub, x + 180, y + h / 2 + 4, w - 200, 34, 24, col, "body", "left")
    # new setup half: the skill, the greatsword change, the look
    bone = DOM["Bone"]
    if v == "a":
        s += panel(976, 268, 750, 560, frame="Frame_Box_Medium_05_Variant_02")
    elif v == "c":
        s += sheet(970, 262, 762, 572, "#25221e")
    if v == "b":   # the banner is 2 of 4: the setup is new, its look is not earned yet
        s += look_locked(1000, 290, 300, 0, "Bone", pic_h=280)
    else:
        s += look_box(1000, 290, 300, 520, "Bone", v)
    tx, tw = 1330, 372
    s += text("NEW SETUP", tx, 286, tw, 34, 26, GOLD, "body", "left", "letter-spacing:3px;")
    s += text("GRAVEBREAKER", tx, 320, tw, 62, 48, PARCH, "disp", "left", "letter-spacing:1px;white-space:nowrap;")
    s += capd("YOU BEGIN WITH", tx, 396, tw, BRONZE)
    s += icon("FX_Glow_01", tx + 32, 460, 120, "rgba(242,194,90,.35)")
    s += badge(tx + 32, 460, 60, "Bonebreaker", "Bone", state="focus")
    s += text("Bonebreaker", tx + 76, 438, tw - 76, 44, 32, PARCH, "disp", "left", "letter-spacing:1px;white-space:nowrap;")
    s += capd("YOUR GREATSWORD", tx, 512, tw, bone["ink"])
    s += text(MAIN["Bone"], tx, 546, tw, 152, 24, PARCH, "body", "left", valign="top")
    s += rule(tx, 712, tw, "#5a5d66", 12)
    s += text("Choose it when you start a march.", tx, 732, tw, 64, 24, MUTED, "body", "left", valign="top")
    s += button(1396, 846, 330, 56, "Continue", state="focus", size=26)
    return s

# ---------- 3. result window block ----------
THIS_MARCH = [("Finish Aftershock on Grave Quake.", "Bone"), ("Finish Bone Spray on Bonebreaker.", "Bone"),
              ("Finish Frost Road on Rime Stomp.", "Frost"), ("Earn Brittle Bones.", "Bone"),
              ("Defeat Vael Marrowcrown.", "None"), ("Defeat Hrimgar the Pale Warden.", "None")]

def result_block(v):
    s = dim(.55)
    X, Y, W, H = 270, 70, 1380, 810
    s += window(X, Y, W, H)
    s += panel(X + 56, Y + 26, 228, 68, "#0d1513", "Frame_Box_Medium_23_Variant_01", .1, inset=3)
    s += icon("Menu_Trophy_01", X + 96, Y + 60, 36, "#c9a25a")
    s += text("VICTORY", X + 122, Y + 26, 150, 68, 40, PARCH, "disp", "left", "letter-spacing:1px;")
    s += text("Marrowgate", X + 314, Y + 26, 500, 68, 30, PARCH)
    s += rule(X + 56, Y + 108, W - 112, BRONZE, 14)
    s += text("The march is won. The Keep has fallen.", X + 60, Y + 132, 900, 36, 26, PARCH)
    for i, (lab, val) in enumerate([("TIME", "61:40"), ("KILLS", "4,812"), ("ELITES SLAIN", "9"), ("LEVEL REACHED", "34")]):
        cx = X + 190 + i * 334
        s += text(lab, cx - 150, Y + 186, 300, 30, 24, MUTED, "body", "center", "letter-spacing:1px;")
        s += text(val, cx - 150, Y + 218, 300, 44, 34, PARCH, "body", "center")
    bx, by = 320, 360
    m = MOUNT[v]
    if v == "c":
        s += sheet(bx - 26, by - 22, 1332, 424, "#25221e")
    s += caption("DEEDS THIS MARCH", bx, by, 1280, GOLD, 24)
    for i, (sent, dm) in enumerate(THIS_MARCH):
        cx = bx + (0 if i < 3 else 648); ry = by + 40 + (i % 3) * 72
        if v == "a":
            s += nine("Bar_Parchment_01", cx, ry, 632, 64, .55, "#1b2026" if i % 2 == 0 else "#20262d", slices=(300, 40, 80, 20))
        elif v == "b":
            s += nine("Box_Medium_Parchment_01", cx, ry, 632, 64, .2, "#1b2026")
        s += seal(cx + 32, ry + 32, 48, dm, "lit", m, glow=False)
        s += text(sent, cx + 68, ry, 556, 64, 24, PARCH, "body", "left", "white-space:nowrap;")
    ey = by + 268
    s += caption("NEW SETUPS", bx, ey, 600, GOLD, 24)
    s += caption("NEXT SETUP", bx + 648, ey, 600, BRONZE, 24)
    for j, (nm, dm, held, sub, locked) in enumerate([("Gravebreaker", "Bone", "Bonebreaker", "Bonebreaker in hand", False),
                                                     ("Headsman", "Hex", "Marking Thrust", "Finish any Hex Path.", True)]):
        ex = bx + j * 648; ey2 = ey + 36
        if v == "b":
            s += banner5(ex, ey2, 320, 72, LOCKC if locked else DOM[dm]["cloth"])
        elif v == "a":
            s += nine("Bar_Parchment_01", ex, ey2, 632, 72, .6, "#1b2026", slices=(300, 40, 80, 20))
        if not locked:
            s += icon("FX_Glow_01", ex + 40, ey2 + 36, 110, "rgba(242,194,90,.35)")
        s += badge(ex + 40, ey2 + 36, 56, held, dm, .35 if locked else 1.0, "normal" if locked else "focus")
        if locked: s += lockicon(ex + 56, ey2 + 52, 26)
        s += text(nm, ex + 82, ey2, 220, 72, 36, MUTED if locked else PARCH, "disp", "left", "white-space:nowrap;")
        s += text(sub, ex + 340, ey2, 290, 72, 24, PARCH if locked else MUTED, "body", "left", "white-space:nowrap;")
    s += rule(X + 56, Y + H - 120, W - 112, "#5a5d66", 12)
    s += button(X + 56, Y + H - 92, 300, 60, "Continue", state="focus", size=26)
    s += button(X + W - 356, Y + H - 92, 300, 60, "Quit to title", size=26)
    return s
LOCKC = "#403a52"

# ---------- 4. states ----------
STATES = [("Defeat the Pale Regent as the Knight-Marshal.", "None", "lit", "Done", POS),
          ("Defeat 8 Lords as the Knight-Marshal.", "None", "empty", "Look: Dark Knight", GOLD),
          ("Defeat the Pale Regent in the Storm.", "None", "locked", "", MUTED)]

def states(v):
    s = dim(.7)
    s += window(40, 40, 1840, 1000)
    m = MOUNT[v]
    s += caption("DEED ROWS", 70, 80, 820, BRONZE, 24)
    if v == "c":
        s += sheet(56, 112, 848, 330, "#25221e")
    y = 126
    for i, (sent, dm, st, right, rc) in enumerate(STATES):
        h = 96 if st == "locked" else 72
        x, w = 70, 820
        if v == "a":
            s += nine("Bar_Parchment_01", x, y, w, h, .6, "#1b2026" if i % 2 == 0 else "#20262d", slices=(300, 40, 80, 20))
        elif v == "b":
            s += nine("Box_Medium_Parchment_01", x, y, w, h, .22, "#1b2026")
        elif i:
            s += img("Line_Horizontal_02", x + 20, y - 8, w - 40, 10, hexa(BRONZE, .35))
        if st == "locked":
            s += img("Greeble_Pattern_01_Left", x + 6, y + 4, w - 12, h - 8, style="opacity:.12;")
        s += seal(x + 40, y + (36 if st != "locked" else 48), 48, dm, st, m, glow=False)
        if st == "locked":
            s += text(sent, x + 80, y + 8, w - 100, 36, 24, MUTED, "body", "left", "white-space:nowrap;")
            s += text("Defeat the Pale Regent to open the Storm.", x + 80, y + 48, w - 100, 36, 24, PARCH, "body", "left", "white-space:nowrap;")
        else:
            s += text(sent, x + 80, y, 520, h, 24, PARCH if st == "lit" else MUTED, "body", "left", "white-space:nowrap;")
            s += text(right, x + 580, y, 220, h, 24, rc, "body", "right", "white-space:nowrap;")
        y += h + 14
    # title button with its lit pip
    s += caption("TITLE BUTTON", 930, 80, 910, BRONZE, 24)
    s += img("ICON_SM_Prop_Scroll_01_DarkFantasy", 940, 134, 64, 64, fit=False)
    s += button(1016, 136, 300, 60, "Deeds", size=28)
    s += icon("FX_Glow_Dot_01", 1284, 166, 30, "rgba(242,194,90,.9)")
    s += icon("Sigil_Diamond_Medium_01", 1284, 166, 16, GOLD)
    s += text("A new Deed since you last looked.", 1340, 136, 500, 60, 24, MUTED, "body", "left")
    # battle plate at double size
    s += caption("BATTLE PLATE, DOUBLE SIZE", 930, 236, 910, BRONZE, 24)
    ax = 1444 if v == "c" else 1456
    s += box(910, 270, 950, 236, scaled(-ax * 2 + 14, 290 - 270 - 36 * 2 + (14 if v == "c" else 0), 2, battle_plate(v)), "overflow:hidden;")
    # seals grid
    s += caption("SEALS", 70, 512, 1760, BRONZE, 24)
    cols = [("Frost", "Frost", "lit"), ("Hex", "Hex", "lit"), ("Blood", "Blood", "lit"), ("Bone", "Bone", "lit"),
            ("Gold", "None", "lit"), ("Empty", "Frost", "empty"), ("Locked", "Hex", "locked")]
    for k, (lab, dm, st) in enumerate(cols):
        cx = 230 + k * 244
        s += text(lab, cx - 110, 552, 220, 32, 24, DOM[dm]["ink"] if st == "lit" else MUTED, "body", "center")
        s += seal(cx, 686, 150, dm, st, m)
        s += seal(cx, 846, 60, dm, st, m)
        s += seal(cx, 946, 34, dm, st, m, glow=False)
    for lab, yy in (("150", 686), ("60", 846), ("34", 946)):
        s += text(lab + " px", 80, yy - 16, 90, 32, 24, MUTED, "body", "left")
    return s

def pieces(v):
    s = quarter(0, 0, battle_plate(v), BATTLE)
    s += quarter(1920, 0, reward_page(v), MAP, "filter:blur(2px);")
    s += quarter(0, 1080, result_block(v), RESULT, "filter:blur(3px);")
    s += quarter(1920, 1080, states(v), HALL, "filter:blur(3px);")
    page(f"pieces_{v}.html", s, None, f"Pieces - {v.upper()}", 3840, 2160)

if __name__ == "__main__":
    for a in (sys.argv[1:] or ["a", "b", "c"]):
        pieces(a)
