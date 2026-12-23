"""Refit floating hair cards to the scalp while retaining weights, UV and textures."""
import struct, json, math
from pathlib import Path
root=Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow/Models'
def groom(f):
    raw=f.read_bytes()
    n=struct.unpack_from('<I',raw,12)[0]
    doc=json.loads(raw[20:20+n])
    if doc['asset'].get('extras',{}).get('groom'): return
    buf=bytearray(raw[20+n:])
    acc=doc['accessors']
    def offset(a):
        return 8+doc['bufferViews'][a['bufferView']].get('byteOffset',0)+a.get('byteOffset',0)
    prim=doc['meshes'][0]['primitives']
    def mat(p):return doc['materials'][p['material']]
    def pos(p):return acc[p['attributes']['POSITION']]
    cap=next((p for p in prim if '_sac_kapak' in mat(p)['name']),None)
    if not cap: return
    a=pos(cap)
    rx=a['max'][0]
    top=a['max'][1]
    z0=(a['max'][2]+a['min'][2])/2
    rz=(a['max'][2]-a['min'][2])/2
    mat(cap)['pbrMetallicRoughness']['baseColorFactor']=[0.10,0.078,0.063,1]
    for p in prim:
        if not mat(p)['name'].endswith('_sac'): continue
        mat(p)['pbrMetallicRoughness']['baseColorFactor']=[0.49,0.39,0.33,1]
        a=pos(p)
        normal=acc[p['attributes']['NORMAL']]
        if a['count']%22: continue
        pts=[]
        for j in range(a['count']):
            x,y,z=struct.unpack_from('<3f',buf,offset(a)+12*j)
            row=(j%22)//2
            angle=math.atan2(x,z-z0)
            wave=math.sin(j//22*12.33)
            if row<4:
                v=(row+0.1)*0.39
                radius=math.sin(v)*(1.06+wave*0.046)
                x=rx*radius*math.sin(angle)
                z=z0+rz*radius*math.cos(angle)
                y=top+rx*(1.22*(math.cos(v)-1)+.09+wave*.045)
                nx,ny,nz=math.sin(v)*math.sin(angle),math.cos(v),math.sin(v)*math.cos(angle)
                struct.pack_into('<3f',buf,offset(normal)+12*j,nx,ny,nz)
            else:
                mix=min(1,(row-3)/3)
                x=x*(.72+.13*mix)+wave*rx*.035
                z=z0+(z-z0)*(.75+.10*mix)
                y=min(y,top-rx*(1.26+0.04*(row-4)))
                if row>=8:
                    ref=j-(j%2)*2+1
                    ox,oy,oz=struct.unpack_from('<3f',buf,offset(a)+12*ref)
                    if j%2==0:
                        x+=(ox*.85-x)*.12*(row-7)
                        z+=(z0+(oz-z0)*.85-z)*.12*(row-7)
            pts.append((x,y,z))
            struct.pack_into('<3f',buf,offset(a)+12*j,x,y,z)
        a['min']=list(map(min,zip(*pts)))
        a['max']=list(map(max,zip(*pts)))
    doc['asset'].setdefault('extras',{})['groom']=1
    data=json.dumps(doc,separators=(',',':')).encode()
    data+=b' '*(-len(data)%4)
    f.write_bytes(struct.pack('<4sIII4s',b'glTF',2,20+len(data)+len(buf),len(data),b'JSON')+data+buf)
if __name__=='__main__':
    for who in ['tamsin','kiz','elis','elis_kanli','hester_keeper','varlik','vera_yasli','vera_genc','callum_dalgic']:
        groom(root/('karakter_'+who+'.glb.bytes'))
