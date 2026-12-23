"""Build procedural architectural and shoreline materials. Run before surfaces.py."""
import numpy as np
from scipy.ndimage import gaussian_filter
from textures2k import N, noise, fbm, save, planks, sail, rope, cloth, iron, brass
y,x=np.indices((N,N),dtype='f')/N
rng=np.random.default_rng(1997)
def sat(x):return np.clip(x,0,1)
def soft(x):
 v=sat(x)
 return v*v*(3-2*v)
def color(tint,l):return np.asarray(tint,dtype='f')*l[...,None]
grit=fbm(122,4,454)-.5
salt=fbm(12,5,96)-.5
lichen=soft((salt-.10)*9+grit)
weather=fbm(4,6,721)-.5
def masonry(name,columns,rows,tint,irregularity,rounding,age):
 # periodic cut stone, hand dressed corners and mineral blooms
 u=x*columns+irregularity*(salt*.17+weather*.18+grit*.035)
 v=y*rows+irregularity*(weather*.38+salt*.15+grit*.065)
 j=np.floor(v).astype(int)%rows
 u+=.5*(j%2)+irregularity*.12*np.sin(j*2.63)
 i=np.floor(u).astype(int)%columns
 tile=rng.uniform(-.15,.15,(rows,columns)).astype('f')[j,i]
 a,b=np.abs(u%1-.5),np.abs(v%1-.5)
 qx=a-(.5-rounding)
 qy=b-(.5-rounding)
 edge=rounding-np.hypot(np.maximum(0,qx),np.maximum(0,qy))-np.minimum(0,np.maximum(qx,qy))
 recess=soft((edge-.009)/(.022+.05*irregularity))
 pock=sat((.22-noise(203,121))*4)
 level=.83+tile+grit*.38+salt*.34+weather*.34-age*pock*.16
 h=.29+.48*recess+tile*.36*recess+(.22*grit+.24*salt-.09*pock)*age
 if name=='roof_tiles':h+=.29*(v%1)*recess
 h=gaussian_filter(h,1.5,mode='wrap')
 rgb=color(tint,level*(.48+.52*recess))
 moss=age*lichen*(.08+.52*(1-recess)+.16*sat(.6-weather))
 rgb*=1-moss[...,None];rgb+=color((.31,.37,.23),moss)
 save(name,rgb,h,7)
masonry('cobble',10,14,(.61,.59,.55),1.,.19,1.)
masonry('temple_floor',4,4,(.77,.75,.63),.16,.04,.62)
masonry('temple_stone',4,6,(.68,.71,.66),.51,.09,.92)
masonry('stone_blocks',5,8,(.62,.60,.54),.88,.12,.95)
masonry('roof_tiles',12,16,(.44,.48,.52),.25,.06,.52)
def other():
 lime=fbm(18,5,889)
 peels=soft((lime+salt*.15-.68)*32)
 save('plaster',color((.81,.79,.71),.95+weather*.22+grit*.25-peels*.32-lichen*.16),
      .26*grit+.14*lime-.22*peels,4.3)
 ripples=np.sin(2*np.pi*(13*y+.5*np.sin(4*np.pi*x)+weather*.42))
 stone=soft((noise(178,317)-.80)*9)
 save('sand',color((.73,.66,.52),.85+.08*ripples+grit*.44+weather*.34+stone*.2),
      .08*ripples+.125*grit+.16*stone+weather*.26,3.5)
 for name,tint in [('paper',(.94,.92,.87)),('parchment',(.90,.80,.63))]:
  fibre=noise(724,37)-.5
  save(name,color(tint,.95+grit*.092+salt*.093+fibre*.043-lichen*.045),.064*grit+.032*fibre,1.4)
other()
planks('wood_hull',(.56,.44,.36),9,417,weather=.91)
planks('wood_planks',(.63,.52,.42),9,423,weather=.72)
planks('wood_dark',(.43,.32,.24),7,437,vertical=True,weather=.52,nails=False)
planks('wood_raw',(.64,.51,.40),3,441,weather=.5,nails=False,dark_seams=.84,strength=6)
sail();rope();cloth();iron();brass()
