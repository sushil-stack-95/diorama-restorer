#!/usr/bin/env python3
"""Generate 5 annotated 640x360 How-to-Play step screenshots for Diorama Restorer."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
GUIDE_DIRS = [
    ROOT / "prototype" / "guide",
    ROOT / "backend" / "public" / "guide",
    ROOT / "website" / "guide",
]
for gd in GUIDE_DIRS:
    gd.mkdir(parents=True, exist_ok=True)


def font(size: int, bold: bool = True):
    for p in (
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
    ):
        if Path(p).exists():
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def base_canvas(step_label: str, title: str) -> tuple[Image.Image, ImageDraw.ImageDraw]:
    img = Image.new("RGB", (640, 360), "#1B1612")
    d = ImageDraw.Draw(img)
    # Outer stage frame
    d.rounded_rectangle([12, 12, 628, 348], radius=18, fill="#261F1A", outline="#44382F", width=2)
    # Step pill
    d.rounded_rectangle([28, 24, 134, 54], radius=15, fill="#1F3B34", outline="#3DD9B0", width=2)
    d.text((46, 30), step_label, font=font(14), fill="#3DD9B0")
    d.text((150, 26), title, font=font(20), fill="#F3EDE4")
    # Soft plinth shadow
    d.ellipse([190, 276, 450, 312], fill="#17120E")
    return img, d


def draw_scooter(d: ImageDraw.ImageDraw, ox: int, oy: int, color: str = "#2EA89C", tire: str = "#23201E", rim: str = "#CFD8DC"):
    pts = [
        (ox - 102, oy + 42), (ox - 102, oy + 2), (ox - 62, oy - 16), (ox - 12, oy - 14),
        (ox + 16, oy + 30), (ox + 60, oy + 30), (ox + 76, oy - 62), (ox + 95, oy - 58),
        (ox + 104, oy + 4), (ox + 94, oy + 48), (ox - 94, oy + 48),
    ]
    d.polygon(pts, fill=color)
    d.ellipse([ox - 96, oy + 22, ox - 42, oy + 76], fill=tire)
    d.ellipse([ox - 80, oy + 38, ox - 58, oy + 60], fill=rim)
    d.ellipse([ox + 48, oy + 22, ox + 102, oy + 76], fill=tire)
    d.ellipse([ox + 64, oy + 38, ox + 86, oy + 60], fill=rim)
    d.rounded_rectangle([ox - 64, oy - 32, ox + 8, oy - 10], radius=10, fill="#8C4E2B")
    d.ellipse([ox + 82, oy - 58, ox + 112, oy - 28], fill="#F3A64B")


def save_all(img: Image.Image, filename: str):
    for gd in GUIDE_DIRS:
        img.save(gd / filename, "PNG", optimize=True)


def make_guides():
    # 1. Orbit & Zoom
    img, d = base_canvas("STEP 1", "Inspect & Orbit 360°")
    draw_scooter(d, 320, 212, "#8F7159", "#4E433A", "#8B8075")
    # Circular orbit arrows
    d.arc([150, 120, 490, 290], start=195, end=345, fill="#3DD9B0", width=4)
    d.polygon([(488, 178), (470, 162), (496, 152)], fill="#3DD9B0")
    d.polygon([(152, 178), (170, 162), (144, 152)], fill="#3DD9B0")
    # Hand/touch cue
    d.ellipse([444, 128, 476, 160], outline="#FDE8A6", width=3)
    d.rounded_rectangle([120, 302, 520, 336], radius=10, fill="#191512", outline="#F3A64B", width=2)
    d.text((152, 310), "Drag empty space to rotate · Pinch/Scroll to zoom", font=font(14, False), fill="#FDE8C8")
    save_all(img, "guide-01-orbit.png")

    # 2. Clean 4 Layers (R -> G -> B -> A)
    img, d = base_canvas("STEP 2", "Scrub 4 Surface Layers")
    draw_scooter(d, 320, 198, "#997355", "#51453C", "#8C8177")
    # Clean scrubbed swath
    d.ellipse([270, 168, 390, 232], fill="#2EA89C", outline="#3DD9B0", width=3)
    d.ellipse([226, 184, 274, 218], fill="#C7B79E")  # dust
    d.ellipse([390, 192, 434, 224], fill="#8A4426")  # rust
    # Tool order strip
    chips = [("1. Brush R", "#D7C7AD"), ("2. Scraper G", "#C55D34"), ("3. Polish B", "#7DD3FC"), ("4. Paint A", "#2EB8A6")]
    x = 58
    for label, col in chips:
        d.rounded_rectangle([x, 294, x + 124, 332], radius=10, fill="#1B1612", outline=col, width=2)
        d.ellipse([x + 10, 307, x + 22, 319], fill=col)
        d.text((x + 28, 303), label, font=font(13), fill="#F3EDE4")
        x += 134
    save_all(img, "guide-02-clean.png")

    # 3. Unlock Seized Latch (Micro-Puzzle)
    img, d = base_canvas("STEP 3", "Unlock Seized Latches")
    # Puzzle card mockup
    d.rounded_rectangle([140, 96, 500, 286], radius=18, fill="#221C17", outline="#F3A64B", width=3)
    d.text((228, 118), "Seized Latch Detected", font=font(18), fill="#F3A64B")
    d.text((178, 152), "Hold to spray oil / unscrew / heat clamp", font=font(14, False), fill="#C9BCA9")
    d.rounded_rectangle([176, 190, 464, 212], radius=11, fill="#14110F", outline="#4A3F35", width=2)
    d.rounded_rectangle([178, 192, 396, 210], radius=9, fill="#3DD9B0")
    d.rounded_rectangle([176, 228, 392, 266], radius=10, fill="#47321B", outline="#F3A64B", width=2)
    d.text((210, 237), "Hold to Spray Oil", font=font(15), fill="#FFE8C8")
    d.rounded_rectangle([404, 228, 464, 266], radius=10, fill="#2F2923", outline="#5A4D40", width=2)
    d.text((414, 238), "Close", font=font(13), fill="#F3EDE4")
    d.text((186, 306), "Press & hold until the bar fills 100% to free the part", font=font(14, False), fill="#FDE8C8")
    save_all(img, "guide-03-puzzle.png")

    # 4. Drag & Snap Parts
    img, d = base_canvas("STEP 4", "Drag & Snap Parts")
    draw_scooter(d, 320, 196, "#2EA89C")
    # Glowing dashed ghost outline for detached cowling
    d.ellipse([212, 180, 304, 228], outline="#3DD9B0", width=4)
    # Floating part from tray + motion arrow
    d.rounded_rectangle([240, 286, 400, 326], radius=12, fill="#2F2822", outline="#3DD9B0", width=2)
    d.text((262, 297), "+ Engine Cowling", font=font(14), fill="#F3EDE4")
    d.line([(295, 284), (262, 232)], fill="#FDE8A6", width=4)
    d.polygon([(256, 222), (254, 244), (274, 236)], fill="#FDE8A6")
    d.text((442, 212), "Snap onto glowing", font=font(13), fill="#3DD9B0")
    d.text((442, 230), "target outline!", font=font(13), fill="#3DD9B0")
    save_all(img, "guide-04-snap.png")

    # 5. Before/After Reveal & Share 9:16
    img, d = base_canvas("STEP 5", "Reveal & Share 9:16 Card")
    before = Image.new("RGB", (640, 360), "#261F1A")
    bd = ImageDraw.Draw(before)
    draw_scooter(bd, 320, 200, "#9A7254", "#5A4D43", "#8A7C6F")
    bd.ellipse([240, 185, 306, 222], fill="#8A4426")
    after = Image.new("RGB", (640, 360), "#261F1A")
    ad = ImageDraw.Draw(after)
    draw_scooter(ad, 320, 200, "#2EA89C")
    img.paste(before.crop((190, 120, 320, 285)), (190, 120))
    img.paste(after.crop((320, 120, 460, 285)), (320, 120))
    d.line([(320, 110), (320, 286)], fill="#3DD9B0", width=4)
    d.text((228, 92), "BEFORE", font=font(14), fill="#F3A64B")
    d.text((352, 92), "AFTER", font=font(14), fill="#3DD9B0")
    # Action pills
    for label, x0, x1, col in [("Wipe Slider", 86, 226, "#3DD9B0"), ("2× Coins", 242, 370, "#F3A64B"), ("Share 9:16", 386, 536, "#3DD9B0")]:
        d.rounded_rectangle([x0, 294, x1, 332], radius=10, fill="#191512", outline=col, width=2)
        d.text((x0 + 22, 304), label, font=font(14), fill="#F3EDE4")
    save_all(img, "guide-05-reveal.png")
    print("Generated 5 guide images in prototype/guide, backend/public/guide, website/guide")


if __name__ == "__main__":
    make_guides()
