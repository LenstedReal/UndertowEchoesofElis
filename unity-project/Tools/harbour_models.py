"""Regenerate the non-billboard harbour, ship and inventory props.
Run with Python 3, numpy and Pillow. Uses only the project's own material maps.
GLB axes: right X, up Y, local front +Z. The loader reverses X and triangle order.
"""
import io
import json
from math import sin, cos, pi, tau
from pathlib import Path
import struct
import numpy as np
from PIL import Image

root = Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow'
# Albedo multiplier, metalness, roughness, optional texture name and emission.
palette = {
    'oak': ((.72,.52,.37),0,.52,'wood_raw'),
    'hull': ((.49,.43,.36),0,.48,'wood_hull'),
    'walnut': ((.66,.42,.33),0,.38,'wood_dark'),
    'iron': ((.4,.46,.52),.72,.47,'iron'),
    'gold': ((1,.89,.68),.71,.34,'brass'),
    'brass': ((.57,.31,.092),.84,.29),
    'verdigris': ((.09,.22,.19),.62,.51),
    'ebony': ((.018,.019,.024),.05,.55),
    'rope': ((.16,.089,.046),0,.91),
    'canvas': ((.68,.61,.53),0,.83,'sail'),
    'stone': ((.73,.77,.76),0,.77,'stone_blocks'),
    'lime': ((.6,.59,.53),0,.75,'plaster'),
    'roof': ((.44,.53,.59),0,.65,'roof_tiles'),
    'opal': ((.67,.59,.41),0,.38),
    'red': ((.24,.025,.017),.02,.52),
    'flame': ((1,.54,.10),0,.26,None,(.68,.26,.04)),
    'amber': ((.45,.22,.065),.12,.29,None,(.08,.026,.005)),
    'sea': ((.022,.26,.29),.12,.18,None,(.002,.034,.038)),
    'blue': ((.022,.046,.22),.1,.21,None,(.003,.012,.055))
}
data={}
turn=0
def quad(mat,a,b,c,d):
    data.setdefault(mat,[]).append([a,b,c,d])

def beam(mat,a,b,w,depth=None,axis=(0,0,1)):
    a,b=np.array(a),np.array(b)
    y=b-a
    if np.linalg.norm(y)<1e-7: return
    y=y/np.linalg.norm(y)
    x=np.cross(y,axis)
    if np.linalg.norm(x)<1e-5:x=np.cross(y,(1,0,0))
    x=x/np.linalg.norm(x)
    z=np.cross(x,y)*(depth or w)*.5
    x=x*w*.5
    corners=[-x-z,-x+z,x+z,x-z]
    quad(mat,*[b+t for t in corners])
    quad(mat,*[a+t for t in corners[::-1]])
    for i,q in enumerate(corners):
        p=corners[i-1]
        quad(mat,a+p,a+q,b+q,b+p)

def box(mat,x,y,z,w,h,d):
    beam(mat,(x,y-h/2,z),(x,y+h/2,z),w,d)

def lathe(mat,x,y,z,profile,n=24,front=False):
    def at(r,h,i):
        a=tau*i/n
        if front:return (x+r*cos(a),y+r*sin(a),z+h)
        return (x+r*cos(a),y+h,z-r*sin(a))
    for (r,h),(s,k) in zip(profile,profile[1:]):
        for j in range(n):
            quad(mat,at(r,h,j),at(r,h,j+1),at(s,k,j+1),at(s,k,j))

def circle(mat,x,y,z,r,d,front=True,n=36):
    lathe(mat,x,y,z,[(0,-d/2),(r,-d/2),(r,d/2),(0,d/2)],n,front)

def ring(mat,x,y,z,r,t,n=40,front=True):
    lathe(mat,x,y,z,[(r+t*cos(tau*j/8),t*sin(tau*j/8)) for j in range(9)],n,front)

def arc(mat,x,y,z,rx,ry,thick,start=0,stop=tau,n=24):
    p=None
    for a in np.linspace(start,stop,n+1):
        q=(x+rx*cos(a),y+ry*sin(a),z)
        if p is not None:beam(mat,p,q,thick)
        p=q

def export(name,size):
    # Bring dimensions exactly back to the authored fit box, keep the bottom pivot.
    shape=np.concatenate([np.array(f).reshape(-1,3) for f in data.values()])
    low,high=shape.min(0),shape.max(0)
    scale=np.array(size)/(high-low)
    node={'name':name,'mesh':0}
    doc={'asset':{'version':'2.0','generator':'Undertow Harbour'},
         'scenes':[{'nodes':[0]}],'scene':0,'nodes':[node],
         'meshes':[{'name':name,'primitives':[]}],
         'textures':[],'images':[],'materials':[],'accessors':[],'bufferViews':[]}
    buf=bytearray()
    def block(raw):
        buf.extend(bytes(-len(buf)%4))
        doc['bufferViews'].append(dict(buffer=0,byteOffset=len(buf),byteLength=len(raw)))
        buf.extend(raw)
        return len(doc['bufferViews'])-1
    def accessor(values,typ):
        raw=values.astype('<I' if typ=='SCALAR' else '<f')
        item=dict(bufferView=block(raw.tobytes()),componentType=5125 if typ=='SCALAR' else 5126,type=typ,count=len(raw))
        if typ=='VEC3': item.update(min=raw.min(0).tolist(),max=raw.max(0).tolist())
        doc['accessors'].append(item)
        return len(doc['accessors'])-1
    def texture(tex,suffix):
        path=root/'Textures'/(tex+'_'+suffix+'.jpg')
        image=Image.open(path)
        image.thumbnail((512,512),Image.Resampling.LANCZOS)
        out=io.BytesIO()
        image.save(out,'JPEG',quality=91)
        index=len(doc['images'])
        doc['images'].append(dict(bufferView=block(out.getvalue()),mimeType='image/jpeg'))
        doc['textures'].append(dict(source=index))
        return {'index':index}
    count=0
    for key,faces in data.items():
        rgb,metal,rough,*extra=palette[key]
        pbr=dict(baseColorFactor=list(rgb)+[1],metallicFactor=metal,roughnessFactor=rough)
        mat=dict(name=key,pbrMetallicRoughness=pbr,doubleSided=key=='canvas')
        if extra and extra[0]:
            pbr['baseColorTexture']=texture(extra[0],'a')
            if (root/'Textures'/(extra[0]+'_n.jpg')).exists():
                mat['normalTexture']=texture(extra[0],'n')
        if len(extra)>1:mat['emissiveFactor']=extra[1]
        f=(np.array(faces)-low)*scale-np.array([size[0]/2,0,size[2]/2])
        # Drop zero-area triangles at lathe poles.
        tris=f[:,[0,1,2,0,2,3]].reshape(-1,3,3)
        normal=np.cross(tris[:,1]-tris[:,0],tris[:,2]-tris[:,0])
        keep=np.linalg.norm(normal,axis=1)>1e-13
        tris=tris[keep];normal=normal[keep];normal/=np.linalg.norm(normal,axis=1)[:,None]
        pos=tris.reshape(-1,3)
        uv=np.empty((len(tris),3,2))
        dominant=np.argmax(np.abs(normal),axis=1)
        for axis,indices in enumerate([[2,1],[0,2],[0,1]]):
            uv[dominant==axis]=tris[dominant==axis][:,:,indices]
        uv=uv.reshape(-1,2)/min(2,max(size)*.75)
        assert np.isfinite(pos).all() and np.isfinite(normal).all() and len(tris)
        # Share identical vertices only when their surface normals and UVs agree.
        packed=np.column_stack((pos,normal.repeat(3,axis=0),uv)).astype('<f')
        verts,order=np.unique(packed,axis=0,return_inverse=True)
        order=order.reshape(-1)
        attrs=dict(POSITION=accessor(verts[:,:3],'VEC3'),NORMAL=accessor(verts[:,3:6],'VEC3'),TEXCOORD_0=accessor(verts[:,6:],'VEC2'))
        doc['meshes'][0]['primitives'].append(dict(indices=accessor(order,'SCALAR'),material=len(doc['materials']),attributes=attrs))
        doc['materials'].append(mat)
        count+=len(tris)
    if not doc['textures']: del doc['textures'],doc['images']
    buf.extend(bytes(-len(buf)%4))
    doc['buffers']=[dict(byteLength=len(buf))]
    meta=json.dumps(doc,separators=(',',':')).encode()
    meta+=b' '*(-len(meta)%4)
    raw=struct.pack('<4sIII4s',b'glTF',2,28+len(meta)+len(buf),len(meta),b'JSON')+meta+struct.pack('<I4s',len(buf),b'BIN\0')+buf
    (root/'Models'/(name+'.glb.bytes')).write_bytes(raw)
    print(name,count,len(raw),flush=True)
    data.clear()

def rotate_y(fn,angle,offset=(0,0,0)):
    old={k:len(v) for k,v in data.items()}
    fn()
    rot=np.array([(cos(angle),0,-sin(angle)),(0,1,0),(sin(angle),0,cos(angle))])
    for k,v in data.items():
        start=old.get(k,0)
        if len(v)>start:
            v[start:]=list(np.matmul(np.array(v[start:]),rot)+offset)

def tower():
    # Each face is real masonry and a separate stopped dial, not a projection.
    box('stone',0,5.4,0,4.0,10.8,4.0)
    for a in range(4):
        def clock():
            for i in range(17):
                box('lime',1.89,.29+.535*i,1.995,.45 if i%2==0 else .31,.51,.18)
            for y in [2.38,5.8,8.84]:
                box('ebony',0,y,2.014,.55,1.33,.06)
                for x in [-.31,0,.31]:
                    box('lime',x,y,2.065,.086,1.41,.105)
                for h in [-.71,.7]:
                    box('lime',0,y+h,2.066,.79,.105,.19)
                for h in [-.27,.22]:
                    box('iron',0,y+h,2.056,.64,.05,.06)
            if a==0: box('stone',0,12.91,0,4.16,4.02,4.16)
            cy=12.88
            circle('verdigris',0,cy,2.13,1.84,.15,n=64)
            circle('opal',0,cy,2.223,1.65,.055,n=64)
            ring('gold',0,cy,2.245,1.69,.073,60)
            ring('iron',0,cy,2.239,1.14,.026,60)
            for i in range(60):
                angle=tau*i/60
                def mark(r,z=2.265):
                    return (sin(angle)*r,cy+cos(angle)*r,z)
                beam('ebony',mark(1.19 if i%5==0 else 1.46),mark(1.59),.105 if i%5==0 else .035,.035)
                if i%5==0:
                    circle('brass',*mark(1.038),.055,.032,n=8)
            for minute,length,w,z in [(15+17/12,1.02,.114,2.304),(17,1.42,.066,2.361)]:
                angle=tau*minute/60
                beam('ebony',mark(-.25,z),mark(length,z),w,.043)
            circle('gold',0,cy,2.41,.133,.094,n=16)
            for x in [-1.81,1.81]:
                for y in [11.27,14.54]:
                    circle('gold',x,y,2.13,.106,.095,n=12)
        rotate_y(clock,a*pi/2)
    for y,w,h,mat in [(0.28,4.8,.56,'stone'),(.61,4.48,.11,'lime'),(7.12,4.23,.23,'lime'),(10.49,4.3,.18,'stone'),(10.79,4.6,.38,'lime'),(15,4.65,.31,'lime'),(15.29,4.92,.27,'verdigris')]:
        box(mat,0,y,0,w,h,w)
    # Copper mansard with a central lantern and a needle finial.
    for i in range(4):
        def roof():
            quad('roof',(-2.45,15.38,2.45),(2.45,15.38,2.45),(.72,17.4,.72),(-.72,17.4,.72))
            beam('verdigris',(2.45,15.38,2.45),(.72,17.4,.72),.09)
            for x in [-.58,0,.58]: box('iron',x,17.83,.61,.095,.94,.095)
        rotate_y(roof,i*pi/2)
    box('amber',0,17.8,0,1.15,.97,1.15)
    lathe('verdigris',0,18.28,0,[(1,0),(.95,.09),(.4,.39),(.11,.82),(.047,1.53),(0,1.9)],12)
    export('saat_kulesi',(4.92,17.987,4.92))

def chapel():
    # Stone apse panel set against a wall in the playable chapel.
    box('stone',0,1.26,0,5.03,2.52,1.92)
    for sign in [-1,1]:
        quad('stone',(-sign*2.515,2.52,sign*.96),(sign*2.515,2.52,sign*.96),(0,4.12,sign*.96),(0,4.12,sign*.96))
        beam('roof',(sign*2.68,2.42,0),(0,4.18,0),.16,2.38)
        for z in [-1.19,1.19]:
            beam('lime',(sign*2.68,2.42,z),(0,4.18,z),.1,.1)
        for x in [-2.28,-.76,.76,2.28]:
            box('stone',x,1.2,sign*1.03,.32,2.4,.39)
            for h,w in [(.2,.46),(.44,.4),(2.21,.42),(2.35,.46)]:
                box('lime',x,h,sign*1.03,w,.115,w)
    for side in [0,pi]:
        def glass():
            for x in [-1.52,0,1.52]:
                cy=2.25 if x==0 else 1.88
                box('ebony',x,.5*(cy+.46),.985,1,cy-.46,.07)
                circle('ebony',x,cy,.985,.5,.07)
                for w in [-1,1]:
                    box('lime',x+w*.5,(cy+.4)*.5,1.031,.11,cy-.4,.125)
                arc('lime',x,cy,1.031,.5,.5,.117,0,pi)
                box('lime',x,.423,1.02,1.23,.12,.25)
                for i in range(5):
                    for j in range(10):
                        u=(i-2)*.178
                        v=.575+j*.207
                        if v>cy and (v-cy)**2+u*u>.136:continue
                        m='amber' if i==2 or j==4 else ('blue','sea','red')[(i+j)%3]
                        box(m,x+u,v,1.034,.155,.179,.025)
            circle('blue',0,3.29,.975,.316,.07)
            ring('lime',0,3.29,1.033,.335,.057)
            for j in range(8):
                a=j*pi/4
                beam('brass',(0,3.29,1.034),(.29*cos(a),3.29+.29*sin(a),1.034),.027)
        rotate_y(glass,side)
    export('sapel',(5.2,4.28,2.39))

def ship():
    # Broadside along X. Hull stations narrow into the stem and rise at both ends.
    def station(u,v,sign):
        x=12.9*u+(abs(u)**8)*u*v*.82
        w=(1-abs(u)**(2.7 if u>0 else 4.6))**.54
        w+=.43*max(0,-u)**8+.018
        sheer=2.1*max(0,-u)**4+.93*max(0,u)**4
        h=.46*u*u+(4.5+sheer)*v
        z=(3.0*w)*(.087+.96*sin(v*1.97)**.7)
        return np.array([x,h,z*sign])
    for side in [-1,1]:
        for i in range(34):
            a=i/17-1;b=(i+1)/17-1
            for j in range(12):
                c=j/12;d=(j+1)/12
                q=[station(a,c,side),station(b,c,side),station(b,d,side),station(a,d,side)]
                quad('hull' if j not in [8,11] else 'oak',*(q if side==1 else q[::-1]))
            for v in [.53,.74,.97,1]:
                beam('gold' if v==.97 else 'walnut',station(a,v,side),station(b,v,side),.083)
            high=np.array([0,.64,0])
            beam('oak',station(a,1,side),station(a,1,side)+high,.084)
            beam('oak',station(a,1,side)+high,station(b,1,side)+high,.083)
            if side==1:
                quad('oak',station(a,1,-1),station(a,1,1),station(b,1,1),station(b,1,-1))
                quad('walnut',station(a,0,-1),station(b,0,-1),station(b,0,1),station(a,0,1))
        for j in range(12):
            a=j/12;b=(j+1)/12
            q=[station(side,a,-1),station(side,b,-1),station(side,b,1),station(side,a,1)]
            quad('oak',*(q if side==1 else q[::-1]))
        for i in range(-12,13,2):
            x,y,z=station(i/15,.63,side)
            box('ebony',x,y,z,.76,.69,.27)
            beam('iron',(x,y,z),(x,y,z+side*.61),.226)
        for i in range(5):
            x,y,z=station(-.98+i*.045,.885,side)
            box('amber',x,y,z,.42,.7,.15)
    # Mast bands, crow's nests, shrouds, ratlines and bellied square sails.
    for x,top,span in [(-8,14.8,4.7),(-.2,19.28,6.3),(7.9,16.45,5.15)]:
        bottom=5.3
        lathe('oak',x,4.4,0,[(.27,0),(.197,top-7),(.084,top-4.4),(0,top-4.4)],12)
        for y in np.arange(6,top,2.14):
            circle('iron',x,y,0,.238,.13,False,12)
        nest=top-4.52
        lathe('walnut',x,nest,0,[(.19,0),(.86,.4),(.88,.73),(.74,.73),(.74,.5),(0,.5)],16)
        for side in [-1,1]:
            for shift in [-1.24,-.62,0,.62,1.24]:
                beam('rope',(x+shift,bottom,side*2.6),(x,nest+.3,0),.044)
            for t in np.arange(.042,.93,.061):
                y=bottom+(nest+.3-bottom)*t
                beam('rope',(x-1.24*(1-t),y,side*2.6*(1-t)),(x+1.24*(1-t),y,side*2.6*(1-t)),.033)
        for level,(y,low,width) in enumerate([(nest-.32,6.16,span),(top-.62,nest+.95,.69*span)]):
            def fabric(u,v):
                # Light twist opens the sail to viewers off either broadside.
                a=(u-.5)*width*(1-.21*v)
                return (x+.3+.68*a+.79*sin(pi*v)*sin(pi*u),y-(y-low)*v-.51*v*sin(pi*u),.81*a)
            beam('oak',fabric(-.075,0),fabric(1.075,0),.13)
            for a in [0,1]:
                beam('rope',fabric(a,0),(x,top,0),.045)
                beam('rope',fabric(a,1),(x-1.45,5.1,(a-.5)*4.7),.046)
            for i in range(16):
                for j in range(10):
                    if (i+7*level+int(x))%17==4 and j>=8:continue
                    u=i/16;v=j/10
                    quad('canvas',fabric(u,v),fabric(u+1/16,v),fabric(u+1/16,v+.1),fabric(u,v+.1))
                if i%4==0:
                    for j in range(10):
                        beam('rope',fabric(i/16,j/10),fabric(i/16,(j+1)/10),.029)
    for p,q in [((-13.7,6.9,0),(-8,14.7,0)),((-8,14.7,0),(-.2,19.25,0)),((-.2,19.25,0),(7.9,16.4,0)),((7.9,16.4,0),(16.5,8,0)),((7.9,12,0),(16.5,8,0))]:
        beam('rope',p,q,.048)
    beam('oak',(11,4,0),(16.5,8,0),.28)
    for side in [-1,1]:
        beam('rope',(11.3,4.5,1.6*side),(16.5,8,0),.052)
    export('kalyon',(30,17.092,6.37))

def keepsakes():
    # Wind-up box. Separate comb teeth, pinned cylinder, key and hinged lid.
    box('walnut',0,.062,0,.25,.116,.157)
    box('ebony',0,.121,0,.224,.008,.138)
    for h in (.015,.093,.114):
        box('gold',0,h,0,.251,.004,.159)
    for s in [-1,1]:
        for z in [-.073,.073]:
            box('gold',s*.118,.061,z,.012,.116,.011)
            circle('ebony',s*.109,.006,z*.86,.009,.012,False)
        box('gold',s*.084,.124,-.065,.046,.013,.02)
    for h in (.131,.292):
        box('gold',0,h,-.072,.249,.007,.012)
    box('walnut',0,.211,-.072,.248,.163,.011)
    for s in [-1,1]:box('gold',s*.117,.21,-.064,.007,.16,.008)
    ring('brass',0,.21,-.063,.062,.003)
    for j in range(24):
        a=j*tau/24
        beam('gold',(.05*cos(a),.21+.05*sin(a),-.062),(.058*cos(a),.21+.058*sin(a),-.062),.0016)
    # compass rose and Vera's waves in marquetry
    for j in range(8):
        a=j*tau/8
        beam('gold',(0,.21,-.061),(.043*cos(a),.21+.043*sin(a),-.061),.003)
    for x in np.linspace(-.073,.073,22):
        beam('iron',(x,.125,.06),(x,.14,.019),.0041,.0015)
        beam('brass',(x,.149,-.031),(x,.149,.013),.008)
    for i in range(30):
        a=i*tau/30
        beam('gold',(-.079,.148+.019*sin(a),-.009+.019*cos(a)),(.079,.148+.019*sin(a),-.009+.019*cos(a)),.0044)
        circle('ebony',.066*sin(7*a),.148+.021*sin(a),-.009+.021*cos(a),.0019,.003,n=8)
    box('brass',0,.077,.08,.039,.038,.006)
    circle('ebony',0,.078,.084,.004,.002)
    ring('gold',0,.075,.09,.011,.002)
    export('muzik_kutusu',(.251,.3,.159))

    # Cameo and individual chain links.
    for j in range(64):
        a=j*tau/64
        ring('gold',.087*cos(a),.139+.075*sin(a),0,.0055,.0014,12,front=j%2==0)
    ring('gold',0,.065,0,.008,.002)
    circle('gold',0,.031,0,.031,.009)
    circle('sea',0,.031,.005,.026,.004)
    ring('gold',0,.031,.007,.027,.002)
    for s in [-1,1]: beam('gold',(s*.012,.044,.01),(0,.018,.01),.004)
    export('kolye',(.185,.22,.016))

    # Pocket watch with crown and hands stopped at 03:17.
    circle('gold',0,0,0,.039,.014)
    circle('opal',0,0,.008,.034,.001)
    ring('brass',0,0,.009,.035,.002)
    for n in range(60):
        a=tau*n/60
        pos=lambda r:(r*sin(a),r*cos(a),.009)
        beam('ebony',pos(.026 if n%5==0 else .030),pos(.032),.0015 if n%5==0 else .00055)
    for val,length in [(17,.028),(16.416,.019)]:
        a=val*tau/60
        beam('iron',(0,0,.01),(length*sin(a),length*cos(a),.01),.002)
    circle('red',0,0,.011,.002,.002,n=16)
    beam('gold',(.037,0,0),(.044,0,0),.005)
    ring('gold',.051,0,0,.009,.002)
    export('cep_saati',(.103,.082,.02))

    # Cassette recorder with mechanical transport keys, twin spools and speaker grille.
    box('ebony',0,.061,0,.30,.122,.114)
    box('iron',-.056,.067,.058,.158,.088,.007)
    box('ebony',-.056,.067,.063,.148,.075,.004)
    for x in [-.091,-.022]:
        circle('walnut',x,.066,.066,.029,.002)
        circle('opal',x,.066,.068,.012,.003)
        for j in range(6):
            a=j*tau/6
            circle('ebony',x+.007*cos(a),.066+.007*sin(a),.070,.002,.001,n=10)
    for j in range(15):box('iron',.086,.024+j*.006,.059,.094,.002,.004)
    for j in range(6):box('red' if j==5 else 'iron',-.125+j*.034,.127,.031,.028,.013,.047)
    for x in [.085,.12]:circle('iron',x,.128,.03,.013,.012,False)
    export('kasetcalar',(.3,.133,.123))

    # Weatherproof camera housing and lens.
    box('iron',0,.023,0,.049,.046,.083)
    box('ebony',0,.047,.004,.031,.012,.057)
    for radius,z,material in [(.022,.044,'ebony'),(.021,.05,'iron'),(.017,.057,'blue')]:
        circle(material,0,.024,z,radius,.007)
    circle('flame',.014,.044,.044,.0017,.003,n=12)
    export('kask_kamerasi',(.05,.053,.105))

    # A mounted lens with nested brass retaining rings and pivot screws.
    circle('brass',0,.018,0,.119,.036,False)
    circle('gold',0,.044,0,.085,.019,False)
    circle('brass',0,.12,0,.025,.17,False)
    circle('sea',0,.41,0,.186,.015)
    for r in [.183,.196,.206]:ring('gold',0,.41,0,r,.009,72)
    for j in range(12):
        a=j*tau/12
        circle('iron',.195*cos(a),.41+.195*sin(a),.011,.006,.006,n=10)
    export('mercek',(.425,.62,.239))

    # Traditional lantern with glass guard, flame, chimney and hanging loop.
    lathe('iron',0,0,0,[(0,0),(.089,0),(.083,.037),(.059,.072),(.049,.08),(0,.08)])
    lathe('flame',0,0,0,[(0,.075),(.052,.079),(.064,.12),(.048,.229),(.039,.249),(0,.25)])
    lathe('iron',0,0,0,[(0,.24),(.074,.24),(.074,.249),(.042,.269),(.035,.31),(.05,.318),(0,.327)])
    for s in [-1,1]:
        beam('iron',(s*.056,.049,0),(s*.095,.093,0),.014)
        beam('iron',(s*.095,.093,0),(s*.095,.253,0),.014)
        beam('iron',(s*.095,.253,0),(s*.042,.28,0),.014)
        for v in [-1,1]:beam('iron',(s*.04,.075,v*.058),(-s*.046,.245,v*.058),.004)
    arc('iron',0,.24,0,.107,.21,.007,0,pi)
    export('fener',(.232,.45,.179))

if __name__=='__main__':
    tower()
    chapel()
    ship()
    keepsakes()
