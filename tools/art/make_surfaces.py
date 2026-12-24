"""Paints the surface patterns (planks, grass, leaves, rock, thatch, cloth) that every model shares.
Each picture is 1024 x 1024, repeats without a seam, and is stacked below the one before.
Red, green and blue multiply the model's own colour (128 = no change). Alpha says how shiny the spot is.
Needs numpy and Pillow. Run: python3 tools/art/make_surfaces.py"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

N, BIG = 1024, 2048
K = N // 512   # sizes below were first drawn for 512
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Game/Resources/Art/surfaces.png")
rng = np.random.default_rng(11)


def noise(cells, n=N, cells_y=None):
    """Smooth random hills from 0 to 1 that repeat at the edges."""
    cy = cells_y or cells; g = rng.random((cy, cells)); y = np.arange(n) * cy / n; x = np.arange(n) * cells / n
    yi, xi = y.astype(int), x.astype(int); fy, fx = y - yi, x - xi; fy = (fy * fy * (3 - 2 * fy))[:, None]; fx = (fx * fx * (3 - 2 * fx))[None]
    a = g[yi][:, xi]; b = g[yi][:, (xi + 1) % cells]; c = g[(yi + 1) % cy][:, xi]; d = g[(yi + 1) % cy][:, (xi + 1) % cells]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy
def fbm(cells, octaves=4, cells_y=None): return sum(noise(cells << o, cells_y=(cells_y << o) if cells_y else None) * .5 ** o for o in range(octaves)) / (2 - .5 ** (octaves - 1))


def pack(light, gloss, tint=(0, 0, 0)):
    """light: 1 = unchanged. tint shifts red, green, blue where light differs from 1."""
    rgb = np.stack([light + (light - 1) * t for t in tint], 2); out = np.dstack([rgb * 128, np.broadcast_to(np.asarray(gloss, float), (N, N)) * 255]); return np.clip(out, 0, 255).astype(np.uint8)


def stamps(count, draw, base=128, blur=.6):
    """Draws many shapes on a grey picture, repeating the ones that cross an edge."""
    im = Image.new("L", (BIG, BIG), base); d = ImageDraw.Draw(im)
    for i in range(count):
        x, y = rng.random(2) * BIG; shapes = draw(i / count)
        for ox in (-BIG, 0, BIG):
            for oy in (-BIG, 0, BIG):
                if -280 < x + ox < BIG + 280 and -280 < y + oy < BIG + 280:
                    for pts, c in shapes: d.polygon([(x + ox + px * K, y + oy + py * K) for px, py in pts], fill=int(c))
    im = Image.fromarray(np.tile(np.asarray(im.resize((N, N), Image.LANCZOS)), (3, 3))).filter(ImageFilter.GaussianBlur(blur)); return np.asarray(im).astype(float)[N:2*N, N:2*N] / 128


def paint(): return pack(1 + (fbm(4) - .5) * .10 + (noise(128) - .5) * .03, .38 + (fbm(6) - .5) * .2)


def planks():
    """Four boards across the track, two metres in all."""
    light = np.ones((N, N)); gloss = np.full((N, N), .34); h = N // 4; y = np.arange(h)[:, None]
    for k in range(4):
        grain = fbm(3, 5, 48)[:h]; wave = np.sin((y / h * 7 + fbm(2, 3, 4)[:h] * 9) * 2 * np.pi) * .5 + .5
        b = 1 + (rng.random() - .5) * .16 + (grain - .5) * .34 - wave ** 6 * .10
        edge = np.minimum(y, h - 1 - y) / K; Y = y / K; H = h / K; b = b * np.where(edge < 3, .42, np.where(edge < 6, .74, 1)); b = np.where((Y >= 6) & (Y < 10), b * 1.18, b); b = np.where((Y > H - 14) & (Y < H - 6), b * .9, b)
        b = b + (fbm(6, 3, 300)[:h] - .5) * .16 - (noise(5, cells_y=170)[:h] > .93) * .10   # fine fibres and a few dark pores
        light[k*h:(k+1)*h] = b; gloss[k*h:(k+1)*h] = np.where(edge < 6, .05, .30 + (grain - .5) * .5)
    return pack(light, np.clip(gloss, 0, 1), (.0, .12, .25))


def grass():
    def blade(t):
        a = rng.normal(0, .42); L = rng.uniform(34, 82); w = rng.uniform(4, 8); tip = (np.sin(a) * L, -np.cos(a) * L); c = 92 + 62 * t + rng.normal(0, 13); return [([(-w, 0), tip, (w, 0)], c), ([(0, 0), tip, (w, 0)], c - 13)]
    g = stamps(5200, blade, 100); return pack(g * (1 + (fbm(3) - .5) * .22), .04, (.05, -.05, .15))


def leaves():
    def leaf(t):
        a = rng.uniform(0, 6.28); L = rng.uniform(34, 58); w = L * .36; c, s = np.cos(a), np.sin(a); v = 70 + 80 * t + rng.normal(0, 10); q = lambda x, y: (x * c - y * s, x * s + y * c)
        return [([q(-L/2, 0), q(-L*.1, -w), q(L/2, 0), q(-L*.1, w)], v), ([q(-L/2, 0), q(-L*.1, w), q(L/2, 0)], v * .88)]
    return pack(stamps(2600, leaf, 62), .12, (.05, -.05, .1))


def rock():
    f = fbm(4, 6); cr = np.abs(fbm(3, 4) - .5); small = fbm(24, 5); return pack(1 + (f - .5) * .55 + (small - .5) * .42 - np.exp(-cr * 70) * .28, .06, (0, .05, .1))
def thatch():
    def straw(t): L = rng.uniform(90, 135); a = rng.normal(0, .09); w = rng.uniform(3, 6); c = 78 + 75 * t + rng.normal(0, 12); return [([(-w, 0), (np.sin(a)*L - w, -L), (np.sin(a)*L + w, -L), (w, 0)], c)]
    return pack(stamps(3600, straw, 90), .05, (0, .05, .2))
def cloth():
    """A woven pattern of diamonds and steps."""
    y, x = np.mgrid[0:N, 0:N] / (N / 4); d = np.abs(x % 1 - .5) + np.abs(y % 1 - .5); s = 1 / (1 + np.exp(-np.sin(d * 8 * np.pi) * 9)); ring = 1 - s   # soft steps between the bands
    u, v = x * 48, y * 48; over = (np.floor(u) + np.floor(v)) % 2; weave = np.where(over > 0, np.sin(u % 1 * np.pi), np.sin(v % 1 * np.pi)) * .20 - .13   # threads that go over and under
    return pack(.84 + .28 * ring + weave + (fbm(4) - .5) * .08, .05)
def metal(): return pack(1 + (fbm(2, 5, 64) - .5) * .10, .95)


if __name__ == "__main__":
    all_ = np.vstack([f() for f in (paint, planks, grass, leaves, rock, thatch, cloth, metal)]); Image.fromarray(all_, "RGBA").save(OUT); print(all_.shape, os.path.getsize(OUT) // 1024, "KB")
