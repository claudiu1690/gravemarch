# Crop the look renders to the figure (alpha > 60) with a 20 px margin: python cut.py
from PIL import Image
for l in ("frost", "bone"):
    im = Image.open(f"look_{l}.png"); x0, y0, x1, y1 = im.getchannel("A").point(lambda v: 255 if v > 60 else 0).getbbox()
    im.crop((x0 - 20, y0 - 20, x1 + 20, min(im.height, y1 + 20))).save(f"look_{l}_cut.png")
