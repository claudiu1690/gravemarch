# Design 3 v2, screens v2_4 (Hard loadout), v2_5 (Sorcerer) and v2_6 (step 1, march running).
# Copied from design3.py (the approved v1 look); only what charsel_design3_v2_2026-12-19.md asks for is changed.
# The v1 captures in Temp/charsel_now were wiped (Unity clears Temp/ on start), so the pictures come from the
# surviving real captures: the hall capture in deeds_visuals/_build/backdrops/hall.png and the strip of seven
# YOUR LOOK crops cut from the v1 setup-picker captures (v2_b_knight_looks.png).
import os
from lib import *
from PIL import Image, ImageFont
HALL = "docs/briefs/deeds_visuals/_build/backdrops/hall.png"
LOOKS = "docs/briefs/charsel_redesign/_build/v2_b_knight_looks.png"   # 3150x800: 7 cells of 450
FONT = ROOT + "/Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold.ttf"
HUDI = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/"
ICO = {  # the game's own badge icons: Library.Icon("skill.<id>") or the skill's icon key (GMCoreLibrary.asset)
    "cleave": HUDI + "Icons_Status/ICON_DarkFantasy_Status_Attack_02_Stroke.png",
    "bolt": HUDI + "Icons_Stats/ICON_DarkFantasy_Stat_Magic_03_Stroke.png",
    "rimesweep": HUDI + "Icons_Inventory/ICON_DarkFantasy_Inventory_Swords_01_Stroke.png",
    "markingthrust": HUDI + "Icons_Status/ICON_DarkFantasy_Status_Targeted_01_Stroke.png",
    "rendingflurry": HUDI + "Icons_Status/ICON_DarkFantasy_Status_Wounded_01_Stroke.png",
    "bonebreaker": HUDI + "Icons_Inventory/ICON_DarkFantasy_Inventory_Boots_01_Stroke.png",
    "hoarfrost": HUDI + "Icons_Status/ICON_DarkFantasy_Status_Cold_01_Stroke.png",
    "witchmark": HUDI + "Icons_Status/ICON_DarkFantasy_Status_Cursed_01_Stroke.png",
    "redtide": HUDI + "Icons_Status/ICON_DarkFantasy_Status_Wet_01_Stroke.png",
    "charnelskull": HUDI + "Icons_Status/ICON_DarkFantasy_Status_Dead_01_Stroke.png",
}
POTION = HUDI + "Icons_Inventory/ICON_DarkFantasy_Inventory_Potions_01_Clean.png"
HAND = "ICON_DarkFantasyMenus_Hand_01_Clean"
RUNE = "ICON_DarkFantasyMenus_Currency_Rune_01_Clean"
SEAL = {None: "#2b2722", "Frost": "#1b3242", "Hex": "#2a2236", "Blood": "#3b1a1f", "Bone": "#302a20", "rule": "#3a2a14"}
ASH = "#c9c2b0"  # v2_5 only: "Nothing purple" -> the Hex word drawn in ash, not the game's violet Hex ink

def cap(src, sx, sy, sw, sh, x, y, w, h, style="", base=(1920, 1080)):
    """Region (sx,sy,sw,sh) of an image, in the given base pixel space, drawn into box (x,y,w,h)."""
    fx, fy = w / sw, h / sh
    return (f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;overflow:hidden;{style}\">"
            f"<div style=\"position:absolute;left:{-sx*fx:.1f}px;top:{-sy*fy:.1f}px;width:{base[0]*fx:.1f}px;height:{base[1]*fy:.1f}px;"
            f"background:url('{url(src)}') 0 0/100% 100% no-repeat;\"></div></div>")
def blurhall(bright=.4, blur=9):
    # only the clean part of the hall capture (no baked UI), blurred and darkened
    return (cap(HALL, 100, 80, 1337, 752, -40, -24, 2000, 1125, f"filter:blur({blur}px) brightness({bright});")
            + img("Background_Vignette_01", 0, 0, 1920, 1080, "rgba(0,0,0,.7)", fit=False))
def lockicon(cx, cy, size):
    return (icon("ICON_DarkFantasyMenus_Menu_Lock_Closed_01_Underlay", cx, cy, size * 1.25, "rgba(0,0,0,.85)")
            + icon("Menu_Lock_Closed_01", cx, cy, size, PARCH))
def tw(s, size=24):
    return ImageFont.truetype(FONT, size).getlength(s)
def badge(x, y, d, ico, seal, state="open", tint=None):
    """The picker's Badge: Ring_Small_12 recess (seal colour) + icon + ring frame (gold when chosen, grey when locked)."""
    s = ""
    if state == "chosen": s += icon("FX_Glow_01", x + d / 2, y + d / 2, d * 2, "rgba(242,194,90,.5)")
    s += img("Ring_Small_12_Background", x + d * .1, y + d * .1, d * .8, d * .8, seal)
    st = "opacity:.35;" if state == "locked" else ""
    if tint: s += img(ico, x + d * .22, y + d * .22, d * .56, d * .56, tint, st, fit=False)
    else: s += img(ico, x + d * .22, y + d * .22, d * .56, d * .56, style=st, fit=False)
    fs = GOLDF if state == "chosen" else ("filter:brightness(.6);" if state == "locked" else "")
    return s + img("Ring_Small_12_Variant_01", x, y, d, d, style=fs)
def topbar(step, hero="Knight-Marshal"):
    s = button(28, 24, 170, 56, "BACK", size=26)
    s += button(210, 24, 200, 56, "DEEDS", size=26, ico="Menu_Trophy_01")
    if step == 1:
        s += button(440, 24, 200, 56, "HERO", state="focus", size=26)
        s += img("Sigil_Diamond_Medium_01", 650, 46, 12, 12, BRONZE)
        s += button(672, 24, 200, 56, "LOADOUT", state="disabled", size=26)
    else:
        hw = int(tw(f"HERO · {hero}") + 90)
        s += button(440, 24, hw, 56, f"HERO · {hero}", size=24)
        s += img("Sigil_Diamond_Medium_01", 440 + hw + 8, 46, 12, 12, BRONZE)
        s += button(440 + hw + 28, 24, 200, 56, "LOADOUT", state="focus", size=26)
    return s

# ---------------- Step 1: HERO ----------------
def plate24(x, y, w, h, inner, gold=False):
    s = ""
    if gold: s += img("FX_Glow_01", x - 40, y - 26, w + 80, h + 52, "rgba(242,194,90,.30)", fit=False)
    s += panel(x, y, w, h, "#3a2a12" if gold else "#181d24", "Frame_Box_Medium_23_Variant_01", .08, GOLDF if gold else "", inset=3)
    return s + inner
def hero_half(c, src_cx, name, line, vows, march, hover):
    X, Y, W, H = c - 300, 112, 600, 928
    s = ""
    if hover: s += img("FX_Glow_01", X - 90, Y - 70, W + 180, H + 140, "rgba(242,194,90,.42)", fit=False)
    s += window(X, Y, W, H, "#262b2e")
    if hover: s += nine("Frame_Box_Large_04", X - 22, Y - 22, W + 44, H + 44, .2, style=GOLDF)
    px, py, pw, ph = c - 240, Y + 32, 480, 560
    sw, sh = 548, 640                       # same 190..830 rows of the hall as v1, a little wider so he is not cut
    s += cap(HALL, src_cx - sw / 2, 190, sw, sh, px, py, pw, ph)
    s += box(px, py, pw, ph, "", "background:linear-gradient(180deg,rgba(0,0,0,.25),rgba(0,0,0,0) 30%,rgba(0,0,0,0) 80%,rgba(0,0,0,.35));")
    s += nine("Frame_Box_Medium_05_Variant_01", px - 6, py - 6, pw + 12, ph + 12, .14, style=GOLDF if hover else "")
    ty = py + ph + 12
    s += text(name, X + 20, ty, W - 40, 72, 62, GOLD if hover else PARCH, "disp", "center", "letter-spacing:1px;")
    s += rule(c - 200, ty + 72, 400, BRONZE, 12)
    s += text(line, X + 40, ty + 86, W - 80, 64, 26, PARCH, "body", "center")
    if march:
        my = ty + 160
        s += plate24(c - 250, my, 500, 80,
                     text("On the march", c - 250, my + 8, 500, 30, 26, GOLD, "body", "center", "white-space:nowrap;")
                     + text(march, c - 250, my + 40, 500, 30, 24, PARCH, "body", "center", "white-space:nowrap;"), gold=True)
    vy = ty + 252
    s += plate24(c - 150, vy, 300, 56, text(f"Loadouts open <b>{vows}</b>", c - 150, vy, 300, 56, 24, PARCH, "body", "center", "white-space:nowrap;"))
    return s
def v2_6():
    s = blurhall(.45, 8)
    s += topbar(1)
    s += hero_half(480, 640, "Knight-Marshal", "Fights in the thick of the crowd<br>with a two‑handed greatsword.", "4 of 7",
                   "Battle 5 of 14 · Level 12 · Rimebound", True)
    s += hero_half(1440, 1222, "Sorcerer", "Keeps his distance and kills<br>with bolts and spells.", "3 of 7", None, False)
    page("v2_6_step1_march_running.html", s, None, "Design 3 v2 - step 1 - Knight on the march")

# ---------------- Step 2: LOADOUT ----------------
CY, CH = 130, 640              # cards y 130-770 (spec section 4)
def cap2(label, x, y, w, color=BRONZE, size=24):
    """Caption: spaced bronze words, diamond, rule (width measured for LT Museum Bold caps)."""
    t = tw(label, size) + len(label) * 1 + 6
    return (text(label, x, y, t + 20, 30, size, color, "body", "left", "letter-spacing:1px;white-space:nowrap;")
            + img("Sigil_Diamond_Medium_01", x + t + 8, y + 10, 11, 11, color) + rule(x + t + 28, y + 9, max(20, w - t - 28), color, 12))
def knight_pic(cell, x, y, w, h, style=""):
    """One YOUR LOOK cell of the v1 picker captures (cloth + posed knight); crop keeps the cloth, not the text under it."""
    sh = 590; sw = sh * w / h
    return cap(LOOKS, 450 * cell + 225 - sw / 2, 6, sw, sh, x, y, w, h, style, base=(3150, 800))
def sorc_pic(vow):
    """The Sorcerer's posed YOUR LOOK render on that Loadout's cloth (v2_b_sorc.py, from the caps/setupaudit captures)."""
    def draw(x, y, w, h, style=""):
        sh = 590; sw = sh * w / h
        return cap(f"docs/briefs/charsel_redesign/_build/v2_b_sorc_{vow}.png", 200 - sw / 2, 0, sw, sh, x, y, w, h, style, base=(400, 590))
    return draw
def card(i, c, look=None):
    name, pic, ico, dword, dom, line, state = c["name"], c["pic"], c["ico"], c["foot"], c["dom"], c["line"], c["state"]
    x, y, w, h = 72 + i * 256, CY, 240, CH
    s = ""
    if state == "chosen": s += img("FX_Glow_01", x - 60, y - 40, w + 120, h + 80, "rgba(242,194,90,.45)", fit=False)
    s += panel(x, y, w, h, "#1a1f25" if state != "locked" else "#15181c", "Frame_Box_Medium_05_Variant_01", .14,
               GOLDF if state == "chosen" else "")
    px, py, pw, ph = x + 12, y + 12, 216, 318
    s += pic(px, py, pw, ph)
    s += box(px, py, pw, ph, "", "background:linear-gradient(180deg,rgba(0,0,0,0) 68%,rgba(0,0,0,.6));")
    if state == "locked": s += lockicon(x + w - 36, y + 42, 34)  # sits on the capture's own padlock (cell 1)
    d = 80
    s += icon("FX_Glow_01", x + w / 2, py + ph, d * 1.6, "rgba(0,0,0,.8)")
    seal = c.get("seal") or (SEAL["rule"] if dword == "Hard loadout" else SEAL[dom])
    tint = GOLD if ico in (POTION, HAND) else None
    s += badge(x + w / 2 - d / 2, py + ph - d / 2, d, ico, seal, state, tint)
    ty = py + ph + d / 2 + 4
    s += text(name, x + 6, ty, w - 12, 44, 34, GOLD if state == "chosen" else (MUTED if state == "locked" else PARCH), "disp", "center", "white-space:nowrap;")
    ty += 46
    s += rule(x + 40, ty, w - 80, "#6d6458", 10)
    ty += 16
    two = state == "locked" or dword == "Hard loadout"
    if two:
        s += text(line, x + 14, ty, w - 28, 90, 24, MUTED if state == "locked" else PARCH, "body", "center", "line-height:1.2;", valign="top")
        nl = 2 if tw(line) < 2 * (w - 36) else 3
        ty += nl * 29 + 10
    else:
        s += text(line, x + 10, ty, w - 20, 34, 26, GOLD if state == "chosen" else PARCH, "body", "center", "white-space:nowrap;")
        ty += 38
    if state == "chosen":
        s += text("LOOK", x, ty, w, 28, 24, BRONZE, "body", "center", "letter-spacing:2px;")
        ay = ty + 30
        s += img("Button_Arrow_05_Left", x + 4, ay + 7, 16, 26)
        s += img("Button_Arrow_05_Right", x + w - 20, ay + 7, 16, 26)
        s += text(look, x + 22, ay, w - 44, 42, 24, PARCH, "body", "center", "white-space:nowrap;")
    fy = y + h - 58
    s += rule(x + 22, fy, w - 44, "#4d4a46", 10)
    fy += 12
    ink = c.get("ink") or (INK[dom] if dom else BRONZE)
    col = MUTED if state == "locked" else ink
    if dom:
        ww = tw(dword) + 36
        s += icon(DICON[dom], x + w / 2 - ww / 2 + 14, fy + 16, 28, col)
        s += text(dword, x + w / 2 - ww / 2 + 34, fy, ww, 32, 24, col, "body", "left", "white-space:nowrap;")
    else:
        s += text(dword, x, fy, w, 32, 24, col, "body", "center", "letter-spacing:1px;")
    return s
def cards(cs, look):
    s = cap2("LOADOUTS", 72, 96, 1264) + cap2("HARD LOADOUTS", 1352, 96, 496)
    for i, c in enumerate(cs):
        if c["state"] != "chosen": s += card(i, c)
    for i, c in enumerate(cs):
        if c["state"] == "chosen": s += card(i, c, look)
    return s
def band_section(x, y, w, caption, ico, seal, title, sentence, glow, tint=None, extra=None):
    s = cap2(caption, x, y + 22, w)
    bx, by, d = x, y + 76, 84
    s += icon("FX_Glow_01", bx + d / 2, by + d / 2, d * 1.7, glow)
    s += badge(bx, by, d, ico, seal, "open", tint)
    tx = x + d + 14
    if title:
        s += text(title, tx, y + 64, w - (tx - x), 46, 36, PARCH, "disp", "left", "white-space:nowrap;")
        s += text(sentence, tx, y + 110, w - (tx - x), 100, 24, "#e6dcc2", "body", "left", "line-height:1.2;", valign="top")
    else:
        s += text(sentence, tx, by, w - (tx - x), d, 24, "#e6dcc2", "body", "left", "line-height:1.2;")
    return s
def band_rule(hero_weapon):
    X, Y, W, H = 72, 800, 700, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += band_section(X + 26, Y, 300, "THE RULE", POTION, SEAL["rule"], "The Penitent", "No flask. Each kill heals you a little.",
                      "rgba(242,194,90,.22)", GOLD)
    s += img("Line_Horizontal_02", X + 340 - 90, Y + H / 2 - 6, 180, 12, "#5a5d66", style="transform:rotate(90deg);")
    s += band_section(X + 358, Y, 318, "YOU BEGIN WITH", ICO["cleave"], SEAL[None], None, f"Your {hero_weapon}<br>and no skill in hand.",
                      "rgba(200,190,170,.18)")
    return s
def band_rune(name, lord, sentence, dom):
    X, Y, W, H = 72, 800, 700, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    bx, by, d = X + 30, Y + 30, 104
    s += icon("FX_Glow_01", bx + d / 2, by + d / 2, d * 1.9, "rgba(218,141,163,.28)")
    s += badge(bx, by, d, RUNE, SEAL[dom], "open", INK[dom])
    tx = bx + d + 26
    s += text(name, tx, Y + 22, X + W - 28 - tx, 46, 36, PARCH, "disp", "left", "white-space:nowrap;")
    s += text(lord, tx, Y + 66, X + W - 28 - tx, 30, 24, BRONZE, "body", "left", "white-space:nowrap;")
    s += rule(tx, Y + 102, X + W - 40 - tx, "#6d6458", 10)
    s += text(sentence, X + 30, Y + 146, W - 60, 90, 24, "#e6dcc2", "body", "left", "line-height:1.2;", valign="top")
    return s
def runes(rows, sorc=False):
    """Names only (spec section 6). rows: (socket caption, rune name or None, domain, focused)."""
    X, Y, W, H = 788, 800, 440, 240
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += cap2("RUNES", X + 26, Y + 22, W - 52)
    for i, (lab, nm, dom, foc) in enumerate(rows):
        ry = Y + 66 + i * 84
        s += socket(X + 58, ry + 32, 62, RUNE if nm else None, INK.get(dom, GOLD), "focus" if foc else "normal", fill="#10131a")
        if nm:
            s += text(lab, X + 104, ry, 300, 30, 24, GOLD if foc else BRONZE, "body", "left", "letter-spacing:1px;white-space:nowrap;")
            s += text(nm, X + 104, ry + 30, W - 124, 30, 24, PARCH, "body", "left", "white-space:nowrap;")
        else:
            s += text(f"{lab} <i>· Empty</i>", X + 104, ry, 300, 30, 24, BRONZE, "body", "left", "letter-spacing:1px;white-space:nowrap;")
            s += text("Socket a rune on the march.", X + 104, ry + 30, W - 124, 30, 24, MUTED, "body", "left", "white-space:nowrap;")
    return s
def difficulty(storm_open, pick, lines):
    X, Y, W, H = 1244, 800, 604, 162
    s = panel(X, Y, W, H, "#171c22", "Frame_Box_Medium_05_Variant_01", .14)
    s += cap2("DIFFICULTY", X + 24, Y + 26, 170)
    s += button(X + 222, Y + 14, 176, 52, "Night", state="focus" if pick == "Night" else "normal", size=26)
    if storm_open: s += button(X + 410, Y + 14, 176, 52, "Storm", state="focus" if pick == "Storm" else "normal", size=26)
    else: s += button(X + 410, Y + 14, 176, 52, "Storm", state="disabled", size=26, ico="Menu_Lock_Closed_01")
    s += text(lines, X + 26, Y + 72, W - 52, 80, 24, MUTED if not storm_open else "#e6dcc2", "body", "center", "line-height:1.08;")
    return s
def summary(row):
    X, Y, W = 1244, 966, 604
    s = text(row, X, Y, W, 30, 24, PARCH, "body", "center", "white-space:nowrap;")
    return s + button(X, Y + 32, W, 58, "MARCH", state="focus", size=34)

KNIGHT_CARDS = [  # state of v2_3 (4 of 7 open, Rimebound armour earned), The Penitent chosen
    dict(name="Oathsworn", pic=lambda *b: knight_pic(4, *b), ico=ICO["cleave"], foot="No Domain", dom=None, line="Greatsword only", state="open"),
    dict(name="Rimebound", pic=lambda *b: knight_pic(0, *b), ico=ICO["rimesweep"], foot="Frost", dom="Frost", line="Rime Sweep", state="open"),
    dict(name="Headsman", pic=lambda *b: knight_pic(5, *b), ico=ICO["markingthrust"], foot="Hex", dom="Hex", line="Marking Thrust", state="open"),
    dict(name="Red Marshal", pic=lambda *b: knight_pic(1, *b), ico=ICO["rendingflurry"], foot="Blood", dom="Blood",
         line="Finish any Blood Path with the Knight‑Marshal.", state="locked"),
    dict(name="Gravebreaker", pic=lambda *b: knight_pic(6, *b, "filter:brightness(.36) saturate(.25) sepia(.35);"), ico=ICO["bonebreaker"],
         foot="Bone", dom="Bone", line="Finish any Bone Path with the Knight‑Marshal.", state="locked"),
    dict(name="The Penitent", pic=lambda *b: knight_pic(3, *b), ico=POTION, foot="Hard loadout", dom=None,
         line="No flask. Each kill heals you a little.", state="chosen"),
    dict(name="The Lone Hand", pic=lambda *b: knight_pic(3, *b, "filter:brightness(.42) saturate(.55);"), ico=HAND, foot="Hard loadout", dom=None,
         line="Finish both Paths of your main attack.", state="locked"),
]
def v2_4():
    s = blurhall(.4, 9) + topbar(2, "Knight-Marshal")
    s += cards(KNIGHT_CARDS, "Knight")
    s += band_rule("Greatsword")
    s += runes([("HILT", "Rune of the First Blow", "Hex", False), ("TIP", None, None, False)])
    s += difficulty(False, "Night", "Defeat the Pale Regent to open the Storm.")
    s += summary("Knight-Marshal · The Penitent · Night")
    page("v2_4_step2_strict_vow.html", s, None, "Design 3 v2 - step 2 - Hard loadout chosen")

SORC_CARDS = [  # all seven open; Winter-Sworn and Tide-Caller robes earned (worn), the rest show his own look
    dict(name="Unbound", pic=sorc_pic("unbound"), ico=ICO["bolt"], foot="No Domain", dom=None, line="Staff Bolt only", state="open"),
    dict(name="Winter-Sworn", pic=sorc_pic("wintersworn"), ico=ICO["hoarfrost"], foot="Frost", dom="Frost", line="Hoarfrost Field", state="open"),
    dict(name="Witch-Marked", pic=sorc_pic("witchmarked"), ico=ICO["witchmark"], foot="Hex", dom="Hex", line="Witchmark", state="open", ink=ASH, seal="#24282a"),
    dict(name="Tide-Caller", pic=sorc_pic("tidecaller"), ico=ICO["redtide"], foot="Blood", dom="Blood", line="Red Tide", state="chosen"),
    dict(name="Bone-Reader", pic=sorc_pic("bonereader"), ico=ICO["charnelskull"], foot="Bone", dom="Bone", line="Charnel Skull", state="open"),
    dict(name="The Penitent", pic=sorc_pic("penitent"), ico=POTION, foot="Hard loadout", dom=None, line="No flask. Each kill heals you a little.", state="open"),
    dict(name="The Lone Hand", pic=sorc_pic("lonehand"), ico=HAND, foot="Hard loadout", dom=None,
         line="Three skill slots, not six. Your main attack deals 50% more damage.", state="open"),
]
def v2_5():
    s = blurhall(.4, 9) + topbar(2, "Sorcerer")
    s += cards(SORC_CARDS, "Tide-Caller robes")
    s += band_rune("Rune of the Red Pact", "Sanguis the Tithe-Taker",
                   "Your Sigil has no cooldown. Each use costs 25% of your full life. Blood flame trails your Staff Bolts.", "Blood")
    s += runes([("HEAD", "Rune of the Red Pact", "Blood", True), ("SHAFT", "Rune of the Open Wound", "Blood", False)])
    s += difficulty(True, "Storm", "Tougher foes. More elite battles. A captain in every last wave. "
                                   "Elite battles give Domain points. Lord wins are marked on the DOMAINS tab.")
    s += summary("Sorcerer · Tide-Caller · Storm")
    page("v2_5_step2_sorcerer.html", s, None, "Design 3 v2 - step 2 - Sorcerer")

if __name__ == "__main__":
    v2_4(); v2_5(); v2_6()
    open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "v2_b_used.txt"), "w").write("\n".join(sorted(USED)) + "\n")
