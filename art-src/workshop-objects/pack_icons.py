"""Fit Blender workshop renders to the game's square icon canvas.

Run with Pillow installed:
    python pack_icons.py RENDER_DIRECTORY SPRITE_DIRECTORY [gift basket album]
"""

import argparse
from pathlib import Path

from PIL import Image


def pack_icon(source: Path, destination: Path) -> None:
    with Image.open(source) as source_image:
        image = source_image.convert("RGBA")
    bounds = image.getchannel("A").point(lambda value: 255 if value > 12 else 0).getbbox()
    if bounds is None:
        raise ValueError(f"No visible pixels in {source}")

    image = image.crop(bounds)
    image.thumbnail((218, 218), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (256, 256))
    center = ((canvas.width - image.width) // 2, (canvas.height - image.height) // 2)
    canvas.alpha_composite(image, center)
    canvas.save(destination, optimize=True)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path)
    parser.add_argument("objects", nargs="*")
    args = parser.parse_args()
    args.destination.mkdir(parents=True, exist_ok=True)

    for name in args.objects or ("gift", "basket", "album"):
        if name not in ("gift", "basket", "album"):
            parser.error(f"Unknown workshop icon: {name}")
        filename = f"{name}.png"
        pack_icon(args.source / filename, args.destination / filename)


if __name__ == "__main__":
    main()
