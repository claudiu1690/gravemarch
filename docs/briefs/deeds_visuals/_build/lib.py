# Mockup helpers: compose 1920x1080 HTML pages from the game's real sprite PNGs (referenced by file:/// path).
import os, re, functools
from PIL import Image
ROOT = "E:/Projects/Gravemarch"
OUT = ROOT + "/docs/briefs/deeds_visuals"
DIRS = ["Assets/Synty/InterfaceDarkFantasyMenus/Sprites", "Assets/Synty/InterfaceDarkFantasyHUD/Sprites",
        "Assets/Synty/InterfaceCore/Sprites", "Assets/Gravemarch/UI/Art"]
IDX = {}
for d in DIRS:
    for dp, _, fs in os.walk(os.path.join(ROOT, d)):
        for f in fs:
            if f.lower().endswith(".png"): IDX.setdefault(f[:-4], os.path.join(dp, f).replace("\\", "/"))
USED = set()
def path(name):
    if "/" in name: return name if ":" in name else ROOT + "/" + name
    for pre in ("", "SPR_DarkFantasyMenus_", "SPR_DarkFantasy_", "SPR_HUD_DarkFantasy_", "SPR_FX_DarkFantasy_",
                "ICON_DarkFantasy_", "ICON_DarkFantasyMenus_", "ICON_Input_PC_"):
        for suf in ("", "_Clean"):
            if pre + name + suf in IDX: return IDX[pre + name + suf]
    raise KeyError(name)
def url(name):
    p = path(name); USED.add(p.replace(ROOT + "/", "")); return "file:///" + p.replace(" ", "%20")
@functools.lru_cache(None)
def info(name):
    im = Image.open(path(name)).convert("RGBA"); W, H = im.size
    bb = im.getchannel("A").point(lambda a: 255 if a > 24 else 0).getbbox() or (0, 0, W, H)
    return W, H, bb
@functools.lru_cache(None)
def border(name):
    try:
        m = re.search(r"spriteBorder: \{x: ([\d.]+), y: ([\d.]+), z: ([\d.]+), w: ([\d.]+)\}", open(path(name) + ".meta").read())
        l, b, r, t = (float(v) for v in m.groups()); return l, t, r, b
    except Exception: return 0, 0, 0, 0
LEATHER = "Assets/Gravemarch/UI/Art/Cards/GM_CardLeather.png"
def fillcss(tint, tex=True):
    if tint.startswith("background"): return tint
    return (f"background:url('{url(LEATHER)}') 0 0/512px 512px,{tint};background-blend-mode:multiply;" if tex else f"background:{tint};")
def img(name, x, y, w, h, tint=None, style="", fit=True, tex=False):
    """Draw sprite so that its opaque bbox fills the rect (x,y,w,h). tint = CSS colour (sprite used as mask)."""
    W, H, (l, t, r, b) = info(name)
    if not fit: l, t, r, b = 0, 0, W, H
    sx, sy = w / (r - l), h / (b - t)
    ex, ey, ew, eh = x - l * sx, y - t * sy, W * sx, H * sy
    if tint:
        return (f"<div style=\"position:absolute;left:{ex:.1f}px;top:{ey:.1f}px;width:{ew:.1f}px;height:{eh:.1f}px;"
                f"-webkit-mask:url('{url(name)}') 0 0/100% 100% no-repeat;{fillcss(tint, tex)}{style}\"></div>")
    return f"<img src=\"{url(name)}\" style=\"position:absolute;left:{ex:.1f}px;top:{ey:.1f}px;width:{ew:.1f}px;height:{eh:.1f}px;{style}\">"
def icon(name, cx, cy, size, tint="#f1e3c2", style=""):
    return img(name, cx - size / 2, cy - size / 2, size, size, tint, style, fit=False)
def nine(name, x, y, w, h, scale, tint=None, slices=None, style="", tex=True):
    """9-slice the sprite so its opaque bbox fills (x,y,w,h). scale = screen px per sprite px for the corners."""
    W, H, (l, t, r, b) = info(name)
    sl, st, sr, sb = slices or border(name)
    if sl == 0 and sr == 0: sl = sr = W / 2 - 8
    if st == 0 and sb == 0: st = sb = H / 2 - 2
    if sl + sr > W - 16: sl = sr = W / 2 - 8
    if st + sb > H - 16: st = sb = H / 2 - 8
    pl, pt, pr, pb = l * scale, t * scale, (W - r) * scale, (H - b) * scale
    base = (f"position:absolute;box-sizing:border-box;left:{x - pl:.1f}px;top:{y - pt:.1f}px;width:{w + pl + pr:.1f}px;height:{h + pt + pb:.1f}px;")
    sl_ = f"{st:.0f} {sr:.0f} {sb:.0f} {sl:.0f}"; wd = f"{st*scale:.1f}px {sr*scale:.1f}px {sb*scale:.1f}px {sl*scale:.1f}px"
    if tint:
        return (f"<div style=\"{base}-webkit-mask-box-image:url('{url(name)}') {sl_} fill / {wd} stretch;{fillcss(tint, tex)}{style}\"></div>")
    return (f"<div style=\"{base}border-style:solid;border-width:{wd};border-image:url('{url(name)}') {sl_} fill / {wd} stretch;{style}\"></div>")
PARCH, MUTED, GOLD, BRONZE, POS, RED = "#f1e3c2", "#bdb7aa", "#f2c25a", "#b98c58", "#8fd6a6", "#d8463c"
INK = {"Frost": "#8fd7ff", "Hex": "#b18df7", "Blood": "#da8da3", "Bone": "#f2e6c4"}
DICON = {"Frost": "Status_Cold_01", "Hex": "Status_Cursed_01", "Blood": "Status_Bleeding_01", "Bone": "Status_BrokenBones_01"}
def text(s, x, y, w, h, size, color=PARCH, font="body", align="left", style="", valign="center"):
    ai = {"center": "center", "top": "flex-start", "bottom": "flex-end"}[valign]
    jc = {"left": "flex-start", "center": "center", "right": "flex-end"}[align]
    return (f"<div class=\"t {font}\" style=\"left:{x}px;top:{y}px;width:{w}px;height:{h}px;font-size:{size}px;color:{color};"
            f"align-items:{ai};justify-content:{jc};text-align:{align};{style}\"><span>{s}</span></div>")
def box(x, y, w, h, inner, style=""):
    return f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;{style}\">{inner}</div>"
GOLDF = "filter:sepia(1) saturate(2.4) hue-rotate(-14deg) brightness(1.25);"
REDF = "filter:sepia(1) saturate(6) hue-rotate(-48deg) brightness(.82);"
DIMF = "filter:brightness(.55) saturate(.6);"
# ---- shared components ----
def panel(x, y, w, h, fill="#141a20", frame="Frame_Box_Medium_05_Variant_01", fscale=0.14, fstyle="", inset=6):
    """Textured plate: tinted pack background + a pack frame. Default = the HUD iron box the map plates use."""
    return (nine("SPR_DarkFantasy_Frame_Box_Medium_23_Background", x + inset, y + inset, w - 2 * inset, h - 2 * inset, fscale, fill, slices=(120, 120, 120, 120))
            + nine(frame, x, y, w, h, fscale, style=fstyle))
def window(x, y, w, h, fill="#262b2e"):
    s = 0.2
    return (nine("Frame_Box_Large_04_Background", x + 14, y + 14, w - 28, h - 28, s, fill, slices=(200, 200, 200, 200))
            + box(x + 16, y + 16, w - 32, h - 32, "", "background:radial-gradient(ellipse at center,rgba(0,0,0,0) 55%,rgba(0,0,0,.38) 100%);")
            + nine("Frame_Box_Large_04", x - 22, y - 22, w + 44, h + 44, s))
def plate(x, y, w, h, fill="#2f241a", scale=0.16, fstyle=""):
    """The game's standard plate: Frame_Box_Medium_02 + tinted background (brown leather inner panels)."""
    return (nine("Frame_Box_Medium_02_Background", x + 8, y + 8, w - 16, h - 16, scale, fill, slices=(130, 100, 130, 100))
            + nine("Frame_Box_Medium_02", x, y, w, h, scale, style=fstyle))
def titleplate(x, y, w, h, label, size=40, ico=None, icotint=GOLD):
    s = panel(x, y, w, h, "#0d1513", "Frame_Box_Medium_23_Variant_01", 0.1, inset=3)
    tx = x + 24
    if ico: s += icon(ico, x + 44, y + h / 2, 38, icotint); tx = x + 78
    return s + text(label, tx, y, w - (tx - x) - 20, h, size, PARCH, "disp", "left", "letter-spacing:1px;")
def button(x, y, w, h, label, key=None, state="normal", size=24, ico=None):
    """Button plate: Frame_Bar_Large_17 (iron hex bar). States: normal, focus (gold tint + glow + brighter fill), disabled."""
    sc = h / 377.0
    s = ""
    if state == "focus": s += img("FX_Glow_01", x - 50, y - 30, w + 100, h + 60, "rgba(242,194,90,.42)", fit=False)
    fill = {"normal": "#1c232b", "focus": "#4a3513", "disabled": "#1b1c1f"}[state]
    s += nine("Frame_Bar_Large_17_Background", x + 5, y + 4, w - 10, h - 8, sc, fill)
    s += nine("Frame_Bar_Large_17", x, y, w, h, sc, style={"normal": "", "focus": GOLDF, "disabled": DIMF}[state])
    col = {"normal": PARCH, "focus": "#fff3cf", "disabled": "#6b6a69"}[state]
    tx, tw = x + h * .45, w - h * .9
    if key:
        kw = keyw(key, h * .58)
        s += keycap(key, tx, y + h * .21, h * .58, dim=state == "disabled"); tx += kw + 8; tw -= kw + 8
    if ico: s += icon(ico, tx + 14, y + h / 2, h * .55, col); tx += 34; tw -= 34
    return s + text(label, tx, y, tw, h, size, col, "body", "center" if not (key or ico) else "left", "white-space:nowrap;")
def keyw(label, size): return size if len(label) == 1 else size * (.5 + .42 * len(label))
def keycap(label, x, y, size=32, dim=False):
    w = keyw(label, size)
    return (nine("ICON_Input_PC_Button_Clean", x, y, w, size, size / 256.0, "#565656" if dim else "#e9dcbd", slices=(100, 100, 100, 100), tex=False)
            + text(label, x, y, w, size, int(size * .56), "#15181c", "body", "center", "text-shadow:none;"))
def rule(x, y, w, tint=BRONZE, h=14):
    return img("Line_Horizontal_02", x, y, w, h, tint)
def caption(label, x, y, w, color=BRONZE, size=20):
    tw = len(label) * size * 0.62 + 12
    return text(label, x, y, w, 26, size, color, "body", "left", "letter-spacing:1px;") + img("Sigil_Diamond_Medium_01", x + tw + 4, y + 8, 10, 10, color) + rule(x + tw + 26, y + 7, max(20, w - tw - 26), color, 12)
def socket(cx, cy, size, ico=None, ink=PARCH, state="normal", fill="#1b1d26"):
    """Rune socket: Ring_Small_12 ring + recess, optional rune icon."""
    s = ""
    if state == "focus": s += icon("FX_Glow_01", cx, cy, size * 2.0, "rgba(242,194,90,.5)")
    s += img("Ring_Small_12_Background", cx - size * .4, cy - size * .4, size * .8, size * .8, fill)
    s += img("Ring_Small_12_Variant_01", cx - size / 2, cy - size / 2, size, size, style=GOLDF if state == "focus" else "")
    if ico: s += icon(ico, cx, cy, size * .5, ink)
    return s
def diamond(cx, cy, size, ico, kind="battle", state="normal", icotint=PARCH):
    """Map node socket. kind: battle (iron), elite / lord / keep (red trim: threats only)."""
    s = ""
    if state == "focus": s += icon("FX_Glow_01", cx, cy, size * 2.4, "rgba(242,194,90,.6)")
    elif state == "choice": s += icon("FX_Glow_01", cx, cy, size * 1.9, "rgba(242,170,70,.34)")
    s += img("SPR_DarkFantasy_Frame_Diamond_01_Background", cx - size * .46, cy - size * .46, size * .92, size * .92, "#14171d" if kind == "battle" else "#2a0f0e")
    fr = "SPR_DarkFantasy_Frame_Diamond_04" if kind == "battle" else "Frame_Diamond_Small_01"
    s += img(fr, cx - size / 2, cy - size / 2, size, size, style=GOLDF if (state == "focus" and kind == "battle") else "")
    return s + icon(ico, cx, cy, size * .42, icotint)
CSS = f"""
@font-face{{font-family:Pirata;src:url('file:///{ROOT}/Assets/Synty/InterfaceDarkFantasyHUD/Fonts/Pirata%20One/PirataOne-Regular.ttf');}}
@font-face{{font-family:Museum;src:url('file:///{ROOT}/Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT%20Museum/LTMuseum-Bold.ttf');}}
html,body{{margin:0;overflow:hidden;background:#000;}}
#s{{position:relative;overflow:hidden;}}
.t{{position:absolute;display:flex;line-height:1.22;text-shadow:0 2px 3px rgba(0,0,0,.85);box-sizing:border-box;}}
.t span{{display:block;max-width:100%;}}
.body{{font-family:Museum,serif;}} .disp{{font-family:Pirata,serif;text-transform:uppercase;}}
b{{font-weight:normal;color:{GOLD};}} i{{font-style:normal;color:{MUTED};}} em{{font-style:normal;color:{POS};}}
"""
CHECK = """<pre id="chk" style="display:none"></pre><script>
document.fonts.ready.then(()=>{setTimeout(()=>{const out=[];const R=[];
for(const d of document.querySelectorAll('.t')){const sp=d.firstElementChild;if(!sp)continue;const r=document.createRange();r.selectNodeContents(sp);
const a=r.getBoundingClientRect(),b=d.getBoundingClientRect();const fs=parseFloat(getComputedStyle(sp).fontSize);const tx=sp.textContent.trim().slice(0,46);
if(!tx)continue;if(/\\b(pays|fork|line|lines)\\b/i.test(sp.textContent))out.push('WORD '+tx);if(fs<24)out.push('SMALL '+fs+' '+tx);const tol=fs*.2;
if(a.left<b.left-1||a.right>b.right+1||a.top<b.top-tol||a.bottom>b.bottom+tol)out.push('OVER '+tx+' | text '+[a.left,a.top,a.right,a.bottom].map(Math.round)+' box '+[b.left,b.top,b.right,b.bottom].map(Math.round));
R.push([a.left+1,a.top+fs*.15,a.right-1,a.bottom-fs*.15,tx]);}
for(let i=0;i<R.length;i++)for(let j=i+1;j<R.length;j++){const p=R[i],q=R[j];if(p[0]<q[2]&&q[0]<p[2]&&p[1]<q[3]&&q[1]<p[3])out.push('OVERLAP '+p[4]+' || '+q[4]);}
document.getElementById('chk').textContent='CHK:'+(out.join('\\n')||'CLEAN')+':END';},300);});</script>"""
def page(fname, body, bg=None, title="mock", W=1920, H=1080, bgstyle="filter:blur(3px);transform:scale(1.01);"):
    bgs = f"<img src=\"{url(bg)}\" style=\"position:absolute;left:0;top:0;width:{W}px;height:{H}px;{bgstyle}\">" if bg else ""
    css = CSS + f"html,body,#s{{width:{W}px;height:{H}px;}}"
    html = f"<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>{title}</title><style>{css}</style></head><body><div id=\"s\">{bgs}{body}</div>{CHECK}</body></html>"
    open(OUT + "/" + fname, "w", encoding="utf-8").write(html)
    open(os.path.dirname(os.path.abspath(__file__)) + "/used.txt", "w").write("\n".join(sorted(USED)) + "\n")
def dim(alpha=.55):
    return (f"<div style=\"position:absolute;inset:0;background:rgba(6,7,10,{alpha});\"></div>"
            + img("Background_Vignette_01", 0, 0, 1920, 1080, "rgba(0,0,0,.6)", fit=False))

def crop(cap, sx, sy, sw, sh, x, y, scale=1.0, feather=0):
    """Show a region of an existing capture of the game (domain flag, live weapon render, today's card)."""
    m = ""
    if feather:
        m = (f"-webkit-mask:linear-gradient(90deg,transparent,#000 {feather}px,#000 calc(100% - {feather}px),transparent),"
             f"linear-gradient(transparent,#000 {feather}px,#000 calc(100% - {feather}px),transparent);-webkit-mask-composite:source-in;")
    return (f"<div style=\"position:absolute;left:{x}px;top:{y}px;width:{sw*scale:.0f}px;height:{sh*scale:.0f}px;"
            f"background:url('{url(cap)}') {-sx*scale:.0f}px {-sy*scale:.0f}px/{1920*scale:.0f}px {1080*scale:.0f}px no-repeat;{m}\"></div>")
