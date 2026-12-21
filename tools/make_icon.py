"""Draws the application icon (src/Screenshot/app.ico). Run: python3 tools/make_icon.py"""
from pathlib import Path

from PIL import Image, ImageDraw

SIZES = [16, 20, 24, 32, 40, 48, 64, 256]
BLUE = (0, 103, 192, 255)
WHITE = (255, 255, 255, 255)


def draw(size: int) -> Image.Image:
    scale = 8                      # draw large, then shrink for smooth edges
    s = size * scale
    image = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(image)
    d.rounded_rectangle([0, 0, s - 1, s - 1], radius=s * 0.2, fill=BLUE)

    # four corner marks of a selection frame
    m, length, w = s * 0.22, s * 0.2, max(scale, round(s * 0.085))
    for cx, cy, dx, dy in [(m, m, 1, 1), (s - m, m, -1, 1), (m, s - m, 1, -1), (s - m, s - m, -1, -1)]:
        d.line([(cx, cy), (cx + dx * length, cy)], fill=WHITE, width=w)
        d.line([(cx, cy), (cx, cy + dy * length)], fill=WHITE, width=w)
        d.ellipse([cx - w / 2, cy - w / 2, cx + w / 2, cy + w / 2], fill=WHITE)

    r = s * 0.11                   # centre dot
    d.ellipse([s / 2 - r, s / 2 - r, s / 2 + r, s / 2 + r], fill=WHITE)
    return image.resize((size, size), Image.LANCZOS)


if __name__ == "__main__":
    target = Path(__file__).resolve().parent.parent / "src" / "Screenshot" / "app.ico"
    images = [draw(size) for size in SIZES]
    images[-1].save(target, format="ICO", sizes=[(n, n) for n in SIZES], append_images=images[:-1])
    print("wrote", target)
