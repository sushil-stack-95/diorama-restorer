#!/usr/bin/env python3
"""Generate 4 exact 1280x720 landscape Play Store screenshots for Diorama Restorer."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "play_store_assets" / "screenshots"
OUT.mkdir(parents=True, exist_ok=True)


def font(size: int, bold: bool = True):
    candidates = [
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
    ]
    for p in candidates:
        if Path(p).exists():
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def draw_frame(bg_top: str, bg_bot: str, title: str, subtitle: str, badge: str) -> tuple[Image.Image, ImageDraw.ImageDraw]:
    w, h = 1280, 720
    img = Image.new("RGB", (w, h), bg_top)
    d = ImageDraw.Draw(img)

    # Top bar
    d.rounded_rectangle([24, 18, 1256, 78], radius=16, fill="#221E1A", outline="#3A322B", width=2)
    d.rounded_rectangle([44, 31, 160, 65], radius=10, fill="#2F2923", outline="#4C4238", width=2)
    d.text((64, 37), "Shelves", font=font(17), fill="#F3EDE4")
    d.text((184, 34), title, font=font(24), fill="#F3EDE4")
    d.rounded_rectangle([1030, 31, 1236, 65], radius=17, fill="#1F3B34", outline="#3DD9B0", width=2)
    d.text((1052, 38), badge, font=font(14), fill="#3DD9B0")

    # Stage & Inspector
    d.rounded_rectangle([24, 94, 980, 616], radius=18, fill=bg_bot, outline="#3A322B", width=2)
    d.rounded_rectangle([996, 94, 1256, 616], radius=18, fill="#221E1A", outline="#3A322B", width=2)
    d.text((1020, 118), "PARTS & STAGES", font=font(15), fill="#B0A496")

    # Bottom dock
    d.rounded_rectangle([24, 632, 1256, 702], radius=16, fill="#221E1A", outline="#3A322B", width=2)
    tools = [("Orbit", "#E5DFD5"), ("Brush R", "#D7C7AD"), ("Scraper G", "#C55D34"), ("Polish B", "#7DD3FC"), ("Paint A", "#2EB8A6"), ("Hyper 30s", "#F3A64B")]
    x = 42
    for label, col in tools:
        d.rounded_rectangle([x, 648, x + 132, 686], radius=10, fill="#2B2520", outline="#3DD9B0" if label == "Brush R" else "#453C33", width=2)
        d.ellipse([x + 12, 661, x + 24, 673], fill=col)
        d.text((x + 32, 657), label, font=font(15), fill="#F3EDE4")
        x += 144

    # Caption pill
    d.rounded_rectangle([54, 540, 610, 594], radius=14, fill="#171412", outline="#F3A64B", width=2)
    d.text((76, 554), subtitle, font=font(20), fill="#FDE8C8")
    return img, d


def draw_parts_list(d: ImageDraw.ImageDraw, items: list[tuple[str, int]]):
    y = 158
    for name, pct in items:
        d.rounded_rectangle([1016, y, 1236, y + 66], radius=11, fill="#2B2520", outline="#3DD9B0" if pct >= 90 else "#3C342D", width=2)
        d.text((1030, y + 10), name, font=font(16), fill="#F3EDE4")
        d.text((1182, y + 10), f"{pct}%", font=font(15), fill="#3DD9B0" if pct >= 90 else "#F3A64B")
        d.rounded_rectangle([1030, y + 42, 1222, y + 50], radius=4, fill="#171412")
        fill_w = int(192 * (pct / 100))
        if fill_w > 0:
            d.rounded_rectangle([1030, y + 42, 1030 + fill_w, y + 50], radius=4, fill="#3DD9B0")
        y += 80


def make_all():
    # 1. Vintage Scooter Before/After (distinct dusty/rusty BEFORE half vs shiny AFTER half)
    img, d = draw_frame("#171412", "#2D251E", "Vintage Scooter", "Before -> After Dust-to-Shine Reveal", "9:16 REVEAL READY")
    d.ellipse([260, 440, 740, 505], fill="#191410")
    after_layer = Image.new("RGB", img.size, "#2D251E")
    ad = ImageDraw.Draw(after_layer)
    ad.ellipse([260, 440, 740, 505], fill="#191410")
    ad.polygon([(330, 390), (330, 310), (410, 270), (500, 275), (540, 355), (610, 355), (640, 200), (675, 205), (695, 340), (675, 415), (345, 415)], fill="#2EA89C")
    ad.ellipse([340, 360, 435, 455], fill="#24201E"); ad.ellipse([372, 392, 403, 423], fill="#CFD8DC")
    ad.ellipse([595, 360, 690, 455], fill="#24201E"); ad.ellipse([627, 392, 658, 423], fill="#CFD8DC")
    ad.rounded_rectangle([395, 240, 520, 280], radius=16, fill="#8C4E2B")
    ad.ellipse([650, 210, 705, 265], fill="#F3A64B"); ad.ellipse([664, 224, 691, 251], fill="#FFF3C4")

    before_layer = Image.new("RGB", img.size, "#2D251E")
    bd = ImageDraw.Draw(before_layer)
    bd.ellipse([260, 440, 740, 505], fill="#191410")
    bd.polygon([(330, 390), (330, 310), (410, 270), (500, 275), (540, 355), (610, 355), (640, 200), (675, 205), (695, 340), (675, 415), (345, 415)], fill="#9A7254")
    bd.ellipse([340, 360, 435, 455], fill="#5D5045"); bd.ellipse([372, 392, 403, 423], fill="#8A7C6F")
    bd.rounded_rectangle([395, 240, 520, 280], radius=16, fill="#705B4B")
    bd.ellipse([350, 305, 430, 350], fill="#87482B") # rust patch
    bd.ellipse([435, 325, 495, 370], fill="#C2B299") # dust patch

    img.paste(before_layer.crop((240, 160, 500, 510)), (240, 160))
    img.paste(after_layer.crop((500, 160, 760, 510)), (500, 160))
    d.line([(500, 118), (500, 512)], fill="#3DD9B0", width=4)
    d.text((310, 128), "BEFORE", font=font(24), fill="#F3A64B")
    d.text((545, 128), "AFTER", font=font(24), fill="#3DD9B0")
    draw_parts_list(d, [("Chassis Shell", 96), ("Front Wheel", 100), ("Engine Cowling", 94), ("Chrome Headlight", 98), ("Vintage Saddle", 100)])
    img.save(OUT / "01-vintage-scooter.png", "PNG", optimize=True)

    # 2. Brass Desk Clock
    img, d = draw_frame("#171412", "#3B2B1C", "Brass Desk Clock", "Polish Brass & Clear Enamel Dials", "OLD STUDY SHELF")
    d.rounded_rectangle([310, 445, 690, 500], radius=14, fill="#6F4222", outline="#3A2210", width=3)
    d.ellipse([390, 200, 610, 420], fill="#D4A648", outline="#8A6420", width=5)
    d.ellipse([420, 230, 580, 390], fill="#F6EFE0", outline="#6C5225", width=3)
    d.line([(500, 310), (500, 255)], fill="#2D241C", width=6)
    d.line([(500, 310), (545, 326)], fill="#2D241C", width=5)
    d.chord([445, 145, 555, 225], start=180, end=0, fill="#E0B85A", outline="#8A6420", width=3)
    draw_parts_list(d, [("Walnut Base", 95), ("Brass Drum", 92), ("Enamel Dial", 100), ("Domed Glass", 84), ("Alarm Bell", 90)])
    img.save(OUT / "02-brass-desk-clock.png", "PNG", optimize=True)

    # 3. Street Chai Cart
    img, d = draw_frame("#171412", "#472A22", "Street Chai Cart", "Heat-Loosen Clamps & Revive Classic Stalls", "STREET STALLS")
    d.rounded_rectangle([330, 320, 670, 445], radius=10, fill="#A35B32")
    d.line([(350, 320), (350, 200)], fill="#5A3A22", width=10)
    d.line([(650, 320), (650, 200)], fill="#5A3A22", width=10)
    d.polygon([(285, 220), (320, 155), (680, 155), (715, 220)], fill="#D15A47")
    d.ellipse([380, 410, 465, 495], fill="#24201E"); d.ellipse([535, 410, 620, 495], fill="#24201E")
    d.ellipse([400, 265, 480, 335], fill="#CFD8DC")
    d.rounded_rectangle([540, 275, 620, 330], radius=8, fill="#A8DCE8")
    d.rounded_rectangle([670, 225, 712, 275], radius=10, fill="#F3B74F")
    draw_parts_list(d, [("Timber Frame", 92), ("Tin Canopy", 95), ("Kettle", 100), ("Cup Rack", 96), ("Lantern", 88)])
    img.save(OUT / "03-street-chai-cart.png", "PNG", optimize=True)

    # 4. 6 Shelves Overview
    img, d = draw_frame("#171412", "#241E19", "Workshop Shelves (6)", "Unlock 6 Dioramas + Tool Skins Offline", "COZY PROGRESSION")
    cards = [
        ("Vintage Garage", "Vintage Scooter", "UNLOCKED", "#3DD9B0"),
        ("Old Study", "Brass Desk Clock", "200 COINS", "#F3A64B"),
        ("Street Stalls", "Street Chai Cart", "450 COINS", "#F3A64B"),
        ("Retro Cameras", "Film Camera", "600 COINS", "#F3A64B"),
        ("Mini Temples", "Temple Bell", "750 COINS", "#F3A64B"),
        ("Classic Audio", "Tabletop Radio", "900 COINS", "#F3A64B"),
    ]
    for i, (shelf, title, status, col) in enumerate(cards):
        cx = 56 + (i % 3) * 305
        cy = 140 + (i // 3) * 192
        d.rounded_rectangle([cx, cy, cx + 278, cy + 166], radius=16, fill="#2B2520", outline=col if i == 0 else "#463C33", width=3)
        d.text((cx + 20, cy + 20), shelf.upper(), font=font(13), fill="#B0A496")
        d.text((cx + 20, cy + 52), title, font=font(24), fill="#F3EDE4")
        d.rounded_rectangle([cx + 20, cy + 112, cx + 165, cy + 144], radius=10, fill="#1F3B34" if i == 0 else "#3D2F1C", outline=col, width=2)
        d.text((cx + 34, cy + 119), status, font=font(14), fill=col)
    draw_parts_list(d, [("Daily Bonus", 100), ("Tool Skins", 75), ("Haptics ON", 100), ("Offline Save", 100), ("Share 9:16", 100)])
    img.save(OUT / "04-shelf-select.png", "PNG", optimize=True)
    print("Generated 4 screenshots in", OUT)


if __name__ == "__main__":
    make_all()
