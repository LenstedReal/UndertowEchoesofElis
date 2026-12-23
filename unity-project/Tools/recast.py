"""Blender background script. Use the CC-BY Reom head for close-up actors.
Run with blender --disable-autoexec -b /path/to/reom/char.blend -P Tools/recast.py.
The sibling textures/4K directory must include Reom base colour JPEG files.
"""
import bpy,struct,math,json
from pathlib import Path
root=Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow/Models'
tex=Path(bpy.data.filepath).parent/'textures/4K'
ob=bpy.data.objects['cm_reom']
ob.modifiers.clear()
mod=ob.modifiers.new('Portrait','SUBSURF')
mod.levels=1
bpy.context.view_layer.update()
mesh=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
mesh.calc_loop_triangles()
geom={}
for t in mesh.loop_triangles:
    mat=t.material_index
    if mat not in [0,3,7,8,9,10]:continue
    if min(mesh.vertices[i].co.z for i in t.vertices)<1.566:continue
    rows,indices,seen=geom.setdefault(mat,([],[],{}))
    for n,j in zip(t.vertices,t.loops):
        v=mesh.vertices[n]
        uv=tuple(mesh.uv_layers.active.data[j].uv)
        if (n,uv) not in seen:
            seen[n,uv]=len(rows)
            rows.append((tuple(v.co),tuple(v.normal),uv))
        indices.append(seen[n,uv])

def build(who,width,chin,shade,part):
    f=root/('karakter_'+who+'.glb.bytes')
    raw=f.read_bytes()
    n=struct.unpack_from('<I',raw,12)[0]
    doc=json.loads(raw[20:20+n])
    if doc['asset'].get('extras',{}).get('portrait'):return
    buf=bytearray(raw[28+n:])
    views=doc['bufferViews']
    acc=doc['accessors']
    def offset(a):
        return views[a['bufferView']].get('byteOffset',0)+a.get('byteOffset',0)
    def block(data):
        buf.extend(b'\0'*(-len(buf)%4))
        views.append(dict(buffer=0,byteOffset=len(buf),byteLength=len(data)))
        buf.extend(data)
        return len(views)-1
    def accessor(data,fmt='f',position=False):
        size=len(data[0])
        code=fmt*size
        blob=b''.join(struct.pack('<'+code,*row) for row in data)
        a=dict(bufferView=block(blob),componentType=dict(f=5126,H=5123,I=5125)[fmt],
               count=len(data),type=['','SCALAR','VEC2','VEC3','VEC4'][size])
        if position:a.update(min=list(map(min,zip(*data))),max=list(map(max,zip(*data))))
        acc.append(a)
        return len(acc)-1
    prim=doc['meshes'][0]['primitives']
    assert prim[1]['material']==1
    eye=acc[prim[1]['attributes']['POSITION']]
    y0=(eye['min'][1]+eye['max'][1])*.5
    z0=eye['max'][2]-.008
    body=prim[0]
    orig=acc[body['attributes']['POSITION']]
    sy=(orig['max'][1]-y0)/.125
    cut=y0-.123*chin
    vertex=[struct.unpack_from('<fff',buf,offset(orig)+i*12) for i in range(orig['count'])]
    idx=acc[body['indices']]
    it='I' if idx['componentType']==5125 else 'H'
    ids=struct.unpack_from('<'+str(idx['count'])+it,buf,offset(idx))
    body['indices']=accessor([(k,) for j in range(0,len(ids),3)
         if min(vertex[i][1] for i in ids[j:j+3])<cut for k in ids[j:j+3]],'I')
    # Original eyes, lashes, mouth belong to the discarded head.
    prim[1:10]=[]
    head=doc['skins'][0]['joints'].index(next(i for i,x in enumerate(doc['nodes']) if x['name']=='head'))
    for mat,(rows,ids,_) in geom.items():
        positions=[];normals=[];uv=[]
        for (x,y,z),(nx,ny,nz),(u,v) in rows:
            rel=z-1.709
            sy0=chin if rel<0 else sy
            jaw=max(0,min(1,(-rel-.022)/.08))
            neck=max(0,min(1,(-rel-.09)/.04))
            x=(x-.001)*width*(1+part*jaw*.085)
            depth=z0+(-y-.007)*width
            depth-=neck*width*.011
            positions.append((x,y0+sy0*rel,depth))
            normals.append((nx,nz,-ny))
            uv.append((u%1,1-v%1))
        c=len(rows)
        attrs=dict(POSITION=accessor(positions,position=True),NORMAL=accessor(normals),TEXCOORD_0=accessor(uv),
            JOINTS_0=accessor([(head,0,0,0)]*c,'H'),WEIGHTS_0=accessor([(1.,0.,0.,0.)]*c))
        color={0:[.63,.62,.58],1:[.17,.22,.19],2:[.003,.002,.002],3:shade,10:[.65,.62,.57]}.get(mat,[.19,.044,.038])
        pbr=dict(metallicFactor=0,roughnessFactor=.27 if mat<3 else .64,baseColorFactor=color+[1])
        if mat==3:
            image=block((tex/'LightSkin_Face_BaseColor.jpg').read_bytes())
            doc['images'].append(dict(bufferView=image,mimeType='image/jpeg'))
            doc['textures'].append(dict(source=len(doc['images'])-1))
            pbr['baseColorTexture']=dict(index=len(doc['textures'])-1)
        doc['materials'].append(dict(name='Reom_'+str(mat),pbrMetallicRoughness=pbr))
        prim.append(dict(attributes=attrs,indices=accessor([(i,) for i in ids],'I'),material=len(doc['materials'])-1))
    # Curve opaque iris and pupil onto the outside of the cornea; the custom
    # renderer has no refraction pass. Add a limbal ring, brow hairs and fringe.
    import random
    rng=random.Random(317)
    def surface(name,color,shine=.6):
        positions=[];normals=[];uv=[];ids=[]
        def grid(n,m,fn):
            base=len(positions)
            for i in range(n+1):
                for j in range(m+1):
                    xyz,normal=fn(i/n,j/m)
                    positions.append(xyz);normals.append(normal);uv.append((i/n,j/m))
                    if i<n and j<m:
                        k=base+i*(m+1)+j
                        ids.extend((k,k+m+1,k+1,k+1,k+m+1,k+m+2))
        def finish():
            if not positions:return
            c=len(positions)
            attrs=dict(POSITION=accessor(positions,position=True),NORMAL=accessor(normals),TEXCOORD_0=accessor(uv),
                JOINTS_0=accessor([(head,0,0,0)]*c,'H'),WEIGHTS_0=accessor([(1.,0.,0.,0.)]*c))
            doc['materials'].append(dict(name=name,doubleSided=True,pbrMetallicRoughness=dict(metallicFactor=0,
                  roughnessFactor=shine,baseColorFactor=color+[1])))
            prim.append(dict(attributes=attrs,indices=accessor([(i,) for i in ids],'I'),material=len(doc['materials'])-1))
        return grid,finish
    adult=who=='callum_dalgic'
    iris=[.049,.094,.106] if who.startswith('elis') else [.096,.062,.032]
    for name,inner,outer,col in [('rim',.0056,.0065,[.011,.015,.012]),('iris',.0026,.00565,iris),
                ('pupil',.00001,.00264,[.002,.003,.004]),('reflection',.00001,.00062,[.86,.95,1])]:
        grid,done=surface(name,col,.16)
        for side in [-1,1]:
            def ring(u,v):
                angle=math.tau*v
                r=inner+(outer-inner)*u
                x=math.cos(angle)*r
                y=math.sin(angle)*r
                extra=0
                if name=='reflection': x-=.0022;y+=.0024;extra=.00036
                return ((side*.031*width+x*width,y0+.0008+y*width,z0+width*(.0039-(x*x+y*y)*34+extra)),(x*65,y*65,.94))
            grid(4,40,ring)
        done()
    # Place individual hairs on the subdivided brow surface.
    from mathutils.bvhtree import BVHTree
    face=geom[3]
    verts=[((x-.001)*width,y0+(z-1.709)*sy,z0+(-y-.007)*width) for (x,y,z),_,_ in face[0]]
    bvh=BVHTree.FromPolygons(verts,[face[1][k:k+3] for k in range(0,len(face[1]),3)],all_triangles=True)
    grid,done=surface('brow',[.042,.022,.013],.72)
    for side in [-1,1]:
        for j in range(126):
            a=rng.random()
            bias=rng.uniform(-.002,.002)*(1-a*.8)
            def brow(u,v):
                k=a+.07*u
                x=side*(.012+.044*k)*width
                y=y0+sy*((.014 if adult else .019)+.006*math.sin(3.3*k)-.004*k+bias+u*.0018+v*.00057*(1-u*.74))
                pt=bvh.ray_cast((x,y,.5),(0,0,-1))[0]
                return ((x,y,(pt.z if pt else z0)+.00065),(0,0,1))
            grid(3,1,brow)
    done()
    # Swept locks cover the hairline with uneven tips.
    for h in range(3):
        grid,done=surface('locks'+str(h),[[.034,.016,.008],[.065,.032,.014],[.103,.054,.025]][h],.47)
        for j in range(125):
            a=rng.uniform(-1.32,1.32)
            length=rng.uniform(.83,1.22)+.12*abs(a)
            w=rng.uniform(.009,.054)
            def lock(u,v):
                r=u*length+.034
                angle=a-.45*(1-u)+w*(v-.5)*(1-.9*u**5)
                q=1.05+.04*h+.03*math.sin(j+.6*u)
                x=width*.099*math.sin(angle)*math.sin(r)*q
                z=z0+width*(-.080+.112*math.cos(angle)*math.sin(r)*q)
                y=y0+sy*(.123*math.cos(r)*q+.009-.008*u)
                return ((x,y,z),(math.sin(angle)*math.sin(r),math.cos(r),math.cos(angle)*math.sin(r)))
            grid(12,2,lock)
        done()
    # Individually skinned outerwear, including a raised collar, storm flap,
    # pocket welts, press studs and sleeves with contrast safety tapes.
    from mathutils import Vector
    from math import sin,cos,pi
    H=orig['max'][1]
    def joint(n):
        i=doc['skins'][0]['joints'][n]
        v=Vector((0,0,0))
        while i is not None:
            v+=Vector(doc['nodes'][i].get('translation',[0,0,0]))
            i=next((k for k,node in enumerate(doc['nodes']) if i in node.get('children',[])),None)
        return v/H
    brass=[.32,.208,.093]
    navy=[.009,.017,.025]
    yellow=who.startswith('elis')
    cloth=([.78,.357,.024] if yellow else [.019,.046,.054] if adult else [.065,.115,.135])
    edge=[x*.62 for x in cloth]
    collar=joint(10).y+(.03 if adult else .014)
    top=joint(21).y
    hem=.46 if adult else .397
    panels={}
    def patch(name,tint,n,m,fn,weight=None):
        P,N,T,J,W,I=panels.setdefault((name,tuple(tint)),([],[],[],[],[],[]))
        start=len(P)
        for i in range(n+1):
            for j in range(m+1):
                u=i/n;v=j/m
                pt=Vector(fn(u,v))
                a=Vector(fn(min(1,u+.001),v))-Vector(fn(max(0,u-.001),v))
                b=Vector(fn(u,min(1,v+.001)))-Vector(fn(u,max(0,v-.001)))
                normal=a.cross(b).normalized()
                if weight:
                    js,w=weight(u)
                else:
                    t=max(0,min(1,(pt.y-.61)/.125))
                    js=(7,4);w=t
                P.append(tuple(pt*H));N.append(tuple(normal));T.append((v,u))
                J.append((*js,0,0));W.append((w,1-w,0.,0.))
                if i<n and j<m:
                    k=start+i*(m+1)+j
                    I.extend((k,k+m+1,k+1,k+1,k+m+1,k+m+2))
    def shell(y,a,lift=0):
        taper=max(0,min(1,(y-top)/.051))
        down=max(0,(.64-y)/.24)
        wrinkles=(.002*sin(13*a+5*y)+.0017*cos(19*a-7*y)+.0008*sin(151*y+6*a))
        rx=(.108+.029*down+.011*math.exp(-((y-top)/.048)**2))*(1-.55*taper)
        rz=(.088+.016*down)*(1-.44*taper)
        return (sin(a)*(rx+wrinkles+lift), y,.017+(rz+wrinkles+lift)*cos(a))
    def body(u,v):
        a=2*pi*(1-v)
        y=hem+(collar-hem)*u+.004*sin(5*a)*(1-u)**4
        return shell(y,a)
    patch('Coat',cloth,58,88,body)
    patch('Raised collar',edge,10,64,lambda u,v:shell(collar-.036+.037*u,2*pi*(1-v),.003+.006*u))
    patch('Storm flap',edge,42,6,lambda u,v:shell(hem+.012+(collar-hem-.012)*u,.1-.22*v,.0025))
    patch('Seam',navy,42,2,lambda u,v:shell(hem+.012+(collar-hem-.012)*u,.101-.012*v,.003))
    for side in [-1,1]:
        patch('Pocket',edge,7,15,lambda u,v:shell(.545+.009*u+.032*v,side*(.35+.6*v),.003))
        j0=21 if side==1 else 28
        S,E,B=joint(j0),joint(j0+2),joint(j0+4)
        for seg,(start,end) in enumerate([(S,E),(E,B)]):
            line=end-start
            right=Vector((0,0,1)).cross(line).normalized()
            front=line.normalized().cross(right).normalized()
            def arm(u,v,extra=0):
                a=2*pi*(1-v)
                radius=(.052-.015*u if seg==0 else .04-.012*u)+.0016*sin(41*u+2*sin(a*4))+.001*sin(7*a)+extra
                return start+line*u+(right*cos(a)+front*sin(a))*radius
            def weights(u):
                return ((j0+2*seg,j0+2),1 if seg else min(1,max(0,(1-u)*6)))
            patch('Sleeve',cloth,24,36,arm,weights)
            if seg==0:
                patch('Safety tape',[.53,.50,.37] if yellow else edge,6,36,lambda u,v:arm(.53+.074*u,v,.0015),weights)
            else:
                patch('Cuff',navy,6,36,lambda u,v:arm(.85+.14*u,v,.0015),weights)
            def cap(u,v):
                a=pi*(u-.5);b=2*pi*v
                r=.051 if not seg else .039
                return start+Vector((r*cos(a)*sin(b),r*sin(a),r*cos(a)*cos(b)))
            patch('Shoulder' if not seg else 'Elbow',cloth,16,32,cap,lambda u:((j0+2*seg,7),1.0))
    for i in range(8):
        pt=Vector(shell(collar-.019-i*.047,-.012,.004))
        def snap(u,v):
            a=pi*(u-.5);b=2*pi*v
            return pt+Vector((.004*cos(a)*sin(b),.004*sin(a),.002*cos(a)*cos(b)))
        patch('Snap',brass,7,12,snap)
    for (label,color),(P,N,T,J,W,I) in panels.items():
        attrs=dict(POSITION=accessor(P,position=True),NORMAL=accessor(N),TEXCOORD_0=accessor(T),
            JOINTS_0=accessor(J,'H'),WEIGHTS_0=accessor(W))
        doc['materials'].append(dict(name=label,doubleSided=True,pbrMetallicRoughness=dict(
             baseColorFactor=list(color)+[1],metallicFactor=.85 if label=='Snap' else 0,
             roughnessFactor=.35 if yellow else .6)))
        prim.append(dict(attributes=attrs,indices=accessor([(i,) for i in I],'I'),material=len(doc['materials'])-1))
    doc['asset'].setdefault('extras',{})['portrait']='Reom by ComplexAce and Hope, CC-BY'
    buf.extend(b'\0'*(-len(buf)%4))
    doc['buffers'][0]['byteLength']=len(buf)
    j=json.dumps(doc,separators=(',',':')).encode()
    j+=b' '*(-len(j)%4)
    f.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(j)+len(buf),len(j),b'JSON')+j+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
for name in ['elis','elis_kanli','tamsin','kiz','callum_dalgic']:
    if name=='callum_dalgic': build(name,.99,1.02,[.82,.78,.75],1.)
    elif name=='kiz':build(name,.85,.76,[.32,.55,.63],-.4)
    elif name=='tamsin':build(name,.86,.79,[.85,.73,.64],-.4)
    else:build(name,.882,.74,[1,.95,.91],-.95)
