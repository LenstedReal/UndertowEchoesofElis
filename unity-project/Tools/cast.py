"""Rebuild three full-volume actors from the project's own skinned cast."""
import json, struct
from pathlib import Path
root = Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow/Models'
def build(source, target, tint):
    src = (root/f'karakter_{source}.glb.bytes').read_bytes()
    size = struct.unpack_from('<I',src,12)[0]
    doc = json.loads(src[20:20+size])
    binary = src[20+size:]
    for m in doc['materials']:
        p = m['pbrMetallicRoughness']
        color = p.setdefault('baseColorFactor',[1,1,1,1])
        for j,value in enumerate(tint):
            color[j] *= value
        if 'goz' in m['name'] and target == 'varlik':
            m['emissiveFactor'] = [0.08,0.38,0.34]
        if 'deri' in m['name']:
            p['roughnessFactor'] = 0.67 if target=='varlik' else 0.87
    for bone in doc['nodes']:
        name = bone['name']
        if target=='varlik':
            if name.startswith(('upperarm01','lowerarm01')):
                bone['scale'] = [1.15,1.15,1.15]
            if name=='head':
                bone['scale']=[0.82,1.24,1.08]
            if name=='jaw':
                bone['rotation']=[0.24,0,0,0.970773]
        if target=='kiz' and name=='head':
            bone['rotation']=[0.08,0,0.09,0.992723]
    doc['asset']['generator']='Undertow / cast variants'
    data=json.dumps(doc,separators=(',',':')).encode()
    data+=b' '*(-len(data)%4)
    (root/f'karakter_{target}.glb.bytes').write_bytes(
        struct.pack('<4sIII4s',b'glTF',2,20+len(data)+len(binary),len(data),b'JSON')+data+binary)
if __name__=='__main__':
    build('tamsin','kiz',(0.47,0.75,0.86))
    build('callum_maskeli','dalgic',(0.74,0.91,0.98))
    build('hester_keeper','varlik',(0.32,0.62,0.57))
