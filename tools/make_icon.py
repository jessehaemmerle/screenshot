"""Draws the application icon (src/Screenshot/app.ico). Run: python3 tools/make_icon.py"""
import io
import struct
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


def bitmap_frame(image: Image.Image) -> bytes:
    """A classic icon frame: 32-bit bitmap, bottom-up, followed by an (unused) 1-bit mask."""
    size = image.width
    rgba = image.convert("RGBA")
    rows = [rgba.crop((0, y, size, y + 1)).tobytes("raw", "BGRA") for y in range(size - 1, -1, -1)]
    mask_row = bytes(((size + 31) // 32) * 4)
    header = struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    return header + b"".join(rows) + mask_row * size


def png_frame(image: Image.Image) -> bytes:
    buffer = io.BytesIO()
    image.save(buffer, format="PNG")
    return buffer.getvalue()


if __name__ == "__main__":
    target = Path(__file__).resolve().parent.parent / "src" / "Screenshot" / "app.ico"
    frames = [(size, png_frame(draw(size)) if size >= 256 else bitmap_frame(draw(size))) for size in SIZES]

    offset = 6 + 16 * len(frames)
    directory = struct.pack("<HHH", 0, 1, len(frames))
    for size, data in frames:
        directory += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(data), offset)
        offset += len(data)
    target.write_bytes(directory + b"".join(data for _, data in frames))
    print("wrote", target, target.stat().st_size, "bytes")
