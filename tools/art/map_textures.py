"""Paint the arena's tileable ground textures (toon look: flat colors, soft blotches, inked lines).

    python tools/art/map_textures.py

Writes magus-unity/Assets/Magus/Art/Map/ground_grass.png and ground_stone.png (512 x 512, tiling).
`Magus > Map > Build Sandbox Arena` uses them on the MagusToon materials. Rerunning overwrites them.
Needs numpy and Pillow. Seeded, so the output is the same every run.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "magus-unity", "Assets", "Magus", "Art", "Map")
N = 512


def tile_noise(rng, cells):
    """Smooth value noise that wraps at the edges."""
    grid = rng.random((cells, cells))
    x = np.linspace(0, cells, N, endpoint=False)
    i0 = np.floor(x).astype(int)
    f = x - i0
    f = f * f * (3 - 2 * f)
    i1 = (i0 + 1) % cells
    a = grid[np.ix_(i0, i0)] * (1 - f)[None, :] + grid[np.ix_(i0, i1)] * f[None, :]
    b = grid[np.ix_(i1, i0)] * (1 - f)[None, :] + grid[np.ix_(i1, i1)] * f[None, :]
    return a * (1 - f)[:, None] + b * f[:, None]


def posterize(v, steps):
    return np.floor(v * steps) / steps


def grass():
    rng = np.random.default_rng(7)
    n = 0.6 * tile_noise(rng, 4) + 0.3 * tile_noise(rng, 8) + 0.1 * tile_noise(rng, 16)
    bands = posterize(np.clip((n - 0.25) / 0.5, 0, 1), 3)  # three flat tones, toon style
    dark = np.array([94, 166, 82]); mid = np.array([112, 184, 90]); light = np.array([132, 200, 100])
    col = np.where(bands[..., None] < 0.34, dark, np.where(bands[..., None] < 0.67, mid, light)).astype(np.float32)
    img = Image.fromarray(col.astype(np.uint8), "RGB").filter(ImageFilter.GaussianBlur(1.2))

    # Little grass strokes, drawn three times over so they wrap.
    d = ImageDraw.Draw(img)
    for _ in range(260):
        x, y = rng.integers(0, N, 2)
        h = rng.integers(6, 12)
        lean = rng.integers(-3, 4)
        shade = tuple(int(c) for c in (light if rng.random() < 0.55 else dark) * (1.08 if rng.random() < 0.5 else 0.92))
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                d.line([(x + ox, y + oy), (x + ox + lean, y + oy - h)], fill=shade, width=2)
    # A few tiny flowers.
    for _ in range(18):
        x, y = rng.integers(0, N, 2)
        c = [(255, 246, 214), (255, 214, 102), (236, 160, 190)][rng.integers(0, 3)]
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                d.ellipse([x + ox - 3, y + oy - 3, x + ox + 3, y + oy + 3], fill=c)
    return img


def stone():
    rng = np.random.default_rng(11)
    base = np.array([226, 208, 172], np.float32)
    img = Image.new("RGB", (N, N), (150, 124, 92))  # the grout
    d = ImageDraw.Draw(img)
    # Flagstones on a staggered grid, each a slightly different tone, with inked grout.
    rows, cols = 6, 6
    h, w = N / rows, N / cols
    for r in range(rows):
        off = (w / 2) * (r % 2)
        for c in range(-1, cols + 1):
            x0 = c * w + off; y0 = r * h
            tone = base * rng.uniform(0.9, 1.05)
            inset = 4
            poly = [(x0 + inset + rng.uniform(-2, 2), y0 + inset + rng.uniform(-2, 2)),
                    (x0 + w - inset + rng.uniform(-2, 2), y0 + inset + rng.uniform(-2, 2)),
                    (x0 + w - inset + rng.uniform(-2, 2), y0 + h - inset + rng.uniform(-2, 2)),
                    (x0 + inset + rng.uniform(-2, 2), y0 + h - inset + rng.uniform(-2, 2))]
            for ox in (-N, 0, N):
                p = [(x + ox, y) for x, y in poly]
                d.polygon(p, fill=tuple(int(v) for v in tone), outline=(150, 124, 92))
                # A highlight along the top edge.
                d.line([p[0], p[1]], fill=tuple(int(min(255, v * 1.08)) for v in tone), width=3)
    arr = np.asarray(img).astype(np.float32)
    # Soft wear blotches.
    n = tile_noise(rng, 8)
    arr *= (0.94 + 0.08 * posterize(n, 3))[..., None]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")


def main():
    os.makedirs(OUT, exist_ok=True)
    grass().save(os.path.join(OUT, "ground_grass.png"), optimize=True)
    stone().save(os.path.join(OUT, "ground_stone.png"), optimize=True)
    print("wrote", OUT)


if __name__ == "__main__":
    main()
