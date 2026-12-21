"""Turns the window pictures from a CI run into the pictures shown in the README.

The Windows tests photograph every window (artifact "window-pictures", folder "de" for the
German interface). This cuts the window out of such a photo and puts it on a transparent
background with a shadow.

Run: python3 tools/readme_pictures.py <folder with the German pictures>
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

PICTURES = {
    "preview-light.png": "vorschau.png",
    "settings-dark.png": "einstellungen-dunkel.png",
    "welcome-light.png": "erster-start.png",
}


def cut(source: Path, target: Path, pad: int = 28) -> None:
    photo = Image.open(source).convert("RGBA")
    # The photo was taken 12 px around the window's bounds, which include invisible resize borders.
    window = photo.crop((12 + 8, 12 + 1, photo.width - 12 - 8, photo.height - 12 - 8))
    mask = Image.new("L", window.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, window.width - 1, window.height - 1], radius=7, fill=255)

    result = Image.new("RGBA", (window.width + 2 * pad, window.height + 2 * pad), (0, 0, 0, 0))
    shadow = Image.new("RGBA", result.size, (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle(
        [pad, pad + 6, pad + window.width - 1, pad + window.height + 5], radius=10, fill=(0, 0, 0, 90))
    result = Image.alpha_composite(result, shadow.filter(ImageFilter.GaussianBlur(12)))
    result.paste(window, (pad, pad), mask)
    result.save(target, optimize=True)
    print("wrote", target)


if __name__ == "__main__":
    folder = Path(sys.argv[1])
    images = Path(__file__).resolve().parent.parent / "docs" / "images"
    images.mkdir(parents=True, exist_ok=True)
    for name, target in PICTURES.items():
        cut(folder / name, images / target)
