#!/usr/bin/env python3
"""Undertow 0.6.0: 2048 x 2048 tileable textures (albedo _a + tangent normal _n, Unity/OpenGL green-up).
Ship materials are generated from scratch (planked wood with grain, seams and nails; canvas sail with panel
seams; twisted rope; woven cloth; rusted iron; brass). The rest are the existing maps enlarged with added
fine detail. Deterministic (fixed seeds)."""
import numpy as np, os, sys
from PIL import Image, ImageFilter, ImageFile
ImageFile.MAXBLOCK = 2 ** 26
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', '_Project', 'Resources', 'Undertow', 'Textures') + os.sep
N = 2048
rng = np.random.default_rng(2317)

def noise(cells, seed, size=N):
    """Tileable smooth value noise in 0..1 (cells x cells lattice)."""
    r = np.random.default_rng(seed).random((cells, cells)).astype(np.float32)
    big = np.tile(r, (3, 3))
    im = Image.fromarray(big).resize((size * 3, size * 3), Image.BICUBIC)
    a = np.asarray(im, dtype=np.float32)[size:2 * size, size:2 * size]
    return (a - a.min()) / max(1e-6, a.max() - a.min())

def fbm(base, octaves, seed, size=N, gain=0.5):
    s = np.zeros((size, size), np.float32); amp = 1.0; tot = 0
    for o in range(octaves):
        s += amp * noise(base * 2 ** o, seed + o * 31, size); tot += amp; amp *= gain
    return s / tot

def stretch_noise(cx, cy, seed):
    """Tileable noise with different cell counts along x and y (for grain)."""
    r = np.random.default_rng(seed).random((cy, cx)).astype(np.float32)
    big = np.tile(r, (3, 3))
    im = Image.fromarray(big).resize((N * 3, N * 3), Image.BICUBIC)
    a = np.asarray(im, dtype=np.float32)[N:2 * N, N:2 * N]
    return (a - a.min()) / max(1e-6, a.max() - a.min())

def normal_from_height(h, strength):
    """Tangent-space normal, Unity convention (+Y green up; image rows go down, v goes up)."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5
    nx = -dx * strength; ny = dy * strength; nz = np.ones_like(h)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    n = np.stack([nx / l, ny / l, nz / l], -1)
    return ((n * 0.5 + 0.5) * 255).clip(0, 255).astype(np.uint8)

def save(name, rgb, h, strength):
    rgb = (np.clip(rgb, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(rgb, 'RGB').save(OUT + name + '_a.jpg', quality=94, optimize=True, subsampling=0)
    Image.fromarray(normal_from_height(h, strength), 'RGB').save(OUT + name + '_n.jpg', quality=95, optimize=True, subsampling=0)
    print(name, 'ok')

def wood_grain(seed, along_x=True, rings=14.0):
    """Long-fibred grain with soft growth rings, varying along the board."""
    if along_x:
        fib = stretch_noise(6, 240, seed)          # long fibres along x
        warp = stretch_noise(4, 24, seed + 1)
    else:
        fib = stretch_noise(240, 6, seed).T.T
        warp = stretch_noise(24, 4, seed + 1)
    y = np.linspace(0, 1, N, endpoint=False, dtype=np.float32)
    coord = (y[:, None] if along_x else y[None, :]) * np.ones((N, N), np.float32)
    ring = 0.5 + 0.5 * np.sin((coord * rings + warp * 2.2) * 2 * np.pi)
    ring = ring ** 3
    return 0.55 * fib + 0.45 * ring

def planks(name, base, boards, seed, vertical=False, weather=0.5, nails=True, dark_seams=0.55, strength=9.0):
    r = np.random.default_rng(seed)
    grain = wood_grain(seed + 3, along_x=not vertical)
    big = fbm(4, 5, seed + 7)
    grime = fbm(6, 5, seed + 11)
    rgb = np.zeros((N, N, 3), np.float32); h = np.zeros((N, N), np.float32)
    bw = N // boards
    for b in range(boards):
        lo, hi = b * bw, (b + 1) * bw
        tone = 0.82 + 0.3 * r.random()
        hue = np.array(base, np.float32) * tone * (1 + (r.random(3).astype(np.float32) - 0.5) * 0.025)
        # board ends: one or two butt joints per board, staggered
        joints = sorted(int(r.random() * N) for _ in range(1 if r.random() < 0.6 else 2))
        seg_id = np.zeros(N, np.int32)
        for j in joints: seg_id[j:] += 1
        seg_tone = 0.9 + 0.2 * np.random.default_rng(seed + b).random(8).astype(np.float32)
        sl = (slice(lo, hi), slice(None)) if not vertical else (slice(None), slice(lo, hi))
        g = grain[sl]
        st = seg_tone[seg_id][None, :] if not vertical else seg_tone[seg_id][:, None]
        val = (0.72 + 0.38 * g) * st
        rgb[sl] = hue[None, None, :] * val[..., None]
        h[sl] = 0.6 + 0.25 * g
        # joints: dark lines across the board
        for j in joints:
            if not vertical:
                rgb[lo:hi, max(0, j - 3):j + 3] *= dark_seams; h[lo:hi, max(0, j - 3):j + 3] = 0.15
            else:
                rgb[max(0, j - 3):j + 3, lo:hi] *= dark_seams; h[max(0, j - 3):j + 3, lo:hi] = 0.15
            if nails:
                for k in (0.28, 0.72):
                    c = lo + int(bw * k)
                    for jj in (j - 22, j + 22):
                        yy, xx = (c, jj % N) if not vertical else (jj % N, c)
                        Y, X = np.ogrid[-9:10, -9:10]
                        m = (X * X + Y * Y) <= 70
                        ys, xs = (np.arange(yy - 9, yy + 10) % N)[:, None], (np.arange(xx - 9, xx + 10) % N)[None, :]
                        rgb[ys, xs] = np.where(m[..., None], rgb[ys, xs] * 0.35 + np.array([0.09, 0.07, 0.06]) * 0.65, rgb[ys, xs])
                        h[ys, xs] = np.where(m, 0.45, h[ys, xs])
        # seam between boards
        if not vertical:
            rgb[lo:lo + 5] *= dark_seams; h[lo:lo + 5] = 0.05
            rgb[lo + 5:lo + 9] *= 0.85; h[lo + 5:lo + 9] *= 0.8
        else:
            rgb[:, lo:lo + 5] *= dark_seams; h[:, lo:lo + 5] = 0.05
            rgb[:, lo + 5:lo + 9] *= 0.85; h[:, lo + 5:lo + 9] *= 0.8
    # weathering: salt-grey bleaching and dark damp grime, fine scratches
    bleach = np.clip((big - 0.55) * 3, 0, 1)[..., None] * weather
    rgb = rgb * (1 - bleach * 0.35) + bleach * 0.35 * np.array([0.52, 0.5, 0.46])
    damp = np.clip((grime - 0.5) * 2.5, 0, 1)[..., None] * weather
    rgb *= 1 - damp * 0.35
    rgb *= (0.94 + 0.12 * fbm(64, 3, seed + 19))[..., None]
    save(name, rgb, h, strength)

def sail():
    weave = 0.5 + 0.25 * np.sin(np.arange(N)[None, :] * np.pi / 2.0) + 0.25 * np.sin(np.arange(N)[:, None] * np.pi / 2.0)
    fib = fbm(128, 3, 401)
    base = np.array([0.80, 0.76, 0.66], np.float32)
    rgb = base[None, None, :] * (0.88 + 0.08 * weave + 0.06 * fib)[..., None]
    h = 0.5 + 0.12 * weave + 0.1 * fib
    # vertical cloth panels with doubled stitch lines
    panels = 6; pw = N // panels
    for p in range(panels):
        x = p * pw
        rgb[:, x:x + 10] *= 0.86; h[:, x:x + 10] += 0.18
        for sx in (x + 2, x + 8):
            stitch = (np.arange(N) // 6) % 2 == 0
            rgb[stitch, sx] *= 0.7
        tone = 0.95 + 0.08 * np.random.default_rng(500 + p).random()
        rgb[:, x + 10:x + pw] *= tone
    # weather: water stains (tide lines), mildew speckle, soot near the top
    st = fbm(5, 5, 411); stain = np.clip((st - 0.55) * 4, 0, 1)
    edge = np.clip(np.abs(np.gradient(stain)[0]) * 40, 0, 1)
    rgb *= (1 - 0.25 * stain)[..., None]
    rgb *= (1 - 0.35 * edge)[..., None]
    mil = fbm(200, 2, 421); spots = (mil > 0.8).astype(np.float32)
    rgb = rgb * (1 - 0.5 * spots[..., None]) + spots[..., None] * 0.5 * np.array([0.25, 0.27, 0.2])
    wrinkle = fbm(3, 4, 431)
    h += 0.6 * wrinkle
    rgb *= (0.92 + 0.12 * wrinkle)[..., None]
    save('sail', rgb, h, 6.0)

def rope():
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
    strands = 3; period = N / 8.0
    t = (xx + yy) / period                        # diagonal twist
    s = (t * strands) % 1.0
    prof = np.sin(s * np.pi)                      # each strand a rounded ridge
    fib = stretch_noise(400, 12, 451)
    fibers = 0.5 + 0.5 * np.sin(((xx - yy) / 9.0 + fib * 6.0))
    h = prof * 0.8 + fibers * 0.15
    base = np.array([0.62, 0.52, 0.36], np.float32)
    shade = 0.45 + 0.55 * prof
    rgb = base[None, None, :] * (shade * (0.85 + 0.15 * fibers))[..., None]
    dirt = fbm(8, 4, 461)
    rgb *= (0.85 + 0.25 * dirt)[..., None]
    save('rope', rgb, h, 14.0)

def cloth():
    x = np.arange(N)
    warp = (np.sin(x[None, :] * np.pi / 3.0) * 0.5 + 0.5)
    weft = (np.sin(x[:, None] * np.pi / 3.0) * 0.5 + 0.5)
    check = ((x[None, :] // 6 + x[:, None] // 6) % 2).astype(np.float32)
    weave = np.where(check > 0, warp, weft)
    fib = fbm(160, 3, 471)
    base = np.array([0.74, 0.7, 0.63], np.float32)
    rgb = base[None, None, :] * (0.8 + 0.16 * weave + 0.08 * fib)[..., None]
    folds = fbm(3, 4, 481)
    rgb *= (0.88 + 0.16 * folds)[..., None]
    dirt = np.clip((fbm(6, 5, 491) - 0.55) * 3, 0, 1)
    rgb *= (1 - 0.25 * dirt)[..., None]
    save('cloth', rgb, weave * 0.6 + folds * 0.5, 7.0)

def iron():
    base = np.array([0.36, 0.35, 0.34], np.float32)
    f = fbm(8, 6, 501)
    rust = np.clip((fbm(5, 6, 511) - 0.48) * 3.2, 0, 1)
    pits = (fbm(220, 2, 521) > 0.78).astype(np.float32)
    rgb = base[None, None, :] * (0.8 + 0.3 * f)[..., None]
    rc = np.array([0.42, 0.2, 0.09], np.float32) * (0.7 + 0.5 * fbm(40, 3, 531))[..., None]
    rgb = rgb * (1 - rust[..., None]) + rc * rust[..., None]
    rgb *= (1 - 0.4 * pits)[..., None]
    streak = stretch_noise(160, 6, 541)
    rgb *= (0.92 + 0.12 * streak)[..., None]
    h = 0.5 + 0.3 * rust + 0.1 * f - 0.3 * pits
    save('iron', rgb, h, 6.0)

def brass():
    base = np.array([0.78, 0.6, 0.34], np.float32)
    f = fbm(10, 5, 751)
    verd = np.clip((fbm(6, 6, 761) - 0.6) * 3.5, 0, 1)
    scratches = np.clip((stretch_noise(600, 3, 771) - 0.92) * 12, 0, 1)
    rgb = base[None, None, :] * (0.78 + 0.3 * f)[..., None]
    rgb = rgb * (1 - verd[..., None] * 0.85) + verd[..., None] * 0.85 * np.array([0.27, 0.45, 0.38])
    rgb = rgb * (1 - scratches[..., None] * 0.25) + scratches[..., None] * 0.25 * np.array([0.95, 0.8, 0.55])
    save('brass', rgb, 0.5 + 0.22 * verd - 0.1 * scratches + 0.1 * f, 4.0)

def enlarge(name, detail=0.06, strength=5.0):
    """Existing map at 2048 with fine detail added; normal rebuilt from the enlarged map's luminance + old normal."""
    a = Image.open(OUT + name + '_a.jpg').convert('RGB')
    if a.size == (N, N):
        print(name, 'already 2048'); return
    a = np.asarray(a.resize((N, N), Image.LANCZOS), np.float32) / 255.0
    fine = fbm(256, 2, hash(name) % 1000)
    a *= (1 - detail + 2 * detail * fine)[..., None]
    lum = a.mean(-1)
    lum = np.asarray(Image.fromarray((lum * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255.0
    h = lum + 0.15 * fine
    n_old = None
    if os.path.exists(OUT + name + '_n.jpg'):
        n_old = np.asarray(Image.open(OUT + name + '_n.jpg').convert('RGB').resize((N, N), Image.LANCZOS), np.float32) / 255.0 * 2 - 1
    n_new = normal_from_height(h, strength).astype(np.float32) / 255.0 * 2 - 1
    n = n_new if n_old is None else n_old * 0.6 + n_new * 0.4
    n /= np.linalg.norm(n, axis=-1, keepdims=True) + 1e-6
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGB').save(OUT + name + '_a.jpg', quality=94, optimize=True, subsampling=0)
    Image.fromarray(((n * 0.5 + 0.5) * 255).clip(0, 255).astype(np.uint8), 'RGB').save(OUT + name + '_n.jpg', quality=95, optimize=True, subsampling=0)
    print(name, 'enlarged')

if __name__ == '__main__':
    which = sys.argv[1:] or ['all']
    jobs = {
        'wood_hull': lambda: planks('wood_hull', (0.5, 0.42, 0.33), 9, 11, weather=0.85),
        'wood_planks': lambda: planks('wood_planks', (0.6, 0.47, 0.32), 8, 23, weather=0.55),
        'wood_dark': lambda: planks('wood_dark', (0.42, 0.29, 0.2), 7, 37, vertical=True, weather=0.35, nails=False),
        'wood_raw': lambda: planks('wood_raw', (0.6, 0.48, 0.34), 2, 41, weather=0.3, nails=False, dark_seams=0.8, strength=7.0),
        'sail': sail, 'rope': rope, 'cloth': cloth, 'iron': iron, 'brass': brass,
    }
    for n in ['plaster', 'cobble', 'stone_blocks', 'temple_floor', 'temple_stone', 'roof_tiles', 'sand', 'water', 'paper', 'parchment']:
        jobs[n] = (lambda n=n: enlarge(n, detail=0.03 if n in ('water', 'paper', 'parchment') else 0.06))
    for k, f in jobs.items():
        if 'all' in which or k in which: f()
