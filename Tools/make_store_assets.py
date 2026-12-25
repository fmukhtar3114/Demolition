"""Makes the Play Store images in Store/ from game screenshots and the app icon.

1. Take 1080x1920 screenshots with the Windows test build (Demolition > Build > Windows test build):
     Demolition.exe -batchmode -demoshots <raw>/menu -demomenus -demojobs 3-3 -demosize 1080x1920
     Demolition.exe -batchmode -demoshots <raw>/jobs -demojobs 14-18 -demosize 1080x1920
     Demolition.exe -batchmode -demoshots <raw>/new -demojobs 22-34 -demosize 1080x1920 -demoburst 14
2. python Tools/make_store_assets.py <raw>

Needs Pillow. Uses Arial Bold from Windows, like the game's own text.
"""
import glob, math, os, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Store")
ICON = os.path.join(ROOT, "Assets", "Demolition", "Icon")
YELLOW, BROWN, ORANGE, WHITE = (255, 198, 46), (74, 26, 8), (240, 86, 42), (255, 255, 255)

# file name, screenshot it uses, caption, background (top, bottom)
SHOTS = [
    ("1-blast", "job14_blast", "BRING TOWERS\nCRASHING DOWN", (0x3A, 0x22, 0x6B), (0xE8, 0x5B, 0x3A)),
    ("2-plant", "job03_plan", "PLANT YOUR CHARGES,\nHIT DETONATE", (0x46, 0x22, 0x78), (0xB8, 0x45, 0x82)),
    ("3-protect", "job18_plan", "KEEP HOMES\nAND CARS SAFE", (0x0E, 0x4A, 0x55), (0x2F, 0xA8, 0x66)),
    ("4-wrecking-ball", "job34_burst12", "SWING THE\nWRECKING BALL", (0x0E, 0x3C, 0x46), (0x4F, 0xA8, 0x96)),
    ("5-gas", "job22_burst03", "SET OFF A\nCHAIN REACTION", (0x4A, 0x16, 0x1C), (0xF0, 0x6A, 0x2C)),
    ("6-glass", "job26_burst04", "SHATTER\nTHE GLASS", (0x2E, 0x3A, 0x94), (0xD8, 0x8C, 0xC4)),
    ("7-stars", "job03_result", "USE FEWER CHARGES,\nEARN 3 STARS", (0x5A, 0x24, 0x7A), (0xF0, 0x8A, 0x3C)),
    ("8-jobs", "map_end", "35 JOBS IN\n7 DISTRICTS", (0x2A, 0x20, 0x5C), (0x2C, 0x8C, 0x8C)),
]


def font(size):
    return ImageFont.truetype("arialbd.ttf", size)


def gradient(w, h, top, bottom):
    g = Image.linear_gradient("L").resize((w, h))
    return Image.composite(Image.new("RGB", (w, h), bottom), Image.new("RGB", (w, h), top), g)


def rays(img, cx, cy, n=14, alpha=26):
    layer = Image.new("L", img.size, 0); d = ImageDraw.Draw(layer); r = sum(img.size)
    for i in range(n):
        a, b = (2 * math.pi * (i + k) / n for k in (0, .5))
        d.polygon([(cx, cy), (cx + r * math.cos(a), cy + r * math.sin(a)), (cx + r * math.cos(b), cy + r * math.sin(b))], fill=alpha)
    img.paste(Image.new("RGB", img.size, WHITE), (0, 0), layer)


def title(d, xy, text, size, stroke, drop, anchor="mm"):
    f = font(size)
    kw = dict(font=f, anchor=anchor, align="center", spacing=size * .16)
    d.multiline_text((xy[0], xy[1] + drop), text, fill=BROWN, stroke_width=stroke, stroke_fill=BROWN, **kw)
    d.multiline_text(xy, text, fill=YELLOW, stroke_width=stroke, stroke_fill=BROWN, **kw)


def rounded(size, radius):
    m = Image.new("L", (size[0] * 2, size[1] * 2), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size[0] * 2 - 1, size[1] * 2 - 1), radius * 2, fill=255)
    return m.resize(size, Image.LANCZOS)


def screenshot(raw, name, source, caption, top, bottom):
    files = [f for f in glob.glob(os.path.join(raw, "**", "*.png"), recursive=True) if f.endswith("_%s.png" % source)]
    if not files:
        sys.exit("No screenshot called *_%s.png in %s" % (source, raw))
    game = Image.open(files[0]).convert("RGB")
    W, H = 1080, 1920
    img = gradient(W, H, top, bottom); rays(img, W // 2, 1100)
    w = 846; h = round(w * game.height / game.width); x, y = (W - w) // 2, 372
    shadow = Image.new("L", (W, H), 0); ImageDraw.Draw(shadow).rounded_rectangle((x - 14, y + 6, x + w + 14, y + h + 34), 58, fill=150)
    img.paste(Image.new("RGB", (W, H), (10, 6, 24)), (0, 0), shadow.filter(ImageFilter.GaussianBlur(20)))
    ImageDraw.Draw(img).rounded_rectangle((x - 12, y - 12, x + w + 12, y + h + 12), 54, fill=(24, 18, 44))
    img.paste(game.resize((w, h), Image.LANCZOS), (x, y), rounded((w, h), 44))
    title(ImageDraw.Draw(img), (W // 2, 182), caption, 80, 9, 9)
    img.save(os.path.join(OUT, "screenshot-%s.png" % name))


def banner():
    W, H = 2048, 1000                      # drawn at double size
    img = gradient(W, H, (0x3A, 0x1E, 0x66), (0xFF, 0x9A, 0x4A)); mid = gradient(W, H, (0xB8, 0x45, 0x78), (0xFF, 0xB0, 0x5A))
    img = Image.blend(img, mid, .45); rays(img, 1560, 690, 18, 34)
    d = ImageDraw.Draw(img)
    x = 0
    for i in range(24):                    # dark skyline along the bottom
        w, h = 70 + (i * 37) % 60, 110 + (i * 83) % 190
        d.rectangle((x, H - h, x + w, H), fill=(0x45, 0x22, 0x5C))
        for wy in range(H - h + 24, H - 40, 44):
            for wx in range(x + 16, x + w - 20, 32):
                if (wx * 7 + wy * 3 + i) % 5 < 2: d.rectangle((wx, wy, wx + 12, wy + 18), fill=(0xFF, 0xC8, 0x6A))
        x += w + 12
    tower = Image.open(os.path.join(ICON, "IconForeground.png")).convert("RGBA")
    tower = tower.crop(tower.getchannel("A").getbbox()); k = 900 / tower.height
    tower = tower.resize((round(tower.width * k), 900), Image.LANCZOS)
    img.paste(tower, (1330, 62), tower)
    d = ImageDraw.Draw(img)
    title(d, (690, 410), "DEMOLITION", 182, 18, 18)
    d.rounded_rectangle((215, 554, 1165, 654), 40, fill=ORANGE)
    d.text((690, 603), "BLAST TOWERS, SAVE HOMES", font=font(56), fill=WHITE, anchor="mm")
    img.resize((1024, 500), Image.LANCZOS).save(os.path.join(OUT, "feature-graphic.png"))


if __name__ == "__main__":
    if len(sys.argv) != 2: sys.exit(__doc__)
    os.makedirs(OUT, exist_ok=True)
    Image.open(os.path.join(ICON, "Icon.png")).convert("RGBA").resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, "icon-512.png"))
    banner()
    for s in SHOTS: screenshot(sys.argv[1], *s)
    for f in sorted(glob.glob(os.path.join(OUT, "*.png"))):
        i = Image.open(f); print(os.path.basename(f), i.size, i.mode, "%d KB" % (os.path.getsize(f) // 1024))
