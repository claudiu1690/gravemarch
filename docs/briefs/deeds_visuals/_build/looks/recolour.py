# Recolour the shipped Sidekick colour maps per Domain (port of GearLooks.Classify), for the look preview renders.
import colorsys, sys
from PIL import Image
R = "E:/Projects/Gravemarch/Assets/Synty/SidekickCharacters/Characters/"
SRC = {"kmap": R + "FantasyKnights/FantasyKnights_01/Textures/T_FantasyKnights_01ColorMap.png",
       "smap": R + "FantasySkeletons/FantasySkeletons_01/Textures/T_FantasySkeletons_01ColorMap.png"}
PAL = {
  "frost": dict(metal=(0.60, 0.68, 0.78), leather=(0.20, 0.27, 0.36), gilt=(0.84, 0.90, 0.96), cloth=(0.40, 0.62, 0.80)),
  "bone":  dict(metal=(0.80, 0.73, 0.57), leather=(0.17, 0.11, 0.07), gilt=(0.30, 0.22, 0.15), cloth=(0.30, 0.20, 0.13)),
}
def classify(r, g, b):
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    k = min(max(v / 0.55, 0.45), 1.45)
    if s < 0.22 or (0.5 < h < 0.72 and s < 0.35): return "metal", k
    if 0.10 <= h <= 0.17 and s > 0.45 and v > 0.6: return "gilt", k
    if h <= 0.12 and s > 0.2 and v <= 0.55: return "leather", k
    if h >= 0.92 and s > 0.2 and v <= 0.35: return "leather", k
    return "cloth", k
for look, pal in PAL.items():
    for key, src in SRC.items():
        im = Image.open(src).convert("RGB"); px = im.load()
        for y in range(im.height):
            for x in range(im.width):
                r, g, b = (c / 255 for c in px[x, y]); kind, k = classify(r, g, b)
                c3 = (0.50, 0.43, 0.31) if (look == "bone" and key == "smap" and kind == "cloth") else pal[kind]
                px[x, y] = tuple(int(min(1, c * k) * 255) for c in c3)
        im.save(f"{key}_{look}.png")
