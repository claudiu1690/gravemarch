from lib import *
BG = "Logs/fields_map/demon_fields_full.png"
CAP2 = "Logs/knightmarch/20261208_191841/40_reward_p2_line3.png"
def tile(x, y, w, h, name, state, rune=None, ink=PARCH, rico=None, line=None):
    f = state == "focus"
    s = ""
    if f: s += img("FX_Glow_01", x - 60, y - 50, w + 120, h + 100, "rgba(242,194,90,.38)", fit=False)
    s += panel(x, y, w, h, "#3a2a12" if f else "#1a1f26", "Frame_Box_Medium_05_Variant_02", .16, GOLDF if f else "", inset=7)
    s += socket(x + 74, y + h / 2 - 6, 96, rico, ink, "focus" if f else "normal")
    s += text(name, x + 140, y + 20, w - 160, 26, 18, GOLD if f else BRONZE, "body", "left", "letter-spacing:2px;")
    if rune:
        s += text(rune, x + 140, y + 46, w - 156, 32, 23, PARCH)
        s += icon("Menu_Refresh_01", x + 152, y + 96, 22, MUTED) + text(line, x + 170, y + 80, w - 186, 32, 18, MUTED)
    else:
        s += text("Empty", x + 140, y + 46, w - 156, 32, 23, PARCH)
        s += text(line, x + 140, y + 80, w - 156, 32, 18, MUTED)
    s += button(x + w - 206, y + h - 58, 186, 44, "Set here" if not rune else "Swap", key="Enter" if f else None, state="focus" if f else "normal", size=19)
    return s
def rune():
    s = dim(.42)
    X, Y, W, H = 400, 176, 1120, 718
    s += window(X, Y, W, H)
    s += titleplate(X + 40, Y + 30, 360, 62, "Rune taken", 38, "Sigil_02", GOLD)
    s += text("<i>from</i> Vael Marrowcrown", X + 420, Y + 30, 420, 62, 21, PARCH)
    s += rule(X + 40, Y + 102, W - 80, BRONZE, 14)
    # the new rune
    s += socket(X + 104, Y + 176, 112, "Skull_03", INK["Bone"], fill="#15120f")
    s += text("Rune of the Marrow Crown", X + 180, Y + 124, W - 240, 40, 30, GOLD)
    s += text("When a foe hits you, bone spikes burst around you and turn foes Brittle.", X + 180, Y + 166, W - 230, 60, 22, PARCH, valign="top")
    # the choice
    s += caption("CHOOSE A SOCKET ON YOUR GREATSWORD", X + 44, Y + 250, W - 88, BRONZE, 19)
    sw = 1490 * .40
    s += crop(CAP2, 215, 378, 1490, 240, X + (W - sw) / 2, Y + 284, .40, feather=24)
    tw, th, ty = 500, 180, Y + 392
    s += img("Indicator_Line_Vertical_01", X + 300, Y + 352, 6, 40, GOLD) + img("Indicator_Line_Vertical_01", X + W - 306, Y + 352, 6, 40, "#7b7f88")
    s += tile(X + 48, ty, tw, th, "HILT SOCKET", "focus", line="Free socket.")
    s += tile(X + W - 48 - tw, ty, tw, th, "TIP SOCKET", "normal", "Rune of the First Blow", INK["Hex"], "Status_Targeted_01", "It goes back to the pouch.")
    # secondary
    s += rule(X + 40, Y + H - 118, W - 80, "#5a5d66", 12)
    s += button(X + 48, Y + H - 92, 330, 52, "Keep it in the pouch", key="Esc", size=20)
    s += text("<i>You can socket it later on the map, under Runes.</i>", X + 400, Y + H - 92, 480, 52, 18, MUTED)
    s += icon("Arrow_Left", X + W - 232, Y + H - 66, 26, "#e9dcbd") + icon("Arrow_Right", X + W - 204, Y + H - 66, 26, "#e9dcbd") + text("Move", X + W - 184, Y + H - 84, 60, 36, 18, MUTED)
    s += icon("Enter", X + W - 110, Y + H - 66, 28, "#e9dcbd") + text("Set", X + W - 90, Y + H - 84, 50, 36, 18, MUTED)
    page("rune.html", s, BG, "Rune taken - socket choice")
if __name__ == "__main__": rune()
