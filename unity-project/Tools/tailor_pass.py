"""Fit clothing and diving equipment to Undertow's existing skinned actors.
Run with Python 3 + numpy, after bind_cast.py. No models are downloaded.
"""
import json
import struct
from pathlib import Path

import numpy as np

MODELS = Path(__file__).resolve().parents[1] / 'Assets/_Project/Resources/Undertow/Models'
TAU = 2 * np.pi


class Actor:
    def __init__(self, name):
        self.file = MODELS / ('karakter_' + name + '.glb.bytes')
        raw = self.file.read_bytes()
        size = struct.unpack_from('<I', raw, 12)[0]
        self.doc = json.loads(raw[20:20+size])
        self.data = raw[28+size:]
        self.prims = self.doc['meshes'][0]['primitives']
        self.height = self.array(self.prims[0], 'POSITION')[:, 1].max()
        self.joints = {self.doc['nodes'][v]['name']: i for i, v in enumerate(self.doc['skins'][0]['joints'])}
        self.pieces = {}

    def array(self, p, key):
        a = self.doc['accessors'][p['indices'] if key == 'indices' else p['attributes'][key]]
        v = self.doc['bufferViews'][a['bufferView']]
        offset = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        dtype = {5121:'<u1', 5123:'<u2', 5125:'<u4', 5126:'<f4'}[a['componentType']]
        count = a['count']
        return np.frombuffer(self.data, dtype, count if key=='indices' else count*int(a['type'][-1]),
                             offset=offset).reshape(count, -1)

    def save(self):
        d = self.doc
        buf = bytearray(self.data)

        def add(array, fmt='f4', bounds=False):
            data = np.ascontiguousarray(array, dtype='<'+fmt)
            assert np.isfinite(data).all()
            n, cols = data.shape
            buf.extend(b'\0'*(-len(buf)%4))
            view = dict(buffer=0, byteOffset=len(buf), byteLength=data.nbytes)
            d['bufferViews'].append(view)
            buf.extend(data.tobytes())
            acc = dict(bufferView=len(d['bufferViews'])-1, componentType={'f4':5126, 'u2':5123, 'u4':5125}[fmt],
                       count=n, type=['','SCALAR','VEC2','VEC3','VEC4'][cols])
            if bounds:
                acc.update(min=data.min(0).tolist(), max=data.max(0).tolist())
            d['accessors'].append(acc)
            return len(d['accessors'])-1

        for (label, rgb, metal, rough), parts in self.pieces.items():
            positions, normals, uv, joints, weights, faces = map(np.vstack, zip(*parts))
            assert faces.min()>=0 and faces.max()<len(positions)
            assert np.allclose(weights.sum(axis=1),1) and joints.max()<len(self.joints)
            attrs = dict(POSITION=add(positions,bounds=True), NORMAL=add(normals), TEXCOORD_0=add(uv),
                         JOINTS_0=add(joints,'u2'), WEIGHTS_0=add(weights))
            pbr = dict(baseColorFactor=[*rgb,1.], metallicFactor=metal, roughnessFactor=rough)
            d['materials'].append(dict(name=label, doubleSided=True, pbrMetallicRoughness=pbr))
            self.prims.append(dict(attributes=attrs, indices=add(faces.reshape(-1,1),'u4'), material=len(d['materials'])-1))
        d['asset'].setdefault('extras',{})['costumeTrim'] = 1
        buf.extend(b'\0'*(-len(buf)%4))
        d['buffers'][0]['byteLength'] = len(buf)
        js = json.dumps(d,separators=(',',':')).encode()
        js += b' '*(-len(js)%4)
        self.file.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(js)+len(buf),len(js),b'JSON') + js +
                              struct.pack('<I4s',len(buf),b'BIN\0') + buf)
        print(self.file.name, sum(len(part[-1]) for parts in self.pieces.values() for part in parts), 'new triangles')

    def patch(self, material, points, skin, invert=False):
        rows, cols, _ = points.shape
        group = self.pieces.setdefault(material, [])
        index = sum(len(part[0]) for part in group)
        a, b = np.gradient(points,axis=(0,1))
        n = np.cross(a,b)
        n /= np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-12)
        ids = np.arange(rows*cols).reshape(rows,cols)[:-1,:-1].reshape(-1,1) + index
        faces = (ids + np.array([0,cols,1, 1,cols,cols+1])).reshape(-1,3)
        if invert:
            n = -n
            faces = faces[:,::-1]
        uv = np.stack(np.mgrid[0:1:complex(rows),0:1:complex(cols)],axis=2)
        group.append((points.reshape(-1,3), n.reshape(-1,3), uv.reshape(-1,2),
                      *skin, faces))

    def drape(self, part):
        """Sample the foremost cloth triangle and use barycentric skin weights."""
        p = self.prims[part]
        tri = self.array(p,'indices').reshape(-1,3)
        pts = self.array(p,'POSITION') / self.height
        xyz = pts[tri].astype(float)
        region = (xyz[:,:,2].max(1) > .018) & (xyz[:,:,1].max(1) > .50)
        tri, xyz = tri[region], xyz[region]
        js = self.array(p,'JOINTS_0')[tri]
        weights = self.array(p,'WEIGHTS_0')[tri]
        o, b, c = xyz.transpose(1,0,2)
        u, v = b-o, c-o
        det = u[:,0]*v[:,1] - u[:,1]*v[:,0]
        det[np.abs(det)<1e-12] = np.nan

        def attach(mat, x, y, height, invert=False):
            x,y,h = np.broadcast_arrays(x,y,height)
            pos, joints, ws = [], [], []
            for xx,yy,dz in zip(x.flat,y.flat,h.flat):
                dx, dy = xx-o[:,0], yy-o[:,1]
                f = (dx*v[:,1]-dy*v[:,0])/det
                g = (dy*u[:,0]-dx*u[:,1])/det
                z = o[:,2]+f*u[:,2]+g*v[:,2]
                z = np.where((f>=-1e-5)&(g>=-1e-5)&(f+g<=1.00001), z, -1)
                i = z.argmax()
                if z[i]<0: raise ValueError((self.file.name,xx,yy,'outside garment'))
                pos.append((xx,yy,z[i]+dz))
                factors=np.maximum(np.array([1-f[i]-g[i],f[i],g[i]]),0)
                w=np.bincount(js[i].ravel(),weights=(weights[i]*factors[:,None]).ravel(),minlength=len(self.joints))
                top=np.argsort(w)[-4:][::-1]
                joints.append(top)
                ws.append(w[top]/w[top].sum())
            self.patch(mat,np.array(pos).reshape(x.shape+(3,))*self.height,
                       (np.array(joints),np.array(ws)),invert)
        return attach


BRASS=('Burnished brass',(.53,.29,.084),.86,.29)
BRONZE=('Oxidised brass',(.18,.117,.043),.69,.43)
INK=('Indigo wool',(.008,.016,.024),0,.81)
CORD=('Waxed cord',(.042,.024,.012),0,.75)
STEEL=('Gunmetal',(.137,.164,.177),.81,.32)
RUBBER=('Vulcanised rubber',(.011,.014,.018),0,.63)


def grid(n,m):
    return np.mgrid[0:1:complex(n+1),0:1:complex(m+1)]


def uniform(actor, captain):
    attach=actor.drape(14)
    fabric=INK if captain else ('Burgundy velvet',(.085,.009,.012),0,.77)
    # Folded double-breasted facing with an inset notch and gilt edge.
    for side in (-1,1):
        def panel(u,v):
            notch=np.maximum(0,1-np.abs(u-.82)*32)
            x=.005+.043*u**1.8 + (.007+.013*u-.011*notch)*v
            y=.648+.173*u+.006*v
            return side*x,y
        u,v=grid(40,5)
        attach(fabric,*panel(u,v),.0026+.001*np.sin(v*np.pi),side>0)
        for band in ([.9,.72] if captain else [.91]):
            u,v=grid(44,2)
            attach(BRASS,*panel(u,band+.056*v),.0038+.0003*np.sin(v*np.pi),side>0)
        # Interleaved velvet piping and raised buttons continue below the lapels.
        u,v=grid(28,2)
        attach(fabric,side*(.005+.007*v),.566+.087*u,.002,side>0)
        for y in np.arange(.588,.74,.034):
            x=side*(.024+.04*max(0,(y-.66)*5))
            u,v=grid(5,16)
            r=.0067*(1-u)+.00014
            attach(BRASS,x+r*np.cos(TAU*v),y+r*np.sin(TAU*v),
                   .002+.004*np.sqrt(u)+.00066*np.exp(-((u-.2)*14)**2),True)
    # A pair of hanging chains draped from the second stud to the waist pocket.
    u,v=grid(22,3)
    attach(fabric,-.078+.052*u,.596+.005*v-.005*u,.0024)
    for sag in (.034,.023):
        u,v=grid(46,3)
        attach(BRONZE if captain else BRASS,.024-.084*u,
               .622-.023*u-sag*np.sin(u*np.pi)+.0017*v,
               .004+.0006*np.sin(u*TAU*16)+.0005*np.sin(v*np.pi),True)


def daniel(actor, old):
    attach=actor.drape(14 if old else 11)
    cloth=('Oiled pocket',(.078,.063,.039) if old else (.248,.276,.254),0,.84)
    thread=('Flax thread',(.37,.274,.154),0,.74)
    # Matched pockets and pearly buttons identify both timeline appearances.
    u,v=grid(15,18)
    attach(cloth,.023+.047*u,.691+.046*v-.007*np.sin(u*np.pi)*(1-v),
           .0016+.0014*np.sin(np.pi*u)*np.sin(np.pi*v))
    attach(cloth,.021+.051*u,.724+.014*v-.004*np.sin(u*np.pi),
           .0037+.0012*(1-v))
    u,v=grid(3,12)
    attach(STEEL,.047+.0038*u*np.cos(TAU*v),.728+.0038*u*np.sin(TAU*v),.0064-.001*u*u)
    u,v=grid(2,18)
    for side in [.024,.068]:
        attach(thread,side+.0007*u,.693+.029*v,.0026)
    if old:
        # Hand repairs trace the diagonal break beneath the flap.
        u,v=grid(18,2)
        attach(CORD,.033+.026*u,.715-.017*u+.001*v,.0036)
        for i in range(8):
            attach(thread,.031+i*.0034+.004*u,.712-i*.0021+.006*u+.0008*v,.0043)
    else:
        u,v=grid(5,33)
        attach(cloth,-.006+.012*u,.58+.225*v,.0012+.0007*np.sin(np.pi*u))
        u,v=grid(4,12)
        for y in np.arange(.60,.812,.039):
            attach(STEEL,.0037*u*np.cos(TAU*v),y+.0037*u*np.sin(TAU*v),.0036-.0014*u*u)

if __name__=='__main__':
    for name in ('ashcombe','merrow','daniel_genc','daniel_yasli'):
        actor=Actor(name)
        if actor.doc['asset'].get('extras',{}).get('costumeTrim'): continue
        if name.startswith('daniel'):
            daniel(actor,name.endswith('yasli'))
        else:
            uniform(actor,name=='merrow')
        actor.save()
