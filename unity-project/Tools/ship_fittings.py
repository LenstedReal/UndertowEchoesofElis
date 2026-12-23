"""Detail pass after shipwright.py. Add fittings to their owning articulated
submesh without changing node pivots, vertex data on old faces, or draw count.
"""
from harbour_models import root, data, box, beam, lathe, circle, ring
from math import pi, tau, sin, cos
import numpy as np
import json,struct

def studs(mat,xs,ys,z,r):
    for x in xs:
        for y in ys:
            circle(mat,x,y,z,r,r*1.4,n=8)

def band(mat,y,r,t):
    # Bevel a ring with just four cross-section edges.
    lathe(mat,0,y,0,[(r-t,-t),(r,-t),(r+t,0),(r,t),(r-t,t)],20)

def detail(name,mesh):
    if name=='liman_evi':
        for x in (-1.8,0,1.8):
            for y in (4.5,7.5):
                box('tahta',x,y,3.104,.046,1.24,.056)
                for j in [-.225,.225]:
                    box('tahta',x,y+j,3.108,.82,.032,.056)
                box('tas',x,y-.65,3.09,1.18,.094,.221)
                for s in [-1,1]:
                    for j in range(8):
                        box('govde',x+.595*s,y-.501+j*.144,3.141,.259,.123,.041)
                    box('tahta',x+.595*s,y,3.11,.31,1.224,.038)
        for s in [-1,1]:
            for y in [3.29,5.56,6.29,8.56]:
                beam('tahta',(s*3,y,3.104),(s*2.454,y+.42,3.104),.102)
            box('tas',s*.636,1.1,3.036,.157,2.212,.157)
        box('tas',0,2.288,3.061,1.53,.183,.167)
        box('tas',0,.061,3.065,1.351,.122,.256)
    elif name=='tas_duvar':
        for y in np.arange(.5,2.96,.36):
            for x in [-1.817,1.817]:
                box('tas',x,y,.201,.354,.342,.048)
        box('tas',0,2.94,.186,4,.12,.102)
        box('tas',0,.329,.196,4,.058,.09)
    elif name in ('fici','fici_yigini') and mesh<3:
        # Plug with its retaining washer and narrow seams across the lid.
        circle('pas',.127,.999,0,.048,.009,False,16)
        circle('govde',.127,1.003,0,.036,.014,False,16)
        for z in (-.192,-.096,0,.096,.192):
            box('pas',0,1,z,2*(.263**2-z*z)**.5,.002,.003)
    elif name in ('deniz_sandigi','muhurlu_sandik') and not mesh:
        for s in [-1,1]:
            box('demir',.404*s,.218,.257,.06,.421,.024)
            box('demir',.44*s,.218,.185,.025,.421,.13)
            studs('demir',[.405*s],[.074,.234,.392],.269,.012)
        for y in [.082,.377]:
            box('demir',0,y,.25,.8,.019,.013)
        ring('demir',0,.199,.263,.061,.008,20)
        studs('demir',[-.06,.06],[.198],.263,.016)
    elif name=='ambar_kapagi' and mesh==1:
        for x in np.arange(.116,1.34,.182):
            for z in [-.496,.496]:
                circle('demir',x,.044,z,.014,.031,False,n=10)
        for z in [-.671,.671]:
            box('demir',.7,.03,z,1.348,.022,.04)
    elif name=='kapi' and mesh==1:
        studs('pas',[.079,.233,.413],[.35,1.8],.061,.013)
        beam('tahta',(.055,.413,-.038),(.919,1.75,-.038),.097,.037)
        for y in [.346,1.802]:
            box('pas',.046,y,.03,.05,.201,.063)
    elif name=='dolap' and mesh in (1,2):
        s=1 if mesh==1 else -1
        for y in [.304,1.696]:
            for side in [-1,1]:
                box('tahta',.29*s,y+side*.186,.021,.48,.028,.02)
                box('tahta',.29*s+side*.226,y,.021,.028,.353,.02)
        box('pas',s*.53,1.05,.016,.056,.177,.01)
        studs('pas',[s*.53],[.982,1.117],.021,.009)
    elif name=='saat_kadrani' and not mesh:
        for j in range(60):
            a=tau*j/60
            k=.563 if j%5 else .548
            beam('siyah',(.597*cos(a),.597*sin(a),.003),(k*cos(a),k*sin(a),.003),.008)
        ring('bronz',0,0,.001,.445,.003,64)
        circle('bronz',0,0,.028,.038,.014,n=24)
    elif name=='dumen' and mesh==1:
        ring('pirinc',0,0,.057,.064,.007,20)
        for j in range(6):
            a=j*tau/6
            circle('pirinc',.046*cos(a),.046*sin(a),.061,.007,.008,n=8)
        ring('pirinc',0,0,-.057,.064,.007,20)
    elif name=='buyuk_ayna':
        for s in [-1,1]:
            box('yaldiz',s*.708,1.6,.048,.027,2.642,.079)
            box('yaldiz',0,1.6+s*1.302,.048,1.43,.027,.079)
            for y in [.233,2.967]:
                ring('yaldiz',.76*s,y,.084,.047,.008,16)
                circle('yaldiz',.76*s,y,.04,.036,.107,n=12)
    elif name=='kurek':
        for y in [.913,.962,1.013,1.062,1.093]:
            band('deri',y,.029,.002)
        for s in [-1,1]:
            box('deri',0,2.256,s*.012,.148,.041,.007)
    elif name=='tapinak_mizragi':
        for y in [.1,.133,.196,1.202,1.244,1.534,1.58,2.881,2.922,2.97]:
            band('bronz',y,.026,.006)
        for s in [-1,1]:
            beam('bronz',(.023*s,2.954,0),(.198*s,3.273,0),.019)
            beam('bronz',(.198*s,3.273,0),(.193*s,3.012,0),.019)
    elif name=='top':
        for s in [-1,1]:
            box('demir',s*.236,.261,-.14,.042,.241,.05)
            box('demir',s*.236,.261,.14,.042,.241,.05)
            box('demir',s*.236,.38,0,.042,.041,.32)
    elif name=='sise':
        for y in [.277,.284,.29]:
            band('sise',y,.017,.002)
        for y in [.073,.127]:
            box('tahta',0,y,.048,.05,.001,.001)
    elif name=='yag_sisesi':
        for y in [.239,.25,.259]:
            band('pirinc',y,.025,.002)
        circle('pirinc',0,.27,0,.016,.005,False,14)
    elif name=='masa':
        box('tahta',0,.177,0,1.44,.047,.062)
        for s in [-1,1]:
            box('tahta',s*.711,.177,0,.053,.054,.742)
            beam('tahta',(.395*s,.743,0),(.718*s,.24,0),.044)
    elif name=='sandalye':
        for s in [-1,1]:
            box('tahta',.191*s,.129,0,.027,.03,.393)
        box('tahta',0,.13,0,.394,.027,.027)
    elif name=='ranza':
        for x in [.394,.742]:
            box('tahta',x,.84,.407,.047,1.677,.056)
        for y in [.197,.454,.711,.968,1.225,1.482]:
            box('tahta',.568,y,.411,.375,.043,.057)
    elif name=='iskele_babasi':
        band('govde',.978,.165,.01)
        for y in [.22,.242,.264]:
            band('halat',y,.169,.008)
    elif name=='kasa':
        for x in [-.378,.378]:
            for z in [-.374,.374]:
                circle('demir',x,.896,z,.014,.015,False,10)
                box('demir',x,.9,z,.112,.007,.086)

def fit(path):
    raw=path.read_bytes()
    size=struct.unpack_from('<I',raw,12)[0]
    d=json.loads(raw[20:20+size])
    if d['asset'].get('extras',{}).get('fittings'):return
    views=d['bufferViews']
    parts=[raw[28+size+v.get('byteOffset',0):28+size+v.get('byteOffset',0)+v['byteLength']] for v in views]
    total=0
    changed=set()
    def extend(index,values):
        a=d['accessors'][index]
        v=a['bufferView']
        assert v not in changed and not a.get('byteOffset') and not views[v].get('byteStride'),path
        changed.add(v)
        kind={5126:'<f',5125:'<u4',5123:'<u2'}[a['componentType']]
        old=a['count']
        a['count']+=len(values)
        assert len(parts[v])==old*values[0].size*np.dtype(kind).itemsize,path
        if kind=='<u2':assert values.max()<65536,path
        parts[v]+=values.astype(kind).tobytes()
        for key,op in [('min',np.minimum),('max',np.maximum)]:
            if key in a:
                val=getattr(values.astype(kind),key)(axis=0)
                a[key]=op(val,a[key]).tolist()
    for k,mesh in enumerate(d['meshes']):
        detail(path.name[:-10],k)
        for key,faces in data.items():
            p=next(p for p in mesh['primitives'] if d['materials'][p['material']]['name']==key)
            attrs=p['attributes']
            assert set(attrs)=={'POSITION','NORMAL','TEXCOORD_0'}
            old=d['accessors'][attrs['POSITION']]['count']
            tri=np.asarray(faces)[:,[0,1,2,0,2,3]].reshape(-1,3,3)
            normal=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
            good=np.linalg.norm(normal,axis=1)>1e-12
            tri=tri[good]
            normal=normal[good]
            normal/=np.linalg.norm(normal,axis=1)[:,None]
            uv=np.empty((len(tri),3,2))
            for axis,dims in enumerate([[2,1],[0,2],[0,1]]):
                mask=np.argmax(np.abs(normal),axis=1)==axis
                uv[mask]=tri[mask][:,:,dims]
            verts,indices=np.unique(np.column_stack([tri.reshape(-1,3),normal.repeat(3,axis=0),uv.reshape(-1,2)]).astype('<f'),axis=0,return_inverse=True)
            extend(attrs['POSITION'],verts[:,:3])
            extend(attrs['NORMAL'],verts[:,3:6])
            extend(attrs['TEXCOORD_0'],verts[:,6:])
            extend(p['indices'],indices.reshape(-1)+old)
            total+=len(tri)
        data.clear()
    if not total:return
    binary=bytearray()
    for v,chunk in zip(views,parts,strict=True):
        v.update(byteOffset=len(binary),byteLength=len(chunk))
        binary.extend(chunk)
        binary.extend(bytes(-len(binary)%4))
    d['buffers'][0]['byteLength']=len(binary)
    d['asset'].setdefault('extras',{})['fittings']=1
    meta=json.dumps(d,separators=(',',':')).encode()
    meta+=b' '*(-len(meta)%4)
    path.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(meta)+len(binary),len(meta),b'JSON')+meta+struct.pack('<I4s',len(binary),b'BIN\0')+binary)
    print(path.name,total,flush=True)

if __name__=='__main__':
    for path in sorted((root/'Models').glob('*.glb.bytes')):fit(path)
