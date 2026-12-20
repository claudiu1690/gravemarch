# Deeds page, three directions: python deeds.py a|b|c
import sys
from dlib import *

DETAIL_MUTED = "The sweep sends a crescent of ice flying ahead through foes, hurting and Chilling them."

def tabs_a():
    o = ""
    for i, (lab, cnt, ico) in enumerate(TABS):
        x, y, w, h = 116, 184 + i * 96, 280, 84
        sel = i == 0
        o += focusplate(x, y, w, h, glow=False) if sel else panel(x, y, w, h)
        o += icon(ico, x + 44, y + h / 2, 40, GOLD if sel else MUTED)
        o += text(lab, x + 74, y, 120, h, 32, "#fff3cf" if sel else PARCH, "disp", "left", "letter-spacing:1px;")
        o += text(cnt, x + 168, y, 88, h, 24, GOLD if sel else MUTED, "body", "right", "white-space:nowrap;")
    return o

def detail(x, y, w, h, mount, cx, ring, rows, fx="Sigil_Ring_Large_02"):
    """Winter Edge detail. rows: dict of y positions."""
    o = panel(x, y, w, h, frame="Frame_Box_Medium_05_Variant_02")
    o += seal(cx, rows["seal"], rows["sealsize"], "Frost", "lit", mount, ring_fx=(fx, ring, .25))
    tx, tw = x + 20, w - 40
    o += text("WINTER EDGE", tx, rows["name"], tw, 56, rows["namesize"], PARCH, "disp", "center", "letter-spacing:1px;")
    o += text("Frost  ·  Rime Sweep", tx, rows["tag"], tw, 32, 24, DOM["Frost"]["ink"], "body", "center")
    o += rule(tx + 10, rows["rule"], tw - 20, BRONZE, 14)
    o += caption("THE DEED", tx + 10, rows["deed"], tw - 20, BRONZE, 24)
    o += text("Finish Winter Edge on Rime Sweep.", tx + 10, rows["sent"], tw - 20, rows["senth"], rows["sentsize"], PARCH, "body", "left", valign="top")
    o += text(DETAIL_MUTED, tx + 10, rows["muted"], tw - 20, rows["mutedh"], 24, MUTED, "body", "left", valign="top")
    o += caption("OPENED", tx + 10, rows["opened"], tw - 20, GOLD, 24)
    return o

def deeds_a():
    s = dim(.62)
    s += window(80, 60, 1760, 960)
    s += header(152, 112, 200, 80, 376, 80, 540, 104, 250, 820, 86, 86, (1084, 1324, 1564), 250)
    s += rule(116, 160, 1688, BRONZE, 14)
    s += tabs_a()
    # next setup
    x, y = 116, 580
    s += panel(x, y, 280, 300)
    s += caption("NEXT SETUP", x + 20, y + 16, 240, BRONZE, 24)
    s += badge(x + 52, y + 92, 64, "Marking Thrust", "Hex", .35)
    s += lockicon(x + 74, y + 114, 30)
    s += text("Headsman", x + 96, y + 60, 170, 44, 36, MUTED, "disp", "left")
    s += text("Marking Thrust", x + 96, y + 102, 170, 30, 24, DOM["Hex"]["ink"], "body", "left", "white-space:nowrap;")
    s += rule(x + 20, y + 150, 240, "#5a5d66", 12)
    s += text("Finish any Hex Path with the <nobr>Knight-Marshal.</nobr>", x + 20, y + 172, 244, 100, 24, PARCH, "body", "left", valign="top")
    s += button(116, 936, 280, 52, "Back", size=24)
    # column captions
    s += text("SKILL", 500, 182, 240, 30, 24, BRONZE, "body", "left", "letter-spacing:2px;")
    s += text("ITS TWO PATHS", 780, 182, 400, 30, 24, BRONZE, "body", "left", "letter-spacing:2px;")
    # rows
    for i, (sk, dm, ico, paths) in enumerate(SKILLS):
        ry = 218 + i * 47
        tint = "#1b2026" if i % 2 == 0 else "#20262d"
        s += nine("Bar_Parchment_01", 420, ry, 880, 42, .5, tint, slices=(300, 40, 80, 20))
        s += img("Sigil_Diamond_Medium_01", 425, ry + 14, 14, 14, DOM[dm]["ink"])
        s += socket(468, ry + 21, 38, ico, DOM[dm]["ink"], fill="#12151b")
        s += text(sk, 498, ry, 260, 42, 26, PARCH, "body", "left", "white-space:nowrap;")
        for j, (pn, done) in enumerate(paths):
            px = 780 + j * 270
            if sk == FOCUS[0] and j == FOCUS[1]:
                s += img("FX_Glow_01", px - 40, ry - 20, 320, 82, "rgba(242,194,90,.42)", fit=False)
                s += nine("Frame_Bar_Large_17_Background", px - 22, ry - 2, 268, 46, 46 / 377, SEL)
                s += nine("Frame_Bar_Large_17", px - 26, ry - 4, 276, 50, 50 / 377, style=GOLDF)
            s += seal(px, ry + 21, 34, dm, "lit" if done else "empty", "ring12", glow=False)
            s += text(pn, px + 24, ry, 216, 42, 24, PARCH if done else MUTED, "body", "left", "white-space:nowrap;")
    # detail
    X, Y, W, H = 1324, 184, 480, 746
    rows = dict(seal=300, sealsize=150, name=388, namesize=46, tag=446, rule=490, deed=506, sent=540, senth=68, sentsize=26,
                muted=612, mutedh=96, opened=722)
    s += detail(X, Y, W, H, "ring12", 1564, 230, rows)
    s += badge(1386, 790, 56, "Rime Sweep", "Frost")
    s += text("Setup: Rimebound", 1424, 752, 360, 36, 28, GOLD, "body", "left")
    s += text("You begin with Rime Sweep in hand.", 1424, 790, 360, 64, 24, PARCH, "body", "left", valign="top")
    s += icon("Sigil_Diamond_Medium_01", 1362, 896, 14, POS)
    s += text("Done", 1378, 878, 200, 36, 28, POS)
    page("deeds_a.html", s, HALL, "Deeds - A Iron Ledger")

def deeds_b():
    s = dim(.62)
    s += window(40, 50, 1840, 980)
    s += header(112, 110, 160, 78, 360, 78, 520, 102, 300, 850, 92, 92, (1124, 1364, 1604), 260)
    for i, (lab, cnt, ico) in enumerate(TABS):
        x, y, w, h = 76 + i * 308, 158, 300, 52
        sel = i == 0; sc = h / 236.0
        if sel: s += img("FX_Glow_01", x - 30, y - 20, w + 60, h + 40, "rgba(242,194,90,.30)", fit=False)
        s += nine("Frame_Bar_Medium_11_Background", x + 4, y + 4, w - 8, h - 8, sc, SEL if sel else "#1a1f25")
        s += nine("Frame_Bar_Medium_11", x, y, w, h, sc, style=GOLDF if sel else "filter:saturate(.25) brightness(.9);")
        s += text(lab + f"<span style='display:inline;font-family:Museum,serif;font-size:24px;text-transform:none;color:{GOLD if sel else MUTED};margin-left:14px;letter-spacing:0'>{cnt}</span>",
                  x + 10, y, w - 20, h, 30, "#fff3cf" if sel else PARCH, "disp", "center", "letter-spacing:1px;white-space:nowrap;")
    s += rail(76, 222, 1400)
    counts = {"None": "3 of 4", "Frost": "4 of 6", "Hex": "0 of 8", "Blood": "0 of 8", "Bone": "2 of 4"}
    setups = {st[1]: st for st in SETUPS}
    for ci, dm in enumerate(ORDER):
        cx, cw = 76 + ci * 282, 272
        d = DOM[dm]
        s += banner_head(cx, 232, cw, 180, d["cloth"], tail=116)
        s += icon(d["icon"], cx + cw / 2, 268, 48, d["ink"])
        s += text(d["name"].upper(), cx, 292, cw, 40, 34, PARCH, "disp", "center", "letter-spacing:1px;")
        s += text(counts[dm], cx, 330, cw, 30, 24, d["ink"] if dm != "None" else GOLD, "body", "center")
        sk = [k for k in SKILLS if k[1] == dm]
        y = 420
        for (name, _, ico, paths) in sk:
            s += nine("Box_Medium_Parchment_01", cx, y, cw, 98, .2, "#1b2026")
            s += socket(cx + 26, y + 21, 36, ico, d["ink"], fill="#12151b")
            s += text(name, cx + 52, y + 3, 212, 36, 24, PARCH, "body", "left", "white-space:nowrap;")
            for j, (pn, done) in enumerate(paths):
                py = y + 37 + j * 29
                if name == FOCUS[0] and j == FOCUS[1]:
                    s += img("FX_Glow_01", cx - 30, py - 14, cw + 60, 58, "rgba(242,194,90,.42)", fit=False)
                    s += nine("Frame_Bar_Large_17_Background", cx + 8, py - 1, cw - 16, 31, 31 / 377, SEL)
                    s += nine("Frame_Bar_Large_17", cx + 4, py - 3, cw - 8, 35, 35 / 377, style=GOLDF)
                s += seal(cx + 28, py + 15, 30, dm, "lit" if done else "empty", "diamond", glow=False)
                s += text(pn, cx + 50, py, 212, 30, 24, PARCH if done else MUTED, "body", "left", "white-space:nowrap;")
            y += 103
        # setup card at the foot of the banner, with the LOOK line: the banner count is the progress to the look
        nm, _, held, state, short, sent = setups[dm]
        top = y - 1
        ch = 950 - top
        s += panel(cx, top, cw, ch, "#141a20", "Frame_Box_Medium_23_Variant_01", .08, inset=3)
        def lookline(ly):
            o = text("LOOK", cx + 16, ly, 70, 30, 24, BRONZE, "body", "left", "letter-spacing:1px;")
            if dm == "None":
                return o + text("Own armour", cx + 86, ly, cw - 100, 30, 24, MUTED, "body", "left", "white-space:nowrap;")
            got, of = BANNER[dm]
            o += lockicon(cx + 100, ly + 15, 24)
            return o + text(f"{got} of {of}", cx + 118, ly, cw - 134, 30, 24, d["ink"], "body", "left", "white-space:nowrap;")
        if state == "locked":
            s += badge(cx + 40, top + 40, 50, held, dm, .35)
            s += lockicon(cx + 56, top + 54, 26)
            s += text(nm, cx + 76, top + 6, cw - 90, 34, 30, MUTED, "disp", "left", "white-space:nowrap;")
            s += text("Locked", cx + 76, top + 38, cw - 90, 28, 24, MUTED, "body", "left")
            s += lookline(top + ch - 44)
        else:
            if state == "new":
                s += icon("FX_Glow_01", cx + 46, top + 86, 170, "rgba(242,194,90,.40)")
            s += caption("SETUP", cx + 16, top + 12, cw - 32, BRONZE, 24)
            s += badge(cx + 46, top + 86, 56, held, dm, state=("focus" if state == "new" else "normal"))
            s += text(nm, cx + 82, top + 48, cw - 92, 42, 34, PARCH, "disp", "left", "white-space:nowrap;")
            stt = {"new": ("New", GOLD), "open": ("Open", POS), "last": ("Open", POS)}[state]
            s += text(stt[0], cx + 82, top + 88, cw - 92, 30, 24, stt[1], "body", "left")
            hold = "Greatsword only" if dm == "None" else held + " in hand"
            s += text(hold, cx + 16, top + 126, cw - 32, 32, 24, MUTED, "body", "left", "white-space:nowrap;")
            if ch > 260:
                s += rule(cx + 16, top + 166, cw - 32, "#5a5d66", 12)
                s += text(sent, cx + 16, top + 184, cw - 32, ch - 240, 24, PARCH, "body", "left", valign="top")
            s += lookline(top + ch - 44)
    # detail
    X, Y, W, H = 1496, 222, 348, 728
    rows = dict(seal=318, sealsize=130, name=396, namesize=44, tag=450, rule=490, deed=504, sent=536, senth=64, sentsize=24,
                muted=606, mutedh=124, opened=740)
    s += detail(X, Y, W, H, "diamond", 1670, 200, rows)
    s += badge(1540, 800, 48, "Rime Sweep", "Frost")
    s += text("Setup: Rimebound", 1572, 772, 252, 34, 26, GOLD, "body", "left", "white-space:nowrap;")
    s += text("You begin with Rime Sweep in hand.", 1572, 806, 252, 64, 24, PARCH, "body", "left", valign="top")
    s += icon("Sigil_Diamond_Medium_01", 1524, 916, 14, POS)
    s += text("Done", 1540, 898, 200, 36, 28, POS)
    s += button(76, 962, 220, 48, "Back", size=24)
    page("deeds_b.html", s, HALL, "Deeds - B Standards")

def deeds_c():
    s = dim(.62)
    s += window(80, 60, 1760, 960)
    s += header(152, 112, 200, 80, 376, 80, 540, 104, 250, 820, 86, 86, (1084, 1324, 1564), 250)
    # bookmarks behind the pages
    for i, (lab, cnt, ico) in enumerate(TABS):
        x = 136 + i * 220; sel = i == 0
        top = 140 if sel else 154
        s += cloth("Flag_01", x, top, 210, 334, "#6b4a1c" if sel else "#2a3038", shade=1.25)
        s += text(lab + f"<span style='display:inline;font-family:Museum,serif;font-size:24px;text-transform:none;color:{GOLD if sel else MUTED};margin-left:10px;letter-spacing:0'>{cnt}</span>",
                  x + 6, top + 4, 198, 56, 28, "#fff3cf" if sel else PARCH, "disp", "center", "white-space:nowrap;")
    # pages and spine
    s += sheet(116, 216, 904, 714, "#25221e")
    s += sheet(1040, 216, 764, 714, "#2a2621")
    s += nine("Bar_Vertical_01", 1016, 210, 24, 726, .3, slices=(0, 250, 0, 250))
    # lines
    for i, (sk, dm, ico, paths) in enumerate(SKILLS):
        ly = 240 + i * 44; d = DOM[dm]
        s += icon(DOM[dm]["icon"], 152, ly + 20, 24, hexa(d["ink"], .8))
        s += socket(184, ly + 20, 36, ico, d["ink"], fill="#12151b")
        s += text(sk, 212, ly, 250, 40, 26, PARCH, "body", "left", "white-space:nowrap;")
        for j, (pn, done) in enumerate(paths):
            px = 492 + j * 270
            if sk == FOCUS[0] and j == FOCUS[1]:
                s += img("FX_Glow_01", px - 50, ly - 22, 330, 84, "rgba(242,194,90,.40)", fit=False)
                s += nine("Bar_Parchment_01", px - 21, ly - 5, 276, 50, .5, "#c9973f", slices=(300, 40, 80, 20), tex=False)
                s += nine("Bar_Parchment_01", px - 18, ly - 2, 270, 44, .5, SEL, slices=(300, 40, 80, 20))
            s += seal(px, ly + 20, 34, dm, "lit" if done else "empty", "ring", glow=False)
            s += text(pn, px + 24, ly, 224 if j else 230, 40, 24, PARCH if done else MUTED, "body", "left", "white-space:nowrap;")
        if i in (1, 4, 8, 12):
            s += img("Line_Horizontal_02", 140, ly + 41, 860, 8, hexa(BRONZE, .3))
    # right page: the big seal
    fr = DOM["Frost"]
    s += icon("FX_Glow_04", 1422, 372, 420, hexa(fr["ink"], .30))
    s += icon("Sigil_Ring_Large_04", 1422, 372, 320, hexa(fr["ink"], .22))
    s += seal(1422, 372, 230, "Frost", "lit", "ring", glow=False)
    s += nine("Bar_Scroll_01", 1182, 484, 480, 84, 84 / 222.0, slices=(524, 0, 490, 0), tex=False)
    s += text("WINTER EDGE", 1182, 484, 480, 84, 44, "#2a1d12", "disp", "center", "text-shadow:none;letter-spacing:1px;")
    s += text("Frost  ·  Rime Sweep", 1090, 574, 664, 34, 24, fr["ink"], "body", "center")
    s += text("Finish Winter Edge on Rime Sweep.", 1090, 618, 664, 44, 30, PARCH, "body", "center")
    s += text(DETAIL_MUTED, 1110, 668, 624, 64, 24, MUTED, "body", "center", valign="top")
    s += rule(1150, 746, 544, GOLD, 14)
    s += badge(1122, 836, 60, "Rime Sweep", "Frost")
    s += text("Setup: Rimebound", 1164, 780, 490, 44, 36, GOLD, "disp", "left", "letter-spacing:1px;")
    s += text("You begin with Rime Sweep in hand. Frost cards from the first battle.", 1164, 826, 490, 64, 24, PARCH, "body", "left", valign="top")
    s += icon("Sigil_Diamond_Medium_01", 1660, 254, 14, POS)
    s += text("Done", 1676, 236, 110, 36, 28, POS)
    s += button(116, 944, 220, 48, "Back", size=24)
    page("deeds_c.html", s, HALL, "Deeds - C Tome")

if __name__ == "__main__":
    for a in (sys.argv[1:] or ["a", "b", "c"]):
        globals()["deeds_" + a]()
