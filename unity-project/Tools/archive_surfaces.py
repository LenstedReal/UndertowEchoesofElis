"""Procedural microgeometry for maritime records. Keeps the original inscriptions legible.
Generate independent tangent normals and packed HDRP masks with fixed seeds.
"""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

out = Path(__file__).resolve().parents[1] / 'Assets/_Project/Resources/Undertow/Textures'

def bake(name, kind, w, h, seed):
    rng = np.random.default_rng(seed)
    y, x = np.indices((h, w), dtype=np.float32)
    def noise(width, height):
        g = gaussian_filter(rng.standard_normal((h, w), dtype=np.float32),
                            (height, width), mode='wrap')
        return g / max(1.e-6, float(g.std()))
    fine = noise(.55, .55)
    patch = noise(9, 9)
    smoothness = .64 + .045 * patch
    if kind == 'chart':
        # Raised paper fibres and a pair of worn cross folds.
        fold = np.exp(-((x-w*.5)/3.5)**2) + np.exp(-((y-h*.5)/3.5)**2)
        surface = .022 * fine + .031 * noise(3, .52) + .23 * fold
        smoothness += .10 * fold
    elif kind == 'board':
        grain = np.sin(2*np.pi*44*y/h + .38 * noise(30, 6))
        surface = .033 * fine + .085 * grain + .043 * noise(14, .63)
        smoothness += .064 * grain
    elif kind == 'stone':
        # Keep the sculpted normal map and add damp calcite patches.
        surface = .1 * fine + .12 * patch
        smoothness += .18 * np.clip(-patch, 0, 1)
    else:
        warp = np.cos(x * np.pi / 2)
        weft = np.cos(y * np.pi / 2)
        surface = .04*(warp+weft) + .024 * fine + .065 * noise(1.4, 5)
        smoothness += .036 * warp + .028 * weft
    if kind != 'stone':
        dy, dx = np.gradient(surface)
        normal = np.stack((-dx, dy, np.ones_like(dx)), axis=-1)
        normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
        enc = np.clip(127.5*(1+normal), 0, 255).round().astype('uint8')
        Image.fromarray(enc).save(out / (name+'_n.jpg'), quality=94, subsampling=0)
    mask = np.zeros((h,w,4), dtype='uint8')
    mask[:,:,1] = np.clip(252 + 70 * surface, 200, 255)
    mask[:,:,2] = 255
    mask[:,:,3] = np.clip(255 * smoothness, 0, 255)
    Image.fromarray(mask).save(out / (name+'_m.png'))

if __name__ == '__main__':
    bake('seachart','chart',1024,768,401)
    bake('familytree','chart',768,512,402)
    bake('nameboard_req','board',1024,160,403)
    bake('portrait','canvas',768,1024,404)
    bake('relief','stone',1024,640,405)
