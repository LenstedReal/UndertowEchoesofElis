"""Undertow shipyard. Run after harbour_models.py with numpy and Pillow.
Retains animated submeshes and the original layout of multi-part props.
"""
import io
import json
import struct
from functools import lru_cache
import numpy as np
from PIL import Image, ImageFilter
from math import sin,cos,pi,tau
from harbour_models import root,box,lathe,circle,arc,ring,export,beam,palette

def forge():
    # Hollow cast bell, knuckle, incised trim, crown and suspended clapper.
    lathe('gold',0,0,0,[(.134,.04),(.145,.047),(.145,.055),(.138,.059),
        (.11,.09),(.09,.14),(.082,.22),(.079,.266),(.067,.289),(.03,.3),
        (0,.3),(0,.276),(.06,.259),(.065,.20),(.08,.118),(.113,.059),(.134,.04)],48)
    for r,y in [(.136,.06),(.117,.08),(.084,.20),(.081,.251)]:
        ring('brass',0,y,0,r,.003,front=False)
    lathe('iron',0,0,0,[(0,0),(.012,.004),(.024,.019),(.023,.035),(.008,.049),(.008,.28)])
    ring('gold',0,.339,0,.047,.013)
    for i in range(24):
        a=tau*i/24
        beam('verdigris',(.086*cos(a),.18,.086*sin(a)),(.086*cos(a),.194,.086*sin(a)),.005)
    export('can',(.275,.45,.257))

    # Tapered square nail with a forged, chamfered head.
    lathe('iron',0,0,0,[(0,0),(.008,.079),(.011,.29),(.025,.298),(.025,.315),(.02,.32),(0,.32)],8)
    for y in [.242,.26,.278]:
        ring('verdigris',0,y,0,.0107,.001,12,False)
    export('civi',(.05,.32,.05))

    # Boat hook with a spliced rope grip, collar pins and upturned tip.
    beam('oak',(-.74,0,0),(.38,0,0),.05)
    for i in range(23):
        x=-.722+i*.011
        box('rope',x,0,0,.009,.057,.057)
    box('iron',.385,0,0,.168,.063,.063)
    for x in [.325,.396,.44]:
        circle('brass',x,0,0,.012,.072,n=12)
    arc('iron',.545,-.16,0,.182,.16,.038,pi*1.35,pi*2.67,32)
    beam('iron',(.435,0,0),(.476,-.023,0),.046)
    beam('iron',(.462,-.304,0),(.424,-.253,0),.026)
    export('kanca',(1.5,.35,.083))

    # Portable VHF. Recessed grille, paddle, back clip and control panel.
    box('ebony',0,.09,0,.06,.18,.04)
    for s in (-1,1):
        box('iron',s*.027,.09,0,.006,.176,.044)
        for y in (.01,.171):
            circle('brass',s*.027,y,.022,.0018,.002,n=10)
        lathe('ebony',s*.016,0,0,[(.009,.179),(.009,.191),(.007,.193),(0,.193)])
        ring('iron',s*.016,.189,0,.009,.0008,16,False)
    lathe('ebony',-.016,0,0,[(.006,.192),(.004,.21),(.002,.368),(0,.37)])
    box('iron',0,.106,-.024,.025,.121,.007)
    box('red',.031,.138,0,.005,.028,.016)
    box('iron',0,.14,.021,.046,.029,.003)
    box('sea',0,.14,.023,.041,.023,.002)
    for i in range(5):
        box('opal',-.017+.003*i,.135+i*.001,.024,.0018,.003+.002*i,.0005)
    for row in range(2):
        for col in range(4):
            x=(col-1.5)*.011
            box('red' if row==1 and not col else 'iron',x,.1+row*.012,.022,.008,.008,.003)
    for j in range(11):
        box('iron',0,.019+j*.006,.021,.042,.002,.002)
    export('el_telsizi',(.065,.37,.052))

    # Marine chronometer with crown and pierced strap.
    box('walnut',0,0,0,.018,.204,.004)
    for i in range(6):
        circle('ebony',0,.046+.009*i,.0021,.0014,.0005,n=10)
    for s in [-1,1]:
        box('iron',s*.009,-.096,0,.002,.016,.005)
        box('brass',0,s*.021,0,.022,.003,.005)
        for j in range(34):box('rope',s*.007,.026+j*.002,.002,.0006,.0012,.0005)
    box('iron',0,-.103,0,.02,.002,.005)
    circle('iron',0,0,0,.019,.011,n=48)
    ring('brass',0,0,.0055,.017,.0015)
    circle('opal',0,0,.006,.0158,.001,n=48)
    for j in range(60):
        a=tau*j/60
        r=.012 if j%5==0 else .014
        beam('ebony',(.015*cos(a),.015*sin(a),.0066),(r*cos(a),r*sin(a),.0066),.00042)
    for x,y,z,w,mat in [(.009,.004,.007,.001,'ebony'),(-.005,.011,.0075,.0007,'ebony'),(.013,-.004,.008,.0003,'red')]:
        beam(mat,(0,0,z),(x,y,z),w)
    circle('brass',0,0,.008,.0015,.002,n=16)
    box('iron',.02,0,0,.004,.005,.006)
    export('kol_saati',(.041,.204,.015))

    # Captain's writing desk, quadrant drawers, handles and chart shelf.
    for s in [-1,1]:
        for t in [-1,1]:
            lathe('walnut',s*.77,0,t*.27,[(.07,0),(.074,.065),(.047,.09),(.052,.17),(.06,.19),(.057,.79)],12)
        box('oak',s*.599,.53,0,.478,.55,.636)
        for j in range(3):
            y=.354+j*.176
            box('walnut',s*.599,y,.329,.437,.16,.038)
            box('oak',s*.599,y,.348,.406,.133,.009)
            circle('gold',s*.599,y,.369,.027,.039,n=16)
            ring('brass',s*.599,y-.022,.393,.032,.005,n=18)
        box('walnut',s*.887,1.066,-.224,.026,.545,.218)
    for y in [.796,.84,1.16,1.36]:
        box('walnut',0,y,-.229 if y>1 else 0,1.8,.04,.241 if y>1 else .73)
    box('oak',0,1.1,-.336,1.78,.5,.025)
    for j in range(6):
        box('walnut',-.72+j*.29,1.257,-.225,.02,.166,.21)
    box('opal',.155,.862,.092,.454,.006,.29)
    lathe('ebony',-.644,.86,.125,[(0,0),(.052,0),(.045,.081),(.025,.095),(.025,.116),(0,.116)],16)
    beam('opal',(-.644,.95,.125),(-.8,1.24,.13),.008)
    export('kaptan_masasi',(1.8,1.37,.766))

    # Round mirror and handle. Preserve head mounting pivot via ModelLib.
    circle('walnut',0,.47,0,.235,.063,n=64)
    circle('sea',0,.47,.032,.21,.005,n=64)
    ring('gold',0,.47,.035,.222,.016,64)
    ring('brass',0,.47,.038,.202,.004,64)
    lathe('gold',0,0,0,[(0,0),(.034,.012),(.04,.031),(.023,.045),(.032,.206),(.068,.242),(.068,.254),(0,.254)])
    for j in range(12):
        a=tau*j/12
        circle('verdigris',.222*cos(a),.47+.222*sin(a),.051,.011,.007,n=12)
    export('ayna',(.48,.72,.098))

    # Temple flutes and stepped plinth. Recessed joints break the wet highlights.
    lathe('stone',0,0,0,[(0,0),(.474,0),(.474,.15),(.43,.17),(.4,.24),(.37,.25),(.34,.34),(.31,.43),(.276,3.63),(.33,3.7),(.40,3.88),(.47,3.96),(.47,4.15),(0,4.15)],36)
    for y,r in [(.29,.36),(.39,.324),(3.68,.316),(3.93,.448)]:
        ring('gold',0,y,0,r,.018,36,False)
    for k in range(18):
        a=tau*k/18
        beam('stone',(.302*cos(a),.414,.302*sin(a)),(.271*cos(a),3.65,.271*sin(a)),.035)
    export('tapinak_sutun',(.95,4.15,.95))
    for y,r,h in [(.078,.35,.156),(.18,.324,.06),(.65,.27,.89),(1.105,.305,.061),(1.167,.35,.066)]:
        box('stone',0,y,0,r*2,h,r*2)
    for s in [-1,1]:
        for t in [-1,1]:
            lathe('gold',s*.25,0,t*.25,[(.042,.203),(.035,.241),(.022,.25),(.022,1.027),(.035,1.039),(.042,1.085)],12)
        for y in [.316,.949]:
            box('brass',0,y,s*.27,.475,.013,.015)
    export('kaide',(.7,1.2,.7))

# glTF expects linear B metal, G roughness. Unity mask files store R metal,
# G AO, B detail, A smoothness. Bake AO lightly into the albedo because
# the runtime GLB reader does not otherwise import glTF occlusion.
material_sets = {
    'tahta':'wood_raw','govde':'wood_hull','demir':'iron','pas':'iron',
    'pirinc':'brass','bronz':'brass','gumus':'iron','halat':'rope',
    'yelken':'sail','kagit':'paper','elbise':'cloth','tapinak':'temple_stone',
    'tas':'stone_blocks','siva':'plaster','kayrak':'temple_floor',
}
def encode(image):
    f=io.BytesIO()
    image.save(f,'JPEG',quality=94,subsampling=0)
    return f.getvalue()

@lru_cache(None)
def bake(key):
    def load(suffix):
        with Image.open(root/'Textures'/(key+suffix)) as im:
            return np.array(im.resize((1024,1024),Image.Resampling.LANCZOS),dtype=np.float32)
    mask=load('_m.png')
    albedo=load('_a.jpg')[:,:,:3]
    albedo*=.55+.45*mask[:,:,1:2]/255
    metal=mask[:,:,0]
    rough=np.clip(255-mask[:,:,3],68,247)
    mr=np.stack([mask[:,:,1],rough,metal],axis=-1)
    normal=load('_n.jpg')[:,:,:3]
    return [encode(Image.fromarray(x.astype(np.uint8))) for x in (albedo,normal,mr)]

def sharpen_relief(rgb):
    # A shallow, high-pass height field follows actual sculpted details
    # while avoiding false slopes across the outer silhouette.
    grey=rgb.convert('L')
    height=np.asarray(grey.filter(ImageFilter.GaussianBlur(.95)),dtype=float)-np.asarray(grey.filter(ImageFilter.GaussianBlur(5.5)),dtype=float)
    dy,dx=np.gradient(height/64)
    if 'A' in rgb.getbands():
        inside=np.asarray(rgb.getchannel('A').filter(ImageFilter.MinFilter(5)))>150
        dx[~inside]=0
        dy[~inside]=0
    n=np.stack([-dx,dy,np.ones_like(dx)],axis=-1)
    n/=np.linalg.norm(n,axis=-1,keepdims=True)
    return encode(Image.fromarray((127.5*(1+n)).astype(np.uint8)))

def refit(path):
    raw=path.read_bytes()
    size=struct.unpack_from('<I',raw,12)[0]
    d=json.loads(raw[20:20+size])
    if d['asset'].get('extras',{}).get('shipyard'):return
    views=d['bufferViews']
    parts=[raw[28+size+v.get('byteOffset',0):28+size+v.get('byteOffset',0)+v['byteLength']] for v in views]
    count=0
    def view(t):
        return d['images'][d['textures'][t['index']]['source']]
    def assign(container,tag,content):
        nonlocal count
        if tag not in container:
            idx=len(d.setdefault('textures',[]))
            container[tag]={'index':idx}
            d['textures'].append({'source':len(d.setdefault('images',[]))})
            d['images'].append({'bufferView':len(views)})
            views.append({'buffer':0})
            parts.append(b'')
        img=view(container[tag])
        img['mimeType']='image/jpeg'
        parts[img['bufferView']]=content
        count+=1
    for mat in d['materials']:
        m=mat['name']
        p=mat['pbrMetallicRoughness']
        if m in material_sets:
            key=material_sets[m]
            if m=='tas' and path.name.startswith('parke'):key='cobble'
            if m=='tahta' and path.name.startswith(('guverte','ambar','govde_')):key='wood_planks'
            if m=='tahta' and path.name.startswith(('dolap','raf','ranza','masa','sandalye','kursu')):key='wood_dark'
            a,n,mr=bake(key)
            if m not in ('elbise','gumus'):
                assign(p,'baseColorTexture',a)
            assign(mat,'normalTexture',n)
            assign(p,'metallicRoughnessTexture',mr)
            p['roughnessFactor']=1
            if m in ('demir','pas','gumus','pirinc','bronz'):
                p['metallicFactor']=.48 if m=='pas' else .9
            if m=='pas':p['baseColorFactor']=[.87,.454,.241,1]
        elif m in ('daniel_gomlek','daniel_pantolon','kaucuk_sari','plastik_siyah','deri'):
            # Retain the painted wardrobe, weave a second-scale normal into it.
            if m=='deri' and path.name.startswith('karakter'):continue
            textile=m.startswith('daniel')
            _,normal,mr=bake('cloth' if textile else 'paper')
            assign(mat,'normalTexture',normal)
            assign(p,'metallicRoughnessTexture',mr)
            p['roughnessFactor']=.94 if textile else .55
            p['metallicFactor']=0
            mat.setdefault('normalTexture',{})['scale']=.55
        elif m.startswith(('img_','imgb_','harita_doku','kagit_not','kagit_mektup')):
            img=view(p['baseColorTexture'])
            with Image.open(io.BytesIO(parts[img['bufferView']])) as picture:
                assign(mat,'normalTexture',sharpen_relief(picture))
    if not count:
        print('unchanged',path.name)
        return
    binary=bytearray()
    for v,chunk in zip(views,parts,strict=True):
        v['byteOffset']=len(binary)
        v['byteLength']=len(chunk)
        binary.extend(chunk)
        binary.extend(bytes(-len(binary)%4))
    d['buffers'][0]['byteLength']=len(binary)
    d['asset'].setdefault('extras',{})['shipyard']=1
    meta=json.dumps(d,separators=(',',':')).encode()
    meta+=b' '*(-len(meta)%4)
    blob=struct.pack('<4sIII4s',b'glTF',2,28+len(meta)+len(binary),len(meta),b'JSON')+meta+struct.pack('<I4s',len(binary),b'BIN\0')+binary
    path.write_bytes(blob)
    print(path.name,count,len(blob),flush=True)

if __name__=='__main__':
    forge()
    for path in sorted((root/'Models').glob('*.glb.bytes')):
        if path.name.startswith('karakter') and not path.name.startswith('karakter_daniel_genc'): continue
        with path.open('rb') as f:
            size=struct.unpack_from('<I',f.read(20),12)[0]
            if json.loads(f.read(size))['asset'].get('generator')=='Undertow Harbour': continue
        refit(path)
