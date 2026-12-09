from lib import *
BG = "Logs/fields_map/demon_fields_full.png"
# Sample state: Line 4 of 9, three choices, one elite. Content strings follow MarchSpoils / RuneBook.
OPTS = [
    dict(n=1, name="Rimewatch", field="Rimewatch", faction="Pale Court", kind="battle", pos=(905, 392),
         battle="4 waves", spoils=[("Frost", "+2 Frost", None)]),
    dict(n=2, name="Mirewake", field="Blackfen", faction="Cinder Host", kind="elite", pos=(962, 622), captain="Corvin Blackbriar",
         battle="4 waves. Ends when the Captain falls.", spoils=[("Hex", "Rune of the First Blow", "Your first hit on any foe Curses it.")]),
    dict(n=3, name="Hollowfane", field="Vesper Abbey", faction="Pale Court", kind="battle", pos=(800, 772),
         battle="4 waves", spoils=[("Bone", "+2 Bone", None)]),
]
KICON = {"battle": "Status_Attack_02", "elite": "Map_Skull_01", "lord": "SPR_DarkFantasyMenus_Icon_Helmet_01", "keep": "Map_Home_01"}
FICON = {"Pale Court": "Status_Dead_01", "Cinder Host": "Map_Monster_01"}
def header(line=4):
    s = panel(40, 34, 420, 92, "#10151b")
    s += text(f"Line {line} of 9", 64, 40, 200, 44, 28)
    s += text("THE MARCH", 258, 40, 180, 44, 18, BRONZE, "body", "right", "letter-spacing:2px;")
    # nine pips: won (green), current (gold), ahead (empty). Lord lines 3, 6, 8 and the Keep (9) carry a red mark.
    for i in range(9):
        cx = 78 + i * 43; cy = 98; n = i + 1
        threat = n in (3, 6, 8, 9)
        D = "SPR_DarkFantasy_Frame_Diamond_01_Background"
        if n < line: s += img(D, cx - 10, cy - 10, 20, 20, "#5fae6b")
        elif n == line: s += icon("FX_Glow_01", cx, cy, 56, "rgba(242,194,90,.7)") + img(D, cx - 13, cy - 13, 26, 26, GOLD)
        else: s += img(D, cx - (12 if n == 9 else 9), cy - (12 if n == 9 else 9), 24 if n == 9 else 18, 24 if n == 9 else 18, "#b53a30" if threat else "#565a63")
        s += img("SPR_DarkFantasy_Frame_Diamond_04", cx - 15, cy - 15, 30, 30, style="opacity:.9")
    s += button(44, 138, 180, 48, "Runes", key="G", size=21)
    s += button(230, 138, 230, 48, "Skills and stats", key="Tab", size=19)
    return s
def prompt(msg="Choose your next battle - one is an elite battle"):
    return panel(558, 34, 804, 68, "#10151b") + icon("Map_Skull_01", 596, 68, 26, RED) + text(msg, 618, 34, 724, 68, 27, PARCH, "body", "center")
def past():
    s = ""
    for (x, y) in [(560, 566), (498, 774), (684, 948)]:   # territories passed by
        s += img("SPR_DarkFantasy_Frame_Diamond_01_Background", x - 13, y - 13, 26, 26, "#3d4047") + img("SPR_DarkFantasy_Frame_Diamond_04", x - 17, y - 17, 34, 34, style="opacity:.7")
    for (x, y) in [(300, 880), (470, 640), (612, 806)]:   # lines you won on
        s += img("SPR_DarkFantasy_Frame_Diamond_01_Background", x - 17, y - 17, 34, 34, "#2f7a45") + img("SPR_DarkFantasy_Frame_Diamond_04", x - 22, y - 22, 44, 44)
        s += icon("Map_Flag_01", x + 1, y, 18, "#d9f2dc")
    x, y = 700, 612                                         # current position
    s += icon("FX_Glow_01", x, y, 110, "rgba(111,191,122,.45)")
    s += img("SPR_DarkFantasy_Frame_Diamond_01_Background", x - 22, y - 22, 44, 44, "#2f7a45") + img("SPR_DarkFantasy_Frame_Diamond_04", x - 27, y - 27, 54, 54)
    s += icon("Map_Flag_01", x + 1, y, 22, "#eafbe9")
    s += panel(x - 78, y + 34, 156, 38, "#10151b", fscale=.07, inset=3) + text("You are here", x - 78, y + 34, 156, 38, 19, PARCH, "body", "center")
    return s
def node(o, focus=False, tag=True, others_dim=False):
    x, y = o["pos"]; k = o["kind"]; s = ""
    st = "focus" if focus else "choice"
    s += diamond(x, y, 76 if focus else 68, KICON[k], k, st, "#ffd9cf" if k != "battle" else PARCH)
    s += keycap(str(o["n"]), x - 54, y + 8, 28)                                     # key number, bottom left
    dom, _, _ = o["spoils"][0]
    s += socket(x + 42, y + 24, 38, DICON[dom], INK[dom])                           # spoil badge, bottom right
    if tag:
        w = 30 + len(o["name"]) * 15
        s += panel(x - w / 2, y + 50, w, 36, "#10151b" if k == "battle" else "#2a0f0e", fscale=.07, inset=3, fstyle=GOLDF if focus else "")
        s += text(o["name"], x - w / 2, y + 50, w, 36, 25, GOLD if focus else PARCH, "disp", "center", "letter-spacing:1px;")
    return s
def row(x, y, w, ico, tint, main, sub=None, maincol=PARCH, isize=30, msize=22):
    s = icon(ico, x + 20, y + 17, isize, tint) + text(main, x + 50, y, w - 50, 34, msize, maincol)
    if sub: s += text(sub, x + 50, y + 32, w - 50, 50, 18, "#d6ccb4", "body", "left", valign="top")
    return s
def details(o, x, y, w, with_head=True, footer=True):
    """The THREAT / SPOILS block (note 3). Returns (html, height)."""
    s = ""; cy = y; k = o["kind"]
    if with_head:
        s += diamond(x + 44, cy + 44, 62, KICON[k], k, "normal", "#ffd9cf" if k != "battle" else PARCH)
        s += text(o["name"], x + 86, cy + 12, w - 100, 40, 36, GOLD, "disp", "left", "letter-spacing:1px;")
        s += icon("Map_Flag_01", x + 98, cy + 66, 18, MUTED) + text(f"{o['field']} field", x + 114, cy + 54, 240, 26, 18, MUTED)
        if k == "elite":
            s += nine("Frame_Bar_Small_01", x + w - 168, cy + 52, 150, 28, .22, "#7a1f1a", slices=(40, 40, 40, 40)) + text("ELITE BATTLE", x + w - 168, cy + 52, 150, 28, 16, "#ffe3da", "body", "center", "letter-spacing:1px;")
        cy += 96
    s += caption("THREAT", x + 20, cy, w - 40, "#d98a7c" if k != "battle" else BRONZE, 17); cy += 34
    if k == "elite": s += row(x + 20, cy, w - 40, "Map_Skull_01", RED, f"Captain {o['captain']}"); cy += 38
    if k == "lord": s += row(x + 20, cy, w - 40, "SPR_DarkFantasyMenus_Icon_Helmet_01", None, f"Lord {o['lord']}"); cy += 38
    s += row(x + 20, cy, w - 40, FICON[o["faction"]], PARCH, f"<i>Held by</i> {o['faction']}"); cy += 38
    s += row(x + 20, cy, w - 40, "Status_Attack_02", PARCH, o["battle"]); cy += 46
    s += caption("SPOILS", x + 20, cy, w - 40, GOLD, 17); cy += 34
    for dom, main, sub in o["spoils"]:
        if sub:
            s += socket(x + 40, cy + 22, 44, DICON[dom], INK[dom]) + text(main, x + 70, cy + 2, w - 90, 34, 22, GOLD)
            s += text(sub, x + 70, cy + 34, w - 90, 48, 18, "#e6dcc2", "body", "left", valign="top"); cy += 84
        else:
            s += row(x + 20, cy, w - 40, DICON[dom], INK[dom], main, None, GOLD, 32, 26); cy += 42
    if footer:
        s += rule(x + 20, cy + 2, w - 40, "#5a5d66", 10); cy += 14
        s += keycap(str(o["n"]), x + 22, cy + 6, 28) + icon("Mouse_Left", x + 72, cy + 20, 30, "#e9dcbd") + text("March here", x + 96, cy, 200, 40, 19, PARCH)
        cy += 44
    return s, cy - y
def footer_hints(x, y):
    s = keycap("1", x, y, 26) + keycap("2", x + 30, y, 26) + keycap("3", x + 60, y, 26) + text("Choose", x + 94, y - 4, 80, 34, 18, MUTED)
    s += icon("Arrow_Left", x + 196, y + 13, 26, "#e9dcbd") + icon("Arrow_Right", x + 224, y + 13, 26, "#e9dcbd") + text("Look", x + 244, y - 4, 60, 34, 18, MUTED)
    s += icon("Enter", x + 318, y + 13, 28, "#e9dcbd") + text("March", x + 338, y - 4, 70, 34, 18, MUTED)
    return s
def map_a():
    s = header() + prompt() + past()
    for o in OPTS: s += node(o, focus=o["n"] == 2)
    o = OPTS[1]; x, y, w = 1040, 446, 470
    body, h = details(o, x, y + 6, w)
    s += img("Indicator_Line_Horizontal_01", 1004, 618, 40, 8, GOLD)
    s += panel(x, y, w, h + 14, "#12161c", fstyle="") + body
    s += panel(1466, 1010, 428, 46, "#10151b", fscale=.07, inset=3) + footer_hints(1482, 1020)
    page("map_a.html", s, BG, "March map - option A: details on the node")
def details_compact(o, x, y, w):
    """Ledger version of the THREAT / SPOILS block: same rows, tighter pitch."""
    s = ""; cy = y; k = o["kind"]
    s += caption("THREAT", x + 18, cy, w - 36, "#d98a7c" if k != "battle" else BRONZE, 16); cy += 28
    if k == "elite": s += row(x + 18, cy, w - 36, "Map_Skull_01", RED, f"Captain {o['captain']}", isize=26, msize=20); cy += 32
    s += row(x + 18, cy, w - 36, FICON[o["faction"]], PARCH, f"<i>Held by</i> {o['faction']}", isize=26, msize=20); cy += 32
    s += row(x + 18, cy, w - 36, "Status_Attack_02", PARCH, o["battle"], isize=26, msize=20); cy += 38
    s += caption("SPOILS", x + 18, cy, w - 36, GOLD, 16); cy += 30
    for dom, main, sub in o["spoils"]:
        if sub:
            s += socket(x + 38, cy + 20, 40, DICON[dom], INK[dom]) + text(main, x + 68, cy, w - 86, 30, 20, GOLD)
            s += text(sub, x + 68, cy + 28, w - 86, 26, 17, "#e6dcc2", "body", "left", valign="top"); cy += 60
        else:
            s += row(x + 18, cy, w - 36, DICON[dom], INK[dom], main, None, GOLD, 28, 22); cy += 36
    return s, cy - y
def map_b():
    s = header() + prompt() + past()
    for o in OPTS: s += node(o, focus=o["n"] == 2, tag=False)
    # Docked ledger in the sea (bottom right). Safe box: x >= 1320, y >= 620. One column, 520 wide.
    x, w = 1372, 520; focus = 1; RH = 54
    hs = []
    for i, o in enumerate(OPTS):
        hs.append(RH + 30 + details_compact(o, 0, 0, w)[1] + 6 if i == focus else RH)
    total = 6 + sum(hs) + 6 * 2 + 10
    top = 1066 - total
    s += panel(x - 10, top - 8, w + 20, total + 12, "#0f1419")
    cy = top + 4
    for i, o in enumerate(OPTS):
        f = i == focus; k = o["kind"]
        s += panel(x, cy, w, hs[i], ("#33240f" if f else "#161b22") if k == "battle" or not f else "#2c1512", fscale=.1, inset=4, fstyle=GOLDF if f else "")
        s += keycap(str(o["n"]), x + 16, cy + 14, 26)
        s += diamond(x + 78, cy + RH / 2, 44, KICON[k], k, "normal", "#ffd9cf" if k != "battle" else PARCH)
        s += text(o["name"], x + 110, cy + 2, 220, RH - 4, 30, GOLD if f else PARCH, "disp", "left", "letter-spacing:1px;")
        dom, main, sub = o["spoils"][0]
        if k == "elite": s += nine("Frame_Bar_Small_01", x + w - 166, cy + 14, 150, 26, .2, "#7a1f1a", slices=(40, 40, 40, 40)) + text("ELITE BATTLE", x + w - 166, cy + 14, 150, 26, 15, "#ffe3da", "body", "center", "letter-spacing:1px;")
        else: s += icon(DICON[dom], x + w - 118, cy + RH / 2, 26, INK[dom]) + text(main, x + w - 100, cy, 92, RH, 22, GOLD)
        if f:
            s += icon("Map_Flag_01", x + 30, cy + RH + 12, 18, MUTED) + text(f"{o['field']} field", x + 46, cy + RH, 240, 26, 17, MUTED)
            s += icon("Enter", x + w - 142, cy + RH + 12, 26, "#e9dcbd") + text("March here", x + w - 122, cy + RH - 2, 110, 30, 18, PARCH)
            s += details_compact(o, x, cy + RH + 30, w)[0]
        cy += hs[i] + 6
    page("map_b.html", s, BG, "March map - option B: one docked ledger in the sea")
if __name__ == "__main__":
    map_a(); map_b()
