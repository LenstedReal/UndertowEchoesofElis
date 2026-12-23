#!/usr/bin/env python3
"""Generates the three framed oil paintings (albedo + canvas-weave normal map, Unity green-up), 2048x2048.
paint_storm (stormy seascape), paint_galleon (galleon under sail), paint_portrait (faded portrait).
Oil look: short brush strokes, craquelure, yellowed varnish, dark vignette.
Usage: python3 Tools/paintings.py  -> Assets/_Project/Resources/Undertow/Textures/paint_*_{a,n}.jpg"""
import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

N = 2048
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Resources", "Undertow", "Textures")
Y, X = (np.mgrid[0:N, 0:N].astype(np.float32) + 0.5) / N


def noise(rng, cells):
    a = rng.random((cells, cells)).astype(np.float32)
    return np.asarray(Image.fromarray(a).resize((N, N), Image.BICUBIC), dtype=np.float32)


def fbm(rng, base=4, octaves=5):
    s = np.zeros((N, N), np.float32)
    amp, tot, c = 1.0, 0.0, base
    for _ in range(octaves):
        s += amp * noise(rng, c)
        tot += amp
        amp *= 0.5
        c *= 2
    return s / tot


def _box(a, r, ax):
    pad = [(0, 0)] * a.ndim
    pad[ax] = (r + 1, r)
    c = np.cumsum(np.pad(a, pad, mode="edge"), axis=ax, dtype=np.float64)
    n = a.shape[ax]
    return ((np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis=ax) - np.take(c, np.arange(n), axis=ax)) / (2 * r + 1)).astype(np.float32)


def blur(a, sigma):
    """Gaussian-like blur (three box passes), works on 2D and HxWx3 float arrays."""
    r = max(1, int(round((math.sqrt(4 * sigma * sigma + 1) - 1) * 0.5)))
    out = np.asarray(a, np.float32)
    for _ in range(3):
        out = _box(_box(out, r, 0), r, 1)
    return out


def col(*c):
    return np.array(c, np.float32)


def lerp(a, b, t):
    t = np.asarray(t, np.float32)
    if t.ndim == 2:
        t = t[..., None]
    return a * (1 - t) + b * t


def strokes(base, rng, count, lmin, lmax, wmin, wmax, angle, jitter=0.035):
    """Short oil strokes sampled from the base picture; also returns an impasto height layer."""
    base = np.clip(base, 0, 1)
    im = Image.fromarray((base * 255).astype(np.uint8))
    hm = Image.new("L", (N, N), 128)
    dc, dh = ImageDraw.Draw(im), ImageDraw.Draw(hm)
    xs = rng.integers(0, N, count)
    ys = rng.integers(0, N, count)
    ls = rng.uniform(lmin, lmax, count)
    ws = rng.integers(wmin, wmax + 1, count)
    js = rng.normal(0, jitter, (count, 1)) + rng.normal(0, jitter * 0.4, (count, 3))
    cs = np.clip((base[ys, xs] + js) * 255, 0, 255).astype(np.int32)
    hs = rng.integers(70, 200, count)
    an = angle[ys, xs] + rng.normal(0, 0.18, count)
    for i in range(count):
        x, y, a, l = float(xs[i]), float(ys[i]), float(an[i]), float(ls[i]) * 0.5
        dx, dy = math.cos(a) * l, math.sin(a) * l
        seg = [(x - dx, y - dy), (x + dx, y + dy)]
        dc.line(seg, fill=(int(cs[i, 0]), int(cs[i, 1]), int(cs[i, 2])), width=int(ws[i]))
        dh.line(seg, fill=int(hs[i]), width=int(ws[i]))
    return np.asarray(im, np.float32) / 255.0, np.asarray(hm, np.float32) / 255.0


def craquelure(rng):
    c = np.zeros((N, N), np.float32)
    for cells, w, k in ((9, 0.03, 0.9), (22, 0.05, 0.5)):
        n = fbm(rng, cells, 3)
        n = (n - n.mean()) / (n.std() + 1e-6)
        c = np.maximum(c, k * np.exp(-(n / w) ** 2))
    mask = np.clip(fbm(rng, 3, 3) * 2.2 - 0.6, 0, 1)
    return c * (0.35 + 0.65 * mask)


def finish(name, base, rng, count, lmin, lmax, wmin, wmax, angle, fade=0.0):
    paint, imp = strokes(base, rng, count*3, lmin, lmax*1.3, wmin, wmax+2, angle)
    paint = paint * 0.82 + blur(base, 1.2) * 0.18
    cr = craquelure(rng)
    # yellowed varnish, uneven and darker where grime gathered
    grime = fbm(rng, 3, 4)
    paint = paint * col(1.0, 0.96, 0.87) + col(0.035, 0.025, 0.0)
    paint *= (0.82 + 0.3 * grime)[..., None]
    if fade > 0:
        lum = paint.mean(axis=2, keepdims=True)
        paint = lerp(paint, lum * col(1.05, 0.95, 0.75) * 0.8 + 0.12, fade * np.clip(fbm(rng, 2, 4) * 1.6 - 0.25, 0.25, 1))
    paint *= (1.0 - 0.42 * cr)[..., None]
    r = np.sqrt((X - 0.5) ** 2 + (Y - 0.5) ** 2) / 0.7071
    paint *= (1.0 - 0.56 * np.clip(r, 0, 1) ** 2.0)[..., None]
    a = Image.fromarray((np.clip(paint, 0, 1) * 255).astype(np.uint8))
    a.save(os.path.join(OUT, name + "_a.jpg"), quality=94)
    # canvas weave (plain weave) + brush impasto - cracks, to a green-up normal map
    p = 5.0
    px, py = X * N, Y * N
    tx, ty = np.abs(np.sin(np.pi * px / p)), np.abs(np.sin(np.pi * py / p))
    chk = ((np.floor(px / p) + np.floor(py / p)) % 2) == 0
    weave = np.where(chk, tx, ty)
    h = 0.25 * weave + 0.8 * blur(imp, 1.0) - 0.9 * cr
    gy, gx = np.gradient(h)
    s = 2.2
    nx, ny, nz = -gx * s, gy * s, np.ones_like(h)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nrm = np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5
    Image.fromarray((np.clip(nrm, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name + "_n.jpg"), quality=92)
    print("wrote", name)


def storm():
    rng = np.random.default_rng(11)
    hz = 0.57
    clouds = fbm(rng, 3, 6)
    swirl = fbm(rng, 2, 4)
    t = np.clip(Y / hz, 0, 1)
    sky = lerp(col(0.09, 0.11, 0.12), col(0.40, 0.42, 0.36), t)
    c = np.clip((clouds - 0.38) * 2.4, 0, 1)
    light = np.exp(-(((X - 0.68) / 0.17) ** 2 + ((Y - 0.28) / 0.11) ** 2))
    sky = sky * (0.5 + 0.9 * c)[..., None] + (light * (0.35 + c))[..., None] * col(0.55, 0.5, 0.34)
    d = np.clip((Y - hz) / (1 - hz), 0, 1)
    wn = fbm(rng, 4, 5)
    w = np.sin(2 * np.pi * (X * (2.5 + 5 * d) + wn * 2.2 + d * 7))
    sea = lerp(col(0.18, 0.23, 0.2), col(0.05, 0.08, 0.07), d)
    sea = sea * (0.8 + 0.35 * w)[..., None]
    foam = np.clip((w - 0.7) * 4, 0, 1) * np.clip(fbm(rng, 8, 3) * 2 - 0.7, 0, 1)
    sea = lerp(sea, col(0.72, 0.74, 0.66), foam * 0.9)
    glint = np.exp(-((X - 0.68) / 0.1) ** 2) * (1 - d) ** 2 * np.clip(w, 0, 1)
    sea = sea + glint[..., None] * col(0.4, 0.38, 0.28)
    # A distant Cornish coast, a warning light and the broken reflection in the swell.
    shore = hz - .1 * np.clip((.45-X)/.35,0,1) * (.7 + 1.3*fbm(rng,17,4))
    sky = np.where((Y>shore)[...,None],col(.044,.06,.076),sky)
    beacon = (abs(X-.216)<(.006+(Y-.34)*.026)) & (Y>.34) & (Y<shore+.02)
    sky = np.where(beacon[...,None],col(.31,.32,.31),sky)
    beam = np.exp(-((Y-.342-.05*(X-.216))/(.005+.046*abs(X-.216)))**2)
    sky += (beam * (X>.216) * np.exp(-abs(X-.216)*6))[...,None]*col(.9,.74,.49)
    sky += np.exp(-((X-.216)**2+(Y-.342)**2)/.00022)[...,None]*col(.94,.82,.52)
    sea += (np.exp(-((X-.216)/(.022+.09*d))**2)*foam*(1-d))[...,None]*col(.72,.54,.28)
    img = np.where((Y < hz)[..., None], sky, sea)
    img = blur(img, 1.5)
    ang = np.where(Y < hz, (swirl - 0.5) * 5.0, (wn - 0.5) * 0.8 - 0.15)
    finish("paint_storm", img, rng, 52000, 10, 30, 3, 7, ang)


def galleon():
    rng = np.random.default_rng(23)
    hz = 0.66
    clouds = fbm(rng, 3, 6)
    t = np.clip(Y / hz, 0, 1)
    sky = lerp(col(0.25, 0.24, 0.2), col(0.72, 0.58, 0.36), t ** 1.4)
    sky = sky * (0.75 + 0.45 * clouds)[..., None]
    d = np.clip((Y - hz) / (1 - hz), 0, 1)
    wn = fbm(rng, 5, 4)
    w = np.sin(2 * np.pi * (X * (3 + 6 * d) + wn * 2 + d * 9))
    sea = lerp(col(0.3, 0.3, 0.24), col(0.07, 0.1, 0.09), d) * (0.85 + 0.25 * w)[..., None]
    img = np.where((Y < hz)[..., None], sky, sea)
    im = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8))
    dr = ImageDraw.Draw(im)

    def P(*pts):
        return [(x * N, y * N) for x, y in pts]
    dark, wood, band, sail, sailsh = (34, 22, 14), (58, 38, 22), (120, 88, 40), (214, 198, 158), (160, 146, 112)
    masts = [(0.37, 0.16), (0.51, 0.1), (0.64, 0.2)]
    for mx, top in masts:   # rigging behind the sails
        dr.line(P((mx, top), (0.2, 0.6)), fill=dark, width=2)
        dr.line(P((mx, top), (0.79, 0.56)), fill=dark, width=2)
    dr.line(P((0.22, 0.6), (0.07, 0.5)), fill=dark, width=7)          # bowsprit
    dr.polygon(P((0.09, 0.51), (0.36, 0.2), (0.33, 0.56)), fill=sailsh)  # jib
    for mx, top in masts:
        dr.line(P((mx, top - 0.02), (mx, 0.62)), fill=dark, width=8)
        hgt = (0.58 - top) / 3.0
        for k in range(3):
            y0 = top + k * hgt + 0.01
            y1 = y0 + hgt - 0.015
            hw0 = 0.06 + 0.025 * k
            hw1 = hw0 + 0.02
            dr.polygon(P((mx - hw0, y0), (mx + hw0, y0), (mx + hw1 + 0.012, y1), (mx - hw1 + 0.012, y1)), fill=sail)
            dr.polygon(P((mx + hw0 * 0.3, y0), (mx + hw0, y0), (mx + hw1 + 0.012, y1), (mx + hw1 * 0.25, y1)), fill=sailsh)
            dr.line(P((mx - hw0 - 0.01, y0), (mx + hw0 + 0.01, y0)), fill=dark, width=4)
        dr.polygon(P((mx, top - 0.02), (mx + 0.05, top - 0.01), (mx, top)), fill=(150, 40, 30))
    dr.polygon(P((0.2, 0.6), (0.69, 0.585), (0.7, 0.525), (0.81, 0.52), (0.79, 0.6), (0.74, 0.7), (0.29, 0.705)), fill=wood)
    dr.polygon(P((0.21, 0.615), (0.78, 0.6), (0.775, 0.625), (0.23, 0.64)), fill=band)
    for k in range(9):
        gx = 0.3 + k * 0.052
        dr.rectangle(P((gx, 0.622), (gx + 0.016, 0.634)), fill=(20, 14, 10))
    dr.polygon(P((0.27, 0.69), (0.75, 0.69), (0.74, 0.705), (0.29, 0.712)), fill=dark)
    img = np.asarray(im, np.float32) / 255.0
    # wake and reflection under the hull
    refl = np.exp(-((X - 0.5) / 0.22) ** 2) * np.clip((Y - 0.705) * 25, 0, 1) * np.exp(-(Y - 0.705) * 14)
    img = img * (1 - 0.5 * refl)[..., None]
    foam = np.clip((w - 0.75) * 4, 0, 1) * (Y > 0.7) * np.exp(-((X - 0.3) / 0.12) ** 2) * np.exp(-(Y - 0.7) * 10)
    img = lerp(img, col(0.75, 0.74, 0.66), foam * 0.8)
    img = blur(img, 0.8)
    ang = np.where(Y < hz, (clouds - 0.5) * 2.0, (wn - 0.5) * 0.6)
    ship = (np.abs(X - 0.45) < 0.38) & (Y > 0.08) & (Y < 0.72)
    ang = np.where(ship, np.pi * 0.5 + (wn - 0.5) * 0.4, ang)
    finish("paint_galleon", img, rng, 70000, 6, 16, 2, 5, ang)


def portrait():
    rng = np.random.default_rng(37)
    glow = np.exp(-(((X - 0.5) / 0.32) ** 2 + ((Y - 0.38) / 0.3) ** 2))
    img = lerp(col(0.07, 0.05, 0.035), col(0.3, 0.22, 0.13), glow)
    img = img * (0.8 + 0.35 * fbm(rng, 3, 5))[..., None]
    im = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8))
    dr = ImageDraw.Draw(im)

    def B(x0, y0, x1, y1):
        return [x0 * N, y0 * N, x1 * N, y1 * N]
    dr.ellipse(B(0.1, 0.68, 0.9, 1.4), fill=(20, 17, 17))                # coat
    dr.rectangle(B(0.44, 0.54, 0.56, 0.7), fill=(140, 105, 80))           # neck
    dr.polygon([(0.41 * N, 0.68 * N), (0.59 * N, 0.68 * N), (0.5 * N, 0.86 * N)], fill=(190, 178, 150))  # cravat
    dr.ellipse(B(0.33, 0.17, 0.67, 0.47), fill=(30, 20, 13))              # hair
    dr.ellipse(B(0.37, 0.25, 0.63, 0.6), fill=(196, 158, 122))            # face
    dr.polygon([(0.33 * N, 0.3 * N), (0.38 * N, 0.27 * N), (0.37 * N, 0.55 * N), (0.34 * N, 0.5 * N)], fill=(30, 20, 13))
    dr.polygon([(0.67 * N, 0.3 * N), (0.62 * N, 0.27 * N), (0.63 * N, 0.55 * N), (0.66 * N, 0.5 * N)], fill=(30, 20, 13))
    for ex in (0.445, 0.555):
        dr.ellipse(B(ex - 0.022, 0.392, ex + 0.022, 0.41), fill=(40, 28, 22))
        dr.line([((ex - 0.03) * N, 0.372 * N), ((ex + 0.03) * N, 0.368 * N)], fill=(60, 40, 28), width=6)
    dr.line([(0.5 * N, 0.41 * N), (0.49 * N, 0.48 * N), (0.51 * N, 0.485 * N)], fill=(140, 100, 76), width=6)
    dr.line([(0.465 * N, 0.525 * N), (0.535 * N, 0.522 * N)], fill=(110, 64, 52), width=6)
    img = np.asarray(im, np.float32) / 255.0
    # Brow, catchlight and uneven illumination across the recessed eye sockets.
    for ex in (.445,.555):
        socket=np.exp(-((X-ex)/.038)**2-((Y-.402)/.029)**2)
        img *= 1-.37*socket[...,None]
        img += np.exp(-((X-ex+.005)/.0037)**2-((Y-.398)/.0032)**2)[...,None]*col(.78,.67,.54)
    img *= (1-.32*np.exp(-((X-.567)/.071)**2-((Y-.51)/.135)**2))[...,None]
    img = blur(img, 3.0)
    # light from the upper left, the right side of the face sinks into shadow
    shade = np.clip(1.15 - 0.9 * (X - 0.38), 0.55, 1.15)
    img = img * shade[..., None]
    ang = np.where((np.abs(X - 0.5) < 0.15) & (Y > 0.2) & (Y < 0.62), np.pi * 0.5 + (X - 0.5) * 3.0, 0.6 + (fbm(rng, 2, 3) - 0.5) * 2.5)
    finish("paint_portrait", img, rng, 60000, 7, 20, 2, 6, ang, fade=0.55)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    storm()
    galleon()
    portrait()
