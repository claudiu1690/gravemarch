# v2_5 card pictures: the Sorcerer's posed YOUR LOOK renders from the setup-picker captures in caps/setupaudit.
# The picker draws YOUR LOOK as the pack flag (Flag_01) tinted with the setup's colour, the posed hero on top, and the
# hero multiplied by DimLook (.5, .5, .53) while a Domain look is not yet earned (GMSetupPicker.cs:497-505).
# - own-look cards: the mustard cloth pixels are re-tinted to the Vow's banner cloth colour (shading and grain kept,
#   the hero's pixels untouched);
# - earned robes (Winter-Sworn, Tide-Caller): the hero's pixels are divided by DimLook to undo the "not earned" dimming,
#   and the capture's own padlock is painted over with the cloth just below it.
import os
import numpy as np
from PIL import Image, ImageFilter
B = os.path.dirname(os.path.abspath(__file__)).replace("\\", "/")
CAPS = B + "/caps/setupaudit/setup_sorcerer_%s_1920x1080.png"
BOX = (1425, 190, 1825, 780)            # the YOUR LOOK cloth + hero, in 1920x1080 capture pixels
MUSTARD, TEAL, WINE = (58, 44, 18), (29, 51, 64), (61, 26, 36)   # Palette seal colours (GMDeedsScreen.Pages.cs:27-31)
DIM = np.array([.5, .5, .53])

def load(name):
    a = np.asarray(Image.open(CAPS % name).convert("RGB")).astype(float)
    # the render's black box behind the staff flame (a leftover of the preview camera): fill its black pixels with the
    # cloth 100 px to the right and 20 px up, so only the flame and its glow stay
    x0, y0, x1, y1 = 1476, 258, 1558, 346
    reg, src = a[y0:y1, x0:x1], a[y0 - 20:y1 - 20, x0 + 100:x1 + 100]
    k = (np.clip((26 - reg.max(-1)) / 8, 0, 1) * np.clip((src.max(-1) - reg.max(-1) + 4) / 6, 0, 1))[..., None]
    a[y0:y1, x0:x1] = reg * (1 - k) + src * k
    return a
def cloth_weight(p, seal):
    """1 where a pixel is the tinted cloth (the seal colour's hue, darker than the hero's lit pixels), 0 on the hero."""
    hsv = np.asarray(Image.fromarray(np.clip(p, 0, 255).astype("uint8")).convert("HSV")).astype(float)
    sh = np.asarray(Image.new("RGB", (1, 1), tuple(int(c) for c in seal)).convert("HSV")).astype(float)[0, 0, 0]
    dh = np.abs(((hsv[..., 0] - sh) + 128) % 256 - 128)          # hue distance, 0..128
    w = np.clip(1 - (dh - 10) / 12, 0, 1) * np.clip((hsv[..., 1] - 90) / 50, 0, 1) * np.clip((120 - hsv[..., 2]) / 40, 0, 1)
    return np.where(hsv[..., 2] < 10, 1.0, w)                   # near-black folds: cloth
def soft(w, r=1.0):
    im = Image.fromarray((w * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(r))
    return np.asarray(im).astype(float) / 255
def crop(a):
    x0, y0, x1, y1 = BOX
    return a[y0:y1, x0:x1]
def save(a, name):
    Image.fromarray(np.clip(a, 0, 255).astype("uint8")).save(B + f"/v2_b_sorc_{name}.png")

def own_look(target, name, src="plain_unbound"):
    a = crop(load(src))
    w = soft(cloth_weight(a, MUSTARD), .8)[..., None]
    ratio = np.array(target, float) / np.array(MUSTARD, float)
    save(a * (1 - w) + a * ratio * w, name)
def earned(src, seal, name, lock=(1764, 222, 1802, 264)):
    full = load(src)
    x0, y0, x1, y1 = lock                                # the picker's own padlock: cover with the cloth 48 px below
    full[y0:y1, x0:x1] = full[y0 + 48:y1 + 48, x0:x1]
    base = load("plain_unbound")
    a, b = crop(full), crop(base)
    differs = (np.abs(a - b).max(-1) > 10).astype(float)  # the panel behind the flag is the same in every capture
    fig = soft(np.clip(differs * (1 - cloth_weight(a, seal)), 0, 1), .7)[..., None]
    save(a * (1 - fig) + np.minimum(a / DIM, 255) * fig, name)

if __name__ == "__main__":
    own_look((50, 54, 60), "unbound")                    # Unbound: the banner's grey (Palette None cloth #50545a)
    earned("locked_wintersworn", TEAL, "wintersworn")
    own_look((34, 58, 40), "witchmarked")                # Hex banner is violet: ash-green instead ("nothing purple")
    earned("unlocked_tidecaller", WINE, "tidecaller")
    own_look((96, 90, 70), "bonereader")                 # Bone banner #5e563f
    own_look(MUSTARD, "penitent", "rule_open_penitent")  # Strict Vows keep the picker's own (mustard) cloth
    own_look(MUSTARD, "lonehand", "rule_locked_lonehand")
