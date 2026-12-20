# usage: crop.py file.png out.png x,y,w,h [scale] [x,y,w,h scale ...]  -> stacks crops vertically
import sys
from PIL import Image
im = Image.open(sys.argv[1]); out = sys.argv[2]; parts = []
args = sys.argv[3:]; i = 0
while i < len(args):
    x, y, w, h = map(int, args[i].split(",")); sc = float(args[i + 1]) if i + 1 < len(args) and "," not in args[i + 1] else 2.0
    i += 2 if i + 1 < len(args) and "," not in args[i + 1] else 1
    parts.append(im.crop((x, y, x + w, y + h)).resize((int(w * sc), int(h * sc)), Image.LANCZOS))
W = max(p.width for p in parts); H = sum(p.height for p in parts) + 6 * len(parts)
S = Image.new("RGB", (W, H), (255, 0, 255)); y = 0
for p in parts: S.paste(p, (0, y)); y += p.height + 6
S.save(out)
