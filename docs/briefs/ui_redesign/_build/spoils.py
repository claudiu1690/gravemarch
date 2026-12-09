from lib import *
BG = "Logs/fields_map/demon_fields_full.png"
CAP1 = "Logs/knightmarch/20261208_191841/40_reward_p1_line3.png"
def stat(x, y, w, ico, value, label, tint=PARCH, vcol=PARCH):
    s = panel(x, y, w, 96, "#181d24", "Frame_Box_Medium_23_Variant_01", .08, inset=3)
    s += socket(x + 48, y + 48, 60, ico, tint, fill="#10131a")
    s += text(value, x + 90, y + 10, w - 100, 48, 38, vcol, "body", "left")
    s += text(label, x + 90, y + 56, w - 100, 28, 19, MUTED)
    return s
def bar(x, y, w, name, pct, top=False):
    s = text(name, x, y, 230, 30, 21, GOLD if top else PARCH)
    bx, bw = x + 236, w - 236 - 76
    s += nine("Frame_Bar_Small_01_Background", bx, y + 7, bw, 16, .12, "#0e1116", slices=(40, 40, 40, 40))
    s += nine("Frame_Bar_Small_01_Background", bx + 2, y + 9, max(14, (bw - 4) * pct / 41.0), 12, .1, GOLD if top else "#9b8f78", slices=(40, 40, 40, 40))
    s += text(f"{pct}%", x + w - 70, y, 70, 30, 21, GOLD if top else PARCH, "body", "right")
    return s
def reward(x, y, w, h, ico, tint, head, lines, headcol=GOLD, sock=True, right=""):
    s = panel(x, y, w, h, "#2b2118", "Frame_Box_Medium_23_Variant_01", .08, inset=3)
    s += (socket(x + 46, y + 44, 60, ico, tint, fill="#15120f") if sock else icon(ico, x + 46, y + 44, 44, tint))
    s += text(head, x + 88, y + 10, w - 100, 34, 24, headcol)
    cy = y + 44
    for ln in lines:
        s += text(ln, x + 88, cy, w - 104, 26, 19, "#e6dcc2"); cy += 27
    return s + right
def spoils():
    s = dim(.3)
    X, Y, W, H = 150, 130, 1620, 808
    s += window(X, Y, W, H)
    # title
    s += titleplate(X + 44, Y + 34, 700, 68, "Vael Marrowcrown is fallen", 42, "Map_Monster_01", RED)
    s += text("Marrowgate  ·  Line 3 of 9", X + 770, Y + 34, 420, 68, 22, MUTED)
    s += text("BATTLE SPOILS", X + W - 360, Y + 34, 316, 68, 20, BRONZE, "body", "right", "letter-spacing:3px;")
    s += rule(X + 44, Y + 112, W - 88, BRONZE, 16)
    # 1) domain flag: kept as it is (shown from the current build)
    s += crop(CAP1, 150, 192, 232, 556, X + 56, Y + 140, feather=10)
    # 2) the battle
    cx = X + 330; cw = 560
    s += caption("THE BATTLE", cx, Y + 146, cw, BRONZE, 20)
    tw = (cw - 12) / 2
    tiles = [("Map_Skull_01", "412", "Kills"), ("Status_Time_01", "5:42", "Battle time"),
             ("Status_Attack_02", "186k", "Damage dealt"), ("Status_Defense_01", "1,240", "Damage taken"),
             ("Map_Monster_01", "3", "Elites slain"), ("Map_Potions_01", "2", "Flasks used")]
    for i, (ic, v, l) in enumerate(tiles):
        s += stat(cx + (i % 2) * (tw + 12), Y + 184 + (i // 2) * 106, tw, ic, v, l, RED if ic == "Map_Monster_01" else PARCH)
    s += caption("TOP DAMAGE", cx, Y + 514, cw, BRONZE, 20)
    s += panel(cx, Y + 548, cw, 150, "#181d24", "Frame_Box_Medium_23_Variant_01", .08, inset=3)
    for i, (n, p) in enumerate([("Bonebreaker", 41), ("Grave Quake", 27), ("Marking Thrust", 14)]):
        s += bar(cx + 24, Y + 566 + i * 40, cw - 48, n, p, i == 0)
    # 3) spoils
    rx = X + 930; rw = W - 930 - 50
    s += caption("SPOILS", rx, Y + 146, rw, GOLD, 20)
    y = Y + 184
    r = text("12% → <b>24%</b>", rx + rw - 200, y + 44, 180, 26, 19, MUTED, "body", "right") + text("1 → <b>2</b>", rx + rw - 200, y + 71, 180, 26, 19, MUTED, "body", "right")
    s += reward(rx, y, rw, 112, DICON["Bone"], INK["Bone"], "+3 Bone", ["Projectile damage", "Extra projectiles"], right=r); y += 120
    s += reward(rx, y, rw, 112, "Menu_Lock_Open_01", GOLD, "Unlocked  ·  Ossuary", ["A Brittle foe that dies throws a bone shard at the nearest foe.", "<i>It lasts for the rest of this march.</i>"]); y += 120
    s += reward(rx, y, rw, 88, "Sigil_04", GOLD, "Sigil taken  ·  Bone Storm", ["A 9 m storm of bone round you, four waves as it spreads."]); y += 96
    b = button(rx + rw - 232, y + 38, 212, 44, "Choose a socket", size=18)
    s += reward(rx, y, rw, 118, "Skull_03", INK["Bone"], "Rune taken  ·  Rune of the Marrow Crown", ["When a foe hits you, bone spikes burst", "around you and turn foes Brittle."], right=b); y += 126
    s += text("<i>Next Bone bonus:</i> Charnel Crown <i>· 3 more Bone points</i>", rx + 8, y, rw - 16, 30, 19, PARCH)
    # footer
    s += rule(X + 44, Y + H - 110, W - 88, "#5a5d66", 12)
    s += icon("Menu_Notification_01", X + 66, Y + H - 62, 26, GOLD) + text("Cards waiting: 1", X + 88, Y + H - 82, 300, 40, 22, PARCH)
    s += button(X + W - 380, Y + H - 92, 330, 62, "Continue", key="Enter", state="focus", size=26)
    page("spoils.html", s, BG, "Battle spoils - on the march map")
if __name__ == "__main__": spoils()
