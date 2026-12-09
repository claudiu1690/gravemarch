from lib import *
CAP = "Logs/review_fixes/ui_final/levelup_card_03.png"
def passive_card(x, y, w, h, name, value, label, state="normal"):
    f = state == "focus"; s = ""
    if f: s += img("FX_Glow_01", x - 70, y - 70, w + 140, h + 140, "rgba(242,194,90,.4)", fit=False)
    # leather body: same Box_01 + GM_CardLeather as the other cards
    body = (f"background:url('{url(LEATHER)}') 0 0/512px 512px,linear-gradient(#5d3f20,#3b2b1b 42%,#2a2018);background-blend-mode:multiply;")
    s += nine("SPR_DarkFantasyMenus_Box_01", x + 8, y + 8, w - 16, h - 16, .05, body, slices=(400, 400, 400, 400))
    s += img("SPR_HUD_DarkFantasy_Vignette_Box_Large_01", x + 8, y + 8, w - 16, h - 16, "rgba(0,0,0,.55)", fit=False)
    s += nine("Frame_Box_Large_04", x - 12, y - 12, w + 24, h + 24, .1, style=GOLDF if f else "")
    # kind plate: plated like UPGRADE and NEW SKILL
    pw = 216
    s += panel(x + (w - pw) / 2, y - 10, pw, 42, "#0d1513", "Frame_Box_Medium_23_Variant_01", .07, "filter:brightness(.72);", inset=3)
    s += text("PASSIVE", x + (w - pw) / 2, y - 10, pw, 42, 21, PARCH, "body", "center", "letter-spacing:1px;")
    # icon socket, same 112 size as an upgrade
    cx = x + w / 2
    s += icon("SPR_FX_DarkFantasy_Sigil_Ring_Large_01", cx, y + 128, 210, "rgba(241,227,194,.14)")
    s += img("SPR_DarkFantasy_Frame_Diamond_01_Background", cx - 50, y + 78, 100, 100, "#161a22")
    s += img("SPR_DarkFantasy_Frame_Diamond_04", cx - 56, y + 72, 112, 112)
    s += icon("Status_Attack_02", cx, y + 128, 50, PARCH)
    s += text(name, x + 16, y + 206, w - 32, 44, 31, PARCH, "body", "center")
    s += rule(x + 34, y + 258, w - 68, BRONZE, 14)
    # the stat plate: a bordered recess, so the text never sits on bare leather
    px, py, ppw, ph = x + 34, y + 290, w - 68, 150
    s += panel(px, py, ppw, ph, "#12151a", "Frame_Box_Medium_05_Variant_01", .12, inset=5)
    s += text(value, px, py + 16, ppw, 66, 56, POS, "body", "center")
    s += text(label, px + 10, py + 86, ppw - 20, 44, 23, PARCH, "body", "center")
    s += text("Always on", x + 16, y + h - 56, w - 32, 30, 18, MUTED, "body", "center", "letter-spacing:1px;")
    return s
def card():
    s = ""
    # hide today's passive card (middle) behind a patch of the window texture, then draw the new one in its place
    s += box(752, 232, 418, 556, "", fillcss("#23282b"))
    s += passive_card(778, 252, 364, 506, "Quick Hands", "+5%", "Cooldown Reduction")
    # small 'today' reference, outside the window
    s += panel(1676, 372, 232, 330, "#10151b", fscale=.1, inset=4)
    s += text("TODAY", 1676, 378, 232, 28, 17, BRONZE, "body", "center", "letter-spacing:2px;")
    s += crop(CAP, 764, 238, 392, 536, 1690, 410, .52)
    page("card_passive.html", s, CAP, "Passive card - new, between two active cards")
    # states sheet: normal, focus, and a passive with a sentence body
    t = dim(.72)
    t += window(300, 150, 1320, 780)
    t += titleplate(340, 180, 420, 62, "Passive card states", 34, "Status_Up_01", GOLD)
    t += passive_card(380, 300, 364, 506, "Quick Hands", "+5%", "Cooldown Reduction")
    t += passive_card(778, 300, 364, 506, "Quick Hands", "+5%", "Cooldown Reduction", "focus")
    t += passive_card(1176, 300, 364, 506, "Second Wind", "+1", "Flask Charge")
    for i, lab in enumerate(["Normal", "Hover / focus", "Another passive"]):
        t += text(lab, 380 + i * 398, 826, 364, 30, 19, MUTED, "body", "center")
    page("card_passive_states.html", t, CAP, "Passive card - states")
if __name__ == "__main__": card()
