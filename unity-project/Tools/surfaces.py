"""Build tileable wet ground, ripples, foam and linear HDRP mask maps."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter,map_coordinates
from PIL import Image
root=Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow/Textures'
rng=np.random.default_rng(317)
N=1024
y,x=np.mgrid[:N,:N].astype('f')/N
def noise(n,m=None):
    m=m or n
    return map_coordinates(rng.random((n,m),dtype=np.float32),[n*y,m*x],order=3,mode='grid-wrap')
def fb(n):
    return sum(noise(n*2**i)*.52**i for i in range(6))*.49
def byte(v):return np.uint8(np.clip(v,0,1)*255)
def rgb(name,v):
    Image.fromarray(byte(v)).save(root/(name+'.jpg'),quality=95,subsampling=0)
def norm(name,h,strength):
    a=(np.roll(h,1,1)-np.roll(h,-1,1))*strength
    b=(np.roll(h,-1,0)-np.roll(h,1,0))*strength
    m=np.sqrt(a*a+b*b+1.)
    rgb(name+'_n',np.stack([a/m,b/m,1/m],2)*.5+.5)
silt=fb(5);grit=fb(44)
stone=np.maximum(0,noise(148)-.79)
pools=np.clip((.44-silt)*24,0,1)
h=np.maximum(.43,silt+.16*(grit-.5)+.28*stone)
rgb('mud_a',np.array([.47,.373,.254])*(.52+silt+.24*grit-.34*pools+stone)[...,None])
norm('mud',h,3.5)
ripple=noise(54,8)*.54+noise(11,89)*.21+noise(126,37)*.12+fb(19)*.36
norm('water',ripple,1.5)
rgb('water_a',np.array([.58,.74,.82])*(.69+.31*ripple)[...,None])
spume=fb(12)
bubbles=np.clip(.2+np.clip((spume-.37)*4,0,1)*.6-np.abs(noise(56)-.5)*.9,0,1)
alpha=np.clip(bubbles*np.sin(y*np.pi)**1.75*(.4+noise(6,12)),0,1)
Image.fromarray(byte(np.stack([.79+.14*grit,.87+.12*grit,.9+.08*grit,alpha],2))).save(root/'foam_a.png')
for name in 'mud stone_blocks cobble plaster roof_tiles temple_stone temple_floor sand wood_planks wood_raw iron brass wood_hull wood_dark sail cloth rope parchment paper'.split():
    path=root/(name+'_a.jpg')
    l=np.asarray(Image.open(path).convert('L').resize((N,N)),dtype='f')/255
    cavities=np.maximum(0,gaussian_filter(l,6,mode='wrap')-l)
    metal=name in ('iron','brass')
    occ=np.clip(1-cavities*2.5,.38,1.)
    smooth=np.clip(.37+.45*fb(6)+.15*grit-.65*cavities,0,1)
    if name in ('cloth','rope','sail','paper','parchment'):smooth=.08+.13*grit
    if name=='mud':smooth=.2+.19*grit+.61*pools
    mask=np.stack([np.clip(1-cavities*3,0,1) if metal else l*0,occ,np.ones_like(l),smooth],2)
    Image.fromarray(byte(mask)).save(root/(name+'_m.png'))
