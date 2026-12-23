"""Rebuild the six original story illustrations with dry colour pencil on folded stock."""
from pathlib import Path
import math,random
from PIL import Image, ImageDraw, ImageFont
import numpy as np
root=Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow'
out=root/'Textures'
ink='#362b3b'; blue='#284c77'; red='#a33832'; yellow='#e19c28'; green='#2d7164'; hair='#764029'
def path(*pts,c=ink,w=4):
 for _ in range(2):
  trace=[]
  for a,b in zip(pts,pts[1:]):
   n=1+int(math.dist(a,b)/11)
   for j in range(n):
    trace.append(tuple(2*(v+(u-v)*j/n+random.uniform(-1.9,1.9)) for v,u in zip(a,b)))
  d.line(trace+[(2*pts[-1][0],2*pts[-1][1])],fill=c,width=w,joint='curve')
def fill(pts,c,border=ink):
 d.polygon([(2*x,2*y) for x,y in pts],fill=c)
 path(*pts,pts[0],c=border)
def disc(x,y,r,c,edge=ink):
 fill([(x+r*math.cos(t),y+r*math.sin(t)) for t in np.arange(0,6.28,.2)],c,edge)
def child(x,y,s,dress,long=True):
 def P(a,b):return x+a*s,y+b*s
 for side in [-1,1]:
  path(P(side*14,89),P(side*18,136),P(side*31,137),w=6)
  path(P(side*17,47),P(side*59,19),w=5)
 fill([P(-20,31),P(20,31),P(34,96),P(-34,96)],dress)
 disc(x,y,s*36,'#f3c79d')
 for k in range(-30,31,3):
  y0=-math.sqrt(36**2-k*k)
  path(P(k,y0),P(k-6, y0+random.randint(9,19)),c=hair,w=7)
 if long:
  for sign in [-1,1]:
   for k in range(6):path(P(sign*(26+k*2),-20),P(sign*(31+k),12),P(sign*(44+k*2),47),c=hair,w=7)
 for dx in [-13,13]:disc(*P(dx,0),3*s,ink)
 path(P(-11,14),P(0,20),P(11,14),c=red)
def water(y):
 for j in range(y,748,13):
  a=random.random()*8
  path(*[(x,j+10*math.cos(x/34+a)) for x in range(24,1000,11)],c=random.choice([green,blue,'#6098a0','#457ab7']),w=random.randint(2,7))
def sun():
 disc(844,151,58,'#f8d662',yellow)
 for t in np.arange(0,6.28,.45):
  path(*[(844+r*math.cos(t),151+r*math.sin(t)) for r in [66,random.randrange(86,112)]],c=yellow)
for i in range(1,7):
 random.seed(317+i)
 rng=np.random.default_rng(i)
 im=Image.new('RGB',(2048,1536),'white');d=ImageDraw.Draw(im)
 if i in (1,5,6): sun()
 if i==1:
  water(532)
  child(303,244,1.5,green);child(687,214,1.67,blue,False);child(487,308,1.03,red)
  fill([(96,432),(919,425),(767,584),(249,582)],'#8ab5c6')
  path((144,471),(866,467),c=red,w=15)
  d.text((815,963),'V E R A',font=ImageFont.truetype(str(root/'Fonts/Caveat.ttf'),143),fill=blue)
  disc(575,409,9,ink)
 elif i==2:
  water(499)
  fill([(102,411),(895,378),(757,528),(300,538)],'#4f494b')
  for x,h in [(305,168),(514,76),(706,154)]:
   path((x,418),(x,h),w=10)
   fill([(x-75,h+28),(x+68,h+23),(x+85,342),(x-96,350)],'#9d9c95')
   path((x,h+30),(x,h),(x+66,h+8),(x,h+18),c=red)
  for j in range(90):
   x=random.randrange(15,720);y=random.randrange(248,607)
   path((x,y),(x+103,y-13),(x+232,y+9),(x+280,y-7),c=random.choice(['#c9c7b7','#b4b9bb','#dedbd2']),w=8)
  child(870,533,.88,red)
 elif i==3:
  disc(234,170,83,'#d0cbb6',blue)
  fill([(448,203),(554,186),(676,646),(368,634)],'#283b47')
  disc(505,154,68,'#a9bbaf')
  for k in range(70):
   dx=random.randint(-66,66)
   path((505+dx,110),(523+dx,216),(470+dx,319),(521+dx,random.randint(380,596)),c=random.choice([green,blue,ink]),w=6)
  for sign in [-1,1]:path((500,250),(500+sign*155,349),(500+sign*204,557),w=12)
  water(527);child(184,581,.77,red)
 elif i==4:
  water(540)
  fill([(37,580),(210,474),(417,523),(590,616),(54,643)],'#566a58')
  fill([(350,208),(971,95),(971,355)],'#f2d376',yellow)
  fill([(242,211),(373,212),(418,534),(187,531)],'#ecdec3')
  for y in (292,427):fill([(244-(y-211)*.16,y),(373+(y-211)*.14,y),(380+(y-211)*.14,y+50),(236-(y-211)*.16,y+51)],red)
  fill([(248,213),(248,128),(367,130),(369,213)],yellow)
  fill([(212,133),(307,60),(401,129)],red)
  path((600,493),(876,490),(828,559),(645,563),(600,493),c=blue,w=8)
  child(742,394,.7,red)
 elif i==5:
  child(449,247,3.21,red)
  fill([(292,353),(647,437),(586,562),(270,446)],'#8cb7c7')
  disc(310,381,59,'#f3c79d')
  for x in (277,314): path((x,372),(x+13,378),(x+23,370))
  path((250,320),(332,296),(362,345),(299,332),(250,357),c=blue,w=13)
  path((243,410),(325,491),(428,481),c=hair,w=12)
  path((652,407),(598,518),(506,512),c=hair,w=12)
 elif i==6:
  fill([(61,595),(948,560),(986,713),(41,740)],'#91aa66',green)
  fill([(252,309),(732,287),(740,591),(247,600)],'#ead5a5')
  fill([(188,318),(487,102),(780,300)],red)
  fill([(466,392),(586,390),(583,590),(463,591)],hair)
  for x in (302,618):
   fill([(x,362),(x+80,358),(x+81,447),(x,453)],yellow)
   path((x+40,358),(x+41,451));path((x,404),(x+80,403))
  child(523,454,1.05,green);child(736,540,1.16,red)
  for k in range(7):
   x=71+k*39;path((x,656),(x+4,620),c=green);disc(x,616,9,red)
 d.text((86,64),['','Our Vera','the fog','do not look','the light','Callum','home'][i],font=ImageFont.truetype(str(root/'Fonts/Caveat.ttf'),93),fill=blue)
 d.text((1625,1330),'Elis',font=ImageFont.truetype(str(root/'Fonts/Caveat.ttf'),87),fill=red)
 a=np.asarray(im.resize((1536,1152),Image.Resampling.LANCZOS),dtype=np.float32)
 y,x=np.mgrid[:1152,:1536].astype('f')
 grit=rng.normal(size=x.shape).astype('f')
 fiber=grit*4+np.sin(.52*y+.32*x)*1.9
 fold=np.exp(-abs(x-764-np.sin(y*.013)*2)/6)
 edge=(abs(x-768)/768)**9+(abs(y-576)/576)**9
 paper=np.array([233,222,198])+ (fiber-22*edge-21*fold)[:,:,None]
 a=paper-(255-a)*np.clip(.81+.15*grit+.1*np.sin(x*.35-y*.67),0,1)[:,:,None]
 Image.fromarray(a.clip(0,255).astype('uint8')).save(out/f'drawing{i}_a.jpg',quality=93)
