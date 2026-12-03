"""Bake the APEX binnacle's stationary chopped-carbon roughness mask (Python, Pillow, NumPy)."""
from pathlib import Path
import math
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


def bake():
    width, height = 1536, 576
    rng = random.Random(622)
    noise = np.random.default_rng(622)
    chopped = Image.new("L", (width, height), 0)
    draw = ImageDraw.Draw(chopped)

    # Short ribbons of fibre share a direction within one piece of forged material.
    # Different patches catch a stationary grazing light at different intensities.
    for _ in range(12700):
        x = rng.uniform(-30, width + 30)
        y = rng.uniform(-20, height + 20)
        angle = rng.uniform(-math.pi, math.pi)
        d = (math.cos(angle), math.sin(angle))
        n = (-d[1], d[0])
        length = rng.triangular(4, 34, 11)
        breadth = length * rng.uniform(.12, .30)
        mid = rng.randint(24, 138)

        def point(along, across):
            return (x + d[0] * along + n[0] * across, y + d[1] * along + n[1] * across)

        draw.polygon([point(-length*.49, -breadth*.60), point(length*.20,-breadth*.48),
                      point(length*.56, -breadth*.1), point(length*.38, breadth*.48),
                      point(-length*.36,breadth*.52)], fill=mid)
        for _ in range(rng.randint(2, 6)):
            offset = rng.uniform(-breadth*.4, breadth*.38)
            draw.line([point(-length*rng.uniform(.15,.43), offset),
                       point(length*rng.uniform(.12,.39), offset + rng.uniform(-.4,.4))],
                      fill=max(0, min(185, mid + rng.randint(-26, 32))), width=1)

    def field(cols, rows, blur):
        small = Image.fromarray(noise.integers(0, 256, (rows, cols), dtype=np.uint8))
        up = small.resize((width, height), Image.Resampling.BICUBIC).filter(ImageFilter.GaussianBlur(blur))
        return np.asarray(up, dtype=np.float32) / 255

    y, x = np.mgrid[0:height, 0:width]
    x = x/(width-1)
    y = y/(height-1)
    edge = np.clip((np.abs(x-.5)-.16)/.32, 0, 1)
    edge *= edge * (3-2*edge)
    # A matte glass 'quiet zone' keeps motion off the instrument face and footer.
    shoulder = np.clip((.88-y)/.17, 0, 1) * (.68 + .32*np.sin(np.pi*y))
    surface = np.asarray(chopped.filter(ImageFilter.GaussianBlur(.57)), np.float32)/255
    flake = surface * (.33 + .94*field(48,20,2))
    alpha = np.clip((.045 + .86*flake + .075*field(18,8,8)) * edge * shoulder, 0, .73)
    finish = Image.new("RGBA", (width,height), "white")
    finish.putalpha(Image.fromarray(np.rint(255*alpha).astype(np.uint8)))
    destination = Path(__file__).resolve().parents[1] / "Assets/R1/Resources/R1/Studio/forged-carbon.png"
    finish.save(destination, optimize=True)


if __name__ == "__main__":
    bake()
