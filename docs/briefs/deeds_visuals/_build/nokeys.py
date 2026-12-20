# Copies of the battle captures with the X / SPACE / F key caps painted out from the capture's own pixels.
import sys
from PIL import Image, ImageOps, ImageDraw, ImageFilter
def soft(im, patch, x, y, f=6):
    """Paste with feathered edges so the cloned ground has no hard seam."""
    m = Image.new("L", patch.size, 0); ImageDraw.Draw(m).rectangle((f, f, patch.width - f - 1, patch.height - f - 1), 255)
    im.paste(patch, (x, y), m.filter(ImageFilter.GaussianBlur(f / 2)))
def clean(src, dst):
    im = Image.open(src).convert("RGB")
    im.paste(im.crop((775, 955, 797, 980)), (800, 955))        # X under the flask: same rows, 25 px left
    im.paste(im.crop((1018, 955, 1080, 980)), (1078, 955))     # SPACE under the dash: same rows, 60 px left
    # F box: the auto-aim plate now ends where the box began (its own left end mirrored), ground cloned in after it
    y0, y1 = 1004, 1080
    soft(im, im.crop((1510, 2 * y0 - y1 - 12, 1594, y0 - 12)), 1566, y0, 10)
    im.paste(ImageOps.mirror(im.crop((1399, 1011, 1407, 1070))), (1572, 1011))
    im.save(dst)
for n in sys.argv[1:]:
    clean(f"backdrops/{n}.png", f"backdrops/{n}_nokeys.png")
