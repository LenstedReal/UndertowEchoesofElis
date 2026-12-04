#!/usr/bin/env python3
"""Rain streak sheet for World/Rain.cs.

Writes Resources/Undertow/Effects/rain_a.jpg: 1024x1024, grayscale, tileable in both directions.
White streaks on black; the importer (UndertowAssetImportQuality, Effects rule) turns the brightness
into opacity, so only the streaks are drawn. The streaks are vertical: the wind slant is in the mesh UVs.

usage: python3 rain_texture.py [output.jpg]
"""
import os
import sys

import numpy as np
from PIL import Image

SIZE = 1024
SEED = 7341


def render(size=SIZE, seed=SEED):
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), np.float32)
    count = 1100
    rows_all = np.arange(size)
    for i in range(count):
        # most streaks are faint and thin, a few are close drops: longer, brighter, wider
        near = rng.random() < 0.12
        length = int(rng.uniform(140, 320) if near else rng.uniform(50, 180))
        sigma = rng.uniform(0.9, 1.5) if near else rng.uniform(0.45, 0.9)
        bright = rng.uniform(0.55, 0.95) if near else rng.uniform(0.18, 0.55)
        cx = rng.uniform(0, size)
        y0 = int(rng.integers(0, size))
        # profile along the streak: soft head and a long fading tail (a falling drop smeared by motion blur)
        t = np.linspace(0.0, 1.0, length, dtype=np.float32)
        along = np.clip(np.sin(np.pi * t), 0.0, 1.0) ** 0.6 * (0.55 + 0.45 * t)
        rows = (y0 + np.arange(length)) % size
        half = int(np.ceil(sigma * 3.0))
        for dx in range(-half, half + 1):
            col = int(np.floor(cx)) + dx
            dist = (col + 0.5) - cx
            w = np.exp(-0.5 * (dist / sigma) ** 2)
            if w < 0.01:
                continue
            acc[rows, col % size] += bright * w * along
    del rows_all
    # a soft response curve so overlapping streaks do not burn out, then a faint floor of zero
    img = 1.0 - np.exp(-acc * 1.15)
    img = np.clip((img - 0.02) / 0.98, 0.0, 1.0)
    return img


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    default = os.path.join(here, "..", "Assets", "_Project", "Resources", "Undertow", "Effects", "rain_a.jpg")
    out = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else default)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    img = render()
    Image.fromarray((img * 255.0 + 0.5).astype(np.uint8), "L").save(out, quality=92, subsampling=0, optimize=True)
    print("wrote", out, "mean", round(float(img.mean()), 4), "max", round(float(img.max()), 3))


if __name__ == "__main__":
    main()
