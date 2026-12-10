"""Deterministic neutral stockinette tile. Run from repository root; requires Pillow."""
from math import sin, cos, pi, sqrt
from pathlib import Path
from PIL import Image

SIZE = 256


def yarn(x, y):
    # A row joins the row above: two rounded, gently curved V legs.
    value = 0.43
    best = -1.0
    for row in (-1, 0, 1):
        t = min(1.0, max(0.0, y - row + 0.13))
        for side in (-1, 1):
            cx = 0.5 + side * (0.39 * (1 - t) + 0.035 * sin(pi * t))
            derivative = side * (-0.39 + 0.035 * pi * cos(pi * t))
            for col in (-1, 0, 1):
                # Local tube cross-section, with rounded ends tucked into the next row.
                dx = x - cx - col
                dy = y - row + 0.13 - t
                signed = dx / sqrt(1 + derivative * derivative)
                distance = sqrt(signed * signed + dy * dy)
                radius = 0.174 + 0.009 * sin(2 * pi * t)
                cover = max(0.0, min(1.0, (radius + 0.014 - distance) / 0.025))
                if cover == 0:
                    continue
                cross = max(-1.0, min(1.0, signed / radius))
                roundness = sqrt(max(0.0, 1.0 - cross * cross))
                # Broad matte tube lighting, fine twisted plies rather than pixel noise.
                twist = sin(2 * pi * (cross * 2.8 + t * 5.0))
                fiber = sin(2 * pi * (cross * 10.0 + t * 15.0))
                shade = 0.55 + 0.34 * roundness - 0.065 * cross + 0.026 * twist + 0.009 * fiber
                depth = cover * roundness
                if depth > best:
                    best = depth
                    value = 0.43 * (1 - cover) + shade * cover
    return round(255 * min(1.0, max(0.0, value)))


def main():
    image = Image.new("RGBA", (SIZE, SIZE))
    pixels = image.load()
    for y in range(SIZE):
        for x in range(SIZE):
            # Exact matching borders also survive clamped uGUI sprites and mip reduction.
            v = yarn((x % (SIZE - 1)) / (SIZE - 1), (y % (SIZE - 1)) / (SIZE - 1))
            pixels[x, y] = (v, v, v, 255)
    target = Path("Assets/Resources/FieldCraft/stitch.png")
    target.parent.mkdir(parents=True, exist_ok=True)
    image.save(target)


if __name__ == "__main__":
    main()
