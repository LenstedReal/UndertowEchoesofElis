"""Run with Python 3, Pillow and ffmpeg from any directory."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import subprocess, json, struct
from PIL import Image
base = Path(__file__).resolve().parents[1]/'Assets'/'_Project'/'Resources'
def check(path):
    if path.suffix == '.ogg':
        subprocess.run(['ffmpeg','-nostdin','-v','error','-xerror','-threads','1','-i',str(path),'-f','null','-'], check=True)
    elif path.name.endswith('.glb.bytes'):
        raw = path.read_bytes()
        magic,version,total,size,tag = struct.unpack_from('<4s4I',raw)
        assert (magic,version,total,tag)==(b'glTF',2,len(raw),0x4e4f534a),path
        model=json.loads(raw[20:20+size])
        assert 28+size+model['buffers'][0]['byteLength']<=len(raw),path
        for v in model['bufferViews']:
            assert v.get('byteOffset',0)+v['byteLength']<=model['buffers'][0]['byteLength'],path
        for a in model['accessors']:
            if 'bufferView' not in a: continue
            v=model['bufferViews'][a['bufferView']]
            width={5120:1,5121:1,5122:2,5123:2,5125:4,5126:4}[a['componentType']]*dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4,MAT4=16)[a['type']]
            assert a.get('byteOffset',0)+(a['count']-1)*v.get('byteStride',width)+width<=v['byteLength'],path
    else:
        with Image.open(path) as image: image.load()
with ThreadPoolExecutor(3) as pool:
    for pattern in ('*.glb.bytes','*.png','*.jpg','*.ogg'):
        files=list(base.rglob(pattern))
        list(pool.map(check,files))
        print(pattern,len(files),'OK',flush=True)
