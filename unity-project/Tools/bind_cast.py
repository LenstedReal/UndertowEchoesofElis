import json,struct,numpy as np,sys
from pathlib import Path
def read(f):
 raw=f.read_bytes()
 n=struct.unpack_from('<I',raw,12)[0]
 d=json.loads(raw[20:20+n]);buf=bytearray(raw[28+n:])
 def view(p,k):
  a=d['accessors'][p['attributes'][k]]
  off=d['bufferViews'][a['bufferView']].get('byteOffset',0)+a.get('byteOffset',0)
  return np.frombuffer(buf,dtype={5126:'f',5123:'H',5121:'B'}[a['componentType']],count=a['count']*int(a['type'][-1]),offset=off).reshape(a['count'],-1)
 return d,buf,view
# Usage: python Tools/bind_cast.py after recast. Keep loose hair off arm and finger bones.
root=Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow/Models'
for file in root.glob('karakter*.glb.bytes'):
 d,buf,view=read(file)
 if not d.get('skins') or d['asset'].get('extras',{}).get('tailored'):continue
 bones={d['nodes'][n]['name']:i for i,n in enumerate(d['skins'][0]['joints'])}
 if 'head' not in bones:continue
 changed=False
 for p in d['meshes'][0]['primitives']:
  name=d['materials'][p['material']]['name']
  if 'WEIGHTS_0' not in p['attributes']:continue
  a=view(p,'POSITION')
  h=d['accessors'][d['meshes'][0]['primitives'][0]['attributes']['POSITION']]['max'][1]
  y=a[:,1]/h
  if name.endswith('_sac'):
   joint=view(p,'JOINTS_0')
   weight=view(p,'WEIGHTS_0')
   joint[:]=0;weight[:]=0
   joint[:,0]=bones['head'];joint[:,1]=bones.get('spine02',7)
   weight[:,0]=np.clip((y-.699)/.14,0,1);weight[:,1]=1-weight[:,0]
   changed=True
  if name.endswith('_elbise') and d['asset'].get('extras',{}).get('portrait') and y.max()<.72:
   amount=np.clip((y-.31)*13,0,1)
   radius=np.hypot(a[:,0]/(.119*h),(a[:,2]-.017*h)/(.086*h))
   scale=1-amount*(1-1/np.maximum(1,radius))
   a[:,0]*=scale
   a[:,2]=.017*h+(a[:,2]-.017*h)*scale
   changed=True
  if name=='tup':
   view(p,'JOINTS_0')[:]=[bones.get('spine02',7),0,0,0]
   view(p,'WEIGHTS_0')[:]=[1,0,0,0]
   changed=True
  if name in ('iris','pupil','rim','reflection'):
   a[:,2]+=.0005
   changed=True
  if changed:
   ac=d['accessors'][p['attributes']['POSITION']]
   ac['min']=a.min(0).tolist();ac['max']=a.max(0).tolist()
 if changed:
  d['asset'].setdefault('extras',{})['tailored']=True
  j=json.dumps(d,separators=(',',':')).encode()
  j+=b' '*(-len(j)%4)
  file.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(j)+len(buf),len(j),b'JSON')+j+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
  print(file.name)
