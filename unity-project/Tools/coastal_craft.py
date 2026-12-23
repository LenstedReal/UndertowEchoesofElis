"""Finishing details for the harbour and temple kits, after ship_fittings.py.
Fittings are authored in their owner's rest pose. Each is joined to its
original submesh so animation, selection, and object count stay unchanged.
"""
from harbour_models import root, data, box, beam, lathe, circle, ring
from math import tau, pi, sin, cos
import numpy as np
import json, struct


def studs(mat, xs, ys, z, r):
    for x in xs:
        for y in ys:
            lathe(mat,x,y,z,[(r,-r),(r,0),(.72*r,.47*r),(0,.5*r)],8,True)


def mould(mat, x, y, z, radius, height, n=20):
    lathe(mat,x,y,z,[(radius*.85,-height),(radius,-height*.56),
          (radius,height*.56),(radius*.85,height)],n)


def rail(mat, start, stop, height, posts, width):
    a,b=map(np.array,[start,stop])
    for point in np.linspace(a,b,posts):
        beam(mat,point,point+[0,height,0],width)
    for h in (.52*height,height):
        beam(mat,a+[0,h,0],b+[0,h,0],width*.87)


def border(mat, x, y, z, w, h, t):
    for s in (-1,1):
        box(mat,x+w*s,y,z,t,h*2+t,t)
        box(mat,x,y+h*s,z,w*2,t,t)


def detail(name,mesh):
    if name.endswith('_bayragi') and not mesh:
        # Metal shoe, brass pole collars, halyard cleat and a looped downhaul.
        lathe('pirinc',0,0,0,[(.05,0),(.05,.02),(.041,.03),(.039,.145),(.033,.16)])
        for y in [.172,.19,1.94,2.965,2.984]:
            mould('pirinc',0,y,0,.038,.006)
        box('pirinc',-.045,.89,0,.025,.033,.026)
        beam('pirinc',(-.063,.81,0),(-.055,.89,0),.012)
        beam('pirinc',(-.063,.97,0),(-.055,.89,0),.012)
        for x in [-.044,-.051]:
            beam('tahta',(x,.89,0),(x,2.974,0),.0045)
        circle('pirinc',-.041,2.973,0,.018,.012,n=14)
        for i in range(6):
            box('tahta',-.046,.875+i*.006,0,.02,.005,.031)
    elif name=='vera_tekne':
        # Vera's teak sliding companionway, roof rails, steel forestay
        # turnbuckles, guard rails, winches and port/starboard deck lights.
        for s in (-1,1):
            rail('celik',(s*.69,1.65,-1.64),(s*.69,1.65,.43),.077,6,.018)
            rail('celik',(s*1.371,1.09,-1.36),(s*1.371,1.09,1.28),.52,6,.021)
            for y in [1.012,1.078]:
                mould('celik',0,y,.9,.095,.025)
            for z in [-1.24,.39]:
                x=s*1.011
                lathe('celik',x,1.06,z,[(.106,0),(.106,.057),(.067,.069),(.058,.131),(.079,.148),(.073,.184),(0,.184)],16)
                for j in range(3):
                    ring('halat',x,1.139+j*.018,z,.065,.009,14,False)
            for z in [-1.06,-.61,-.16]:
                box('celik',s*.855,1.352,z,.025,.25,.036)
            box('tahta',.29*s,1.35,.716,.044,.464,.058)
            box('celik',s*.649,1.684,.31,.123,.041,.147)
            circle('pencere',s*.649,1.751,.31,.055,.097,False,14)
            mould('celik',s*.649,1.796,.31,.066,.02)
            beam('celik',(s*1.3,1.081,.9),(s*1.266,1.371,.9),.032)
        for i in range(5):
            box('tahta',0,1.174+i*.087,.716,.53,.078,.038)
        box('celik',0,1.538,.744,.195,.025,.048)
        box('tahta',0,1.684,.197,.658,.072,.767)
        for i in range(7):
            box('boya_beyaz',0,1.728,-.09+i*.099,.58,.024,.041)
        for y in [1.71,2.107,4.81,8.971,11.496]:
            mould('celik',0,y,.9,.074,.028)
        beam('celik',(-.637,8.961,.9),(.637,8.961,.9),.046)
        for s in [-1,1]:
            beam('halat',(s*.637,8.96,.9),(0,11.5,.9),.01)
    elif name=='kurtarma_gemisi' and mesh==0:
        for s in [-1,1]:
            rail('celik',(s*3.367,9.578,2.192),(s*3.367,9.578,9.81),.961,10,.058)
            for z in [3.27,5.08,6.89,8.7]:
                for y in [5.896,8.258]:
                    box('pencere',s*3.507,y,z,.044,.863,1.247)
                    for t in [-1,1]:
                        box('celik',s*3.54,y+.433*t,z,.076,.061,1.315)
                    box('celik',s*3.54,y,z,.08,.87,.049)
            # Circular floats on the deckhouse, banded with reflective paint.
            ring('boya_turuncu',s*2.142,7.195,10.086,.494,.124,32)
            for j in range(4):
                a=pi*.25+j*pi*.5
                beam('boya_beyaz',(s*2.142+.364*cos(a),7.195+.364*sin(a),10.084),
                     (s*2.142+.62*cos(a),7.195+.62*sin(a),10.084),.14,.263)
        rail('celik',(-3.37,9.58,9.81),(3.37,9.58,9.81),.96,9,.058)
        rail('celik',(-3.37,9.58,2.19),(3.37,9.58,2.19),.96,9,.058)
        for x in [-.39,.39]:
            box('celik',x,6.952,10.08,.054,5.83,.169)
        for y in np.arange(4.219,9.672,.341):
            box('celik',0,y,10.14,.798,.057,.079)
    elif name=='sandal':
        # Rowlocks, thwart pegs and a small coiled stern painter.
        for s in [-1,1]:
            for z in [-.517,.317]:
                box('tahta',s*.688,.682,z,.097,.057,.167)
                box('govde',s*.688,.713,z,.029,.078,.026)
                ring('govde',s*.688,.788,z,.044,.011,14)
            for z in [-.749,.343]:
                for t in [-1,1]:
                    circle('govde',s*.477,.44,z+t*.054,.011,.011,False,8)
        for i in range(5):
            ring('halat',-.129,.454,-.742,.053+i*.016,.008,16,False)
    elif name=='direk':
        for y,r in [(0.26,.203),(.486,.199),(1.51,.198),(5.66,.187),(7.09,.178),(10.85,.144)]:
            for j in range(3):
                ring('halat',0,y+.035*j,0,r,.019,20,False)
        # Timber ratlines on both sets of shrouds.
        for s in [-1,1]:
            for j in range(1,23):
                f=j*.303/10
                a,b=[s*((1-f)*x+.15*f) for x in (1.39,2.2)]
                beam('halat',(a,f*10,-.3*(1-f)),(b,f*10,-.3*(1-f)),.022)
        for j in range(8):
            x,z=cos(j*pi/4),sin(j*pi/4)
            beam('tahta',(.135*x,6.64,.135*z),(.461*x,7.247,.461*z),.063)
    elif name=='yelken':
        for i in range(-7,8):
            x=i*.258
            # Lacing wrapped around the yard.
            for j in range(11):
                a,b=j*tau/11,(j+1)*tau/11
                beam('yelken',(x,1.65+.081*cos(a),.30+.081*sin(a)),
                     (x,1.65+.081*cos(b),.30+.081*sin(b)),.017)
            beam('yelken',(x,1.651,.227),(x,1.517,.027 if abs(x)>1.5 else .19),.016)
    elif name=='balik_agi':
        # Cork floats on the upper rope and sinkers below.
        for i in range(13):
            x=-.96+.16*i
            lathe('halat',x,1.986,0,[(.009,-.063),(.029,-.038),(.03,.011),(.013,.032),(0,.034)],10)
            if i%2==0:
                ring('halat',x,1.987,0,.03,.004,10,False)
        beam('halat',(-1,1.99,0),(1,1.99,0),.022)
    elif name=='hamak':
        for s in (-1,1):
            for i in range(-10,10):
                def rim(t):
                    return .095*t,.30*(.5*t/5)**2-.198,.375*s
                beam('halat',rim(i),rim(i+1),.014)
            ring('halat',1.399*s,.15,0,.042,.011,14)
    elif name=='halat_yigini':
        # Tie two bundles of the rope hank with narrow twine.
        for i in range(-2,3):
            ring('halat',.265,.139,.011*i,.101,.006,16)
    elif name=='capa':
        for y in [.25,.336,.77,1.251,1.464]:
            mould('demir',0,y,0,.067,.022,12)
        for x in [-.398,.398]:
            box('demir',x,1.24,0,.091,.102,.11)
        box('demir',0,1.24,0,.896,.071,.076)
        for x in [-.398,-.17,0,.17,.398]:
            studs('demir',[x],[1.24],.047,.019)
    elif name=='flama_zipkin':
        for s in [-1,1]:
            circle('pirinc',.395*s,2.5,0,.038,.069,n=14)
            box('pirinc',.379*s,1.69,.021,.013,1.541,.006)
            for y in np.arange(.986,2.439,.173):
                studs('pirinc',[.351*s],[y],.022,.009)
        for x in np.arange(-.375,.387,.025):
            box('kirmizi_hali',x,.898,0,.009,.116+.041*sin(36*x),.01)
    elif name=='ad_levhasi':
        studs('govde',[-.548,.548],[1.149,1.55],.108,.013)
        for s in [-1,1]:
            beam('tahta',(0,.817,0),(.454*s,1.146,.056),.048)
    elif name=='liman_tabelasi' and not mesh:
        ring('pas',.462,2.469,0,.042,.009,14)
        ring('pas',.875,2.469,0,.042,.009,14)
        border('pas',.66,2.1,.027,.285,.311,.017)
        studs('pas',[.395,.925],[1.812,2.39],.034,.011)
    elif name=='duvar_feneri' and mesh==1:
        for y,r in [(.026,.089),(.061,.089),(.155,.079),(.252,.081),(.289,.063)]:
            ring('pirinc',0,y,0,r,.0035,20,False)
        for j in range(8):
            x,z=cos(j*pi/4),sin(j*pi/4)
            beam('pirinc',(.087*x,.076,.087*z),(.087*x,.254,.087*z),.0055)
            beam('pirinc',(.087*x,.254,.087*z),(.057*x,.296,.057*z),.0055)
    elif name=='mangal' and not mesh:
        for y,r in [(.048,.187),(.124,.079),(.153,.066),(.644,.064),(.675,.072),(.907,.32)]:
            mould('pas',0,y,0,r,.017)
        for j in range(8):
            x,z=cos(j*pi/4),sin(j*pi/4)
            beam('pas',(.048*x,.416,.048*z),(.272*x,.855,.272*z),.019)
    elif name=='mumlar':
        for y,r in [(.023,.084),(.067,.034),(.134,.039)]:
            ring('pirinc',0,y,0,r,.004,16,False)
        # Solidified wax rivulets of different lengths.
        for i in range(12):
            x,z=cos(i*tau/12),sin(i*tau/12)
            h=.041+.024*(1.+sin(i*3.5))
            lathe('mum',x*.021,.371,z*.021,[(0,-h),(.004,-h+.008),(.002,-h*.55),(.004,-.012),(0,0)],7)
def fit(path):
    raw=path.read_bytes()
    size=struct.unpack_from('<I',raw,12)[0]
    d=json.loads(raw[20:20+size])
    if d['asset'].get('extras',{}).get('coastalDetails'):return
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
    d['asset'].setdefault('extras',{})['coastalDetails']=1
    meta=json.dumps(d,separators=(',',':')).encode()
    meta+=b' '*(-len(meta)%4)
    path.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(meta)+len(binary),len(meta),b'JSON')+meta+struct.pack('<I4s',len(binary),b'BIN\0')+binary)
    print(path.name,total,flush=True)

if __name__=='__main__':
    for path in sorted((root/'Models').glob('*.glb.bytes')):fit(path)
