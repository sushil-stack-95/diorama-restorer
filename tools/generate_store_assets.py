#!/usr/bin/env python3
"""Generate exact-spec Google Play Store PNG assets using Pillow (no external downloads)."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "play_store_assets"
PUBLIC_DIR = ROOT / "backend" / "public"
OUT_DIR.mkdir(parents=True, exist_ok=True)
PUBLIC_DIR.mkdir(parents=True, exist_ok=True)


def load_font(size: int, bold: bool = True) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    candidates = [
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
    ]
    for c in candidates:
        if Path(c).exists():
            return ImageFont.truetype(c, size)
    return ImageFont.load_default()


def draw_sparkle(draw: ImageDraw.ImageDraw, cx: float, cy: float, r: float, color: str):
    inner = r * 0.28
    pts = [
        (cx, cy - r), (cx + inner, cy - inner), (cx + r, cy),
        (cx + inner, cy + inner), (cx, cy + r), (cx - inner, cy + inner),
        (cx - r, cy), (cx - inner, cy - inner),
    ]
    draw.polygon(pts, fill=color)


def draw_scooter_emblem(draw: ImageDraw.ImageDraw, ox: float, oy: float, scale: float):
    def p(x: float, y: float) -> tuple[float, float]:
        return (ox + x * scale, oy + y * scale)

    # Shadow plinth
    draw.ellipse([ox - 120 * scale, oy + 78 * scale, ox + 120 * scale, oy + 106 * scale], fill="#15100D")

    # Body shell (mint-teal)
    draw.polygon([
        p(-104, 48), p(-104, 2), p(-62, -16), p(-12, -14),
        p(16, 30), p(62, 30), p(78, -68), p(98, -64),
        p(108, 4), p(96, 52), p(-96, 52),
    ], fill="#3DD9B0")
    # Gloss stripe
    draw.line([p(-78, 0), p(-28, 2), p(2, 22)], fill="#A8F5E0", width=max(2, int(6 * scale)))

    # Rear & front wheels
    for wx in (-74, 78):
        draw.ellipse([ox + (wx - 30) * scale, oy + 26 * scale, ox + (wx + 30) * scale, oy + 86 * scale], fill="#1B1816")
        draw.ellipse([ox + (wx - 12) * scale, oy + 44 * scale, ox + (wx + 12) * scale, oy + 68 * scale], fill="#CFD8DC")

    # Vintage leather saddle
    draw.rounded_rectangle([ox - 68 * scale, oy - 34 * scale, ox + 8 * scale, oy - 10 * scale], radius=12 * scale, fill="#B86B3B")

    # Brass headlight
    draw.ellipse([ox + 82 * scale, oy - 62 * scale, ox + 114 * scale, oy - 30 * scale], fill="#F3A64B")
    draw.ellipse([ox + 92 * scale, oy - 54 * scale, ox + 106 * scale, oy - 40 * scale], fill="#FFF3C4")

    # Mirror
    draw.line([p(84, -66), p(72, -98)], fill="#CFD8DC", width=max(2, int(5 * scale)))
    draw.ellipse([ox + 56 * scale, oy - 114 * scale, ox + 86 * scale, oy - 90 * scale], fill="#9AD8E8", outline="#E5F6FA", width=2)


def make_icon():
    size = 512
    img = Image.new("RGBA", (size, size), "#241B15")
    draw = ImageDraw.Draw(img)

    # Warm radial-style stepped studio glow
    for r, col in [(250, "#2C2018"), (205, "#36271C"), (160, "#402E21")]:
        draw.ellipse([256 - r, 256 - r, 256 + r, 256 + r], fill=col)

    draw_scooter_emblem(draw, 254, 286, 1.48)
    draw_sparkle(draw, 118, 128, 34, "#FDE8A6")
    draw_sparkle(draw, 396, 116, 22, "#3DD9B0")
    draw_sparkle(draw, 178, 92, 14, "#F3A64B")

    # Outer subtle frame border
    draw.rounded_rectangle([14, 14, 498, 498], radius=92, outline="#5A4434", width=6)

    out_path = OUT_DIR / "icon-512x512.png"
    img.convert("RGB").save(out_path, "PNG", optimize=True)
    img.convert("RGB").save(PUBLIC_DIR / "icon.png", "PNG", optimize=True)
    print(f"Created {out_path} ({size}x{size})")


def make_feature_graphic():
    w, h = 1024, 500
    img = Image.new("RGB", (w, h), "#171412")
    draw = ImageDraw.Draw(img)

    # Gradient studio bands
    for x in range(w):
        t = x / w
        r = int(28 + t * 24)
        g = int(22 + t * 14)
        b = int(18 + t * 8)
        draw.line([(x, 0), (x, h)], fill=(r, g, b))

    # Warm spotlight circle behind scooter
    for rad, col in [(240, "#2C221A"), (190, "#382A1E"), (140, "#443223")]:
        draw.ellipse([755 - rad, 260 - rad, 755 + rad, 260 + rad], fill=col)

    draw_scooter_emblem(draw, 752, 290, 1.38)
    draw_sparkle(draw, 610, 118, 28, "#FDE8A6")
    draw_sparkle(draw, 912, 128, 20, "#3DD9B0")
    draw_sparkle(draw, 945, 220, 12, "#F3A64B")

    # Left typography block
    badge_font = load_font(18, bold=True)
    title_font = load_font(62, bold=True)
    sub_font = load_font(24, bold=False)
    pill_font = load_font(17, bold=True)

    draw.rounded_rectangle([64, 96, 326, 134], radius=19, fill="#1F3B34", outline="#3DD9B0", width=2)
    draw.text((86, 103), "COZY 3D RESTORATION", font=badge_font, fill="#3DD9B0")

    draw.text((64, 154), "Diorama", font=title_font, fill="#F3EDE4")
    draw.text((64, 222), "Restorer", font=title_font, fill="#3DD9B0")
    draw.text((64, 306), "Clean dust. Scrape rust. Polish to shine.", font=sub_font, fill="#D5C8B8")

    # Feature pills
    pills = [("3 Dioramas", 64, 198), ("ASMR Audio", 212, 356), ("Offline Ready", 370, 534)]
    for label, x0, x1 in pills:
        draw.rounded_rectangle([x0, 366, x1, 408], radius=12, fill="#2A221C", outline="#F3A64B", width=2)
        draw.text((x0 + 18, 376), label, font=pill_font, fill="#FDE8C8")

    out_path = OUT_DIR / "feature-graphic-1024x500.png"
    img.save(out_path, "PNG", optimize=True)
    print(f"Created {out_path} ({w}x{h})")


if __name__ == "__main__":
    make_icon()
    make_feature_graphic()
