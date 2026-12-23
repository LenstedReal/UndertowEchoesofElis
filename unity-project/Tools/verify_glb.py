"""Validate every embedded image and index against the Unity loader's GLB assumptions."""
import json
import struct
from pathlib import Path
from io import BytesIO
import numpy as np
from PIL import Image

def validate(path):
    raw=path.read_bytes()
    size=struct.unpack_from('<I',raw,12)[0]
    d=json.loads(raw[20:20+size])
    data=memoryview(raw)[28+size:]
    assert len(data)==d['buffers'][0]['byteLength'],path
    for img in d.get('images',[]):
        v=d['bufferViews'][img['bufferView']]
        start=v.get('byteOffset',0)
        with Image.open(BytesIO(data[start:start+v['byteLength']])) as im:
            assert Image.MIME[im.format]==img['mimeType'],path
            im.load()
    for t in d.get('textures',[]):
        assert t['source']<len(d['images']),path
    for mat in d['materials']:
        for obj in (mat,mat['pbrMetallicRoughness']):
            for key,val in obj.items():
                if key.endswith('Texture'):
                    assert 0<=val['index']<len(d['textures']),path
    total=0
    for m in d['meshes']:
        for p in m['primitives']:
            assert p.get('mode',4)==4,path
            n=d['accessors'][p['attributes']['POSITION']]['count']
            for val in p['attributes'].values():assert d['accessors'][val]['count']==n,path
            a=d['accessors'][p['indices']]
            v=d['bufferViews'][a['bufferView']]
            indices=np.frombuffer(data,dtype={5123:'<u2',5125:'<u4'}[a['componentType']],count=a['count'],offset=v.get('byteOffset',0)+a.get('byteOffset',0))
            assert len(indices)%3==0 and indices.max()<n,path
            total+=len(indices)//3
    return len(d.get('images',[])),total

if __name__=='__main__':
    files=sorted((Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow/Models').glob('*.glb.bytes'))
    counts=[validate(f) for f in files]
    print(len(files),'models validated,',sum(i for i,t in counts),'embedded images,',sum(t for i,t in counts),'triangles')
