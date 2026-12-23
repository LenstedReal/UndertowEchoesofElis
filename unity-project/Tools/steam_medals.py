"""Render the achievement atlas from the canonical Steam IDs. Requires Pillow."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import re,csv,math
base=Path(__file__).resolve().parents[1]
game=base/'Assets/_Project'
r=game/'Resources/Undertow'
steam=base.parent/'docs/steam'
target=r/'UI/Achievements'
target.mkdir(exist_ok=True)
ids=re.findall('new AchievementDef\\("([^"]+)"(, true)?\\)',(game/'Scripts/Logic/Core/Achievements.cs').read_text())
assert len(ids)==37
langs={}
for p in sorted((r/'Loc').glob('*.txt')):
 langs[p.stem]=dict(x.split(' = ',1) for x in p.read_text().splitlines() if ' = ' in x)
with (steam/'achievement_localization.csv').open('w',encoding='utf-8-sig',newline='') as f:
 writer=csv.writer(f,lineterminator='\n')
 writer.writerow(['api_name','hidden','unlocked','locked']+[lang+'_'+key for lang in langs for key in ('title','desc')])
 for id,h in ids:writer.writerow([id,int(bool(h)),id+'.png',id+'_locked.png']+[l['ach.'+id+'.'+key] for l in langs.values() for key in ('title','desc')])
# Tiny engraved motifs drawn on a 64-unit design grid.
def badge(id,locked):
 S=8
 hi,mid,lo,bg=('#afb6bb','#56636a','#354048','#121a21') if locked else ('#ffe1a4','#bc8d50','#366064','#061820')
 im=Image.new('RGB',(512,512),bg)
 d=ImageDraw.Draw(im)
 def line(*a,c=hi,w=1.4):
  d.line([round(q*S) for q in a],fill=c,width=round(w*S),joint='curve')
 def ring(x,y,r,c=hi,w=1.3,fill=None):
  d.ellipse(((x-r)*S,(y-r)*S,(x+r)*S,(y+r)*S),outline=c,width=round(w*S),fill=fill)
 def poly(*a):
  d.polygon([round(q*S) for q in a],fill=bg)
  line(*a,*a[:2])
 def text(s,x,y,n):
  d.text((S*x,S*y),s,font=ImageFont.truetype(str(r/'Fonts/EBGaramond.ttf'),S*n),anchor='mm',fill=hi)
 def rays(radius,count,c):
  for k in range(count):
   a=math.tau*k/count
   X=math.cos(a);Y=math.sin(a)
   end=radius-(2 if k%5 else 3.3)
   line(32+radius*X,32+radius*Y,32+end*X,32+end*Y,w=.45,c=c)
 d.rounded_rectangle((12,12,500,500),radius=48,outline=mid,width=5)
 ring(32,32,28,lo,.5)
 rays(27,60,mid)
 for j in range(3):
  line(*[a for x in range(13,52) for a in (x,42+j*2.35+math.sin(x*.51+j*.65))],w=.53,c=lo)
 if id.startswith('act'):
  line(19,23,45,23, c=mid,w=.65);text(['','I','II','III','IV'][int(id[-1])],32,33,23);line(19,43,45,43,c=mid,w=.65)
 elif id=='starboard_ring':
  ring(32,19,4);line(32,23,32,47,22,42,18,35,24,37,18,35,18,41);line(32,47,42,42,46,35,40,37,46,35,46,41);line(23,27,41,27)
 elif id in ['three_clocks','swift']:
  for x,y,radius in ([(23,36,9),(41,36,9),(32,23,9)] if id=='three_clocks' else [(32,32,15)]):
   ring(x,y,radius,hi,1,bg);line(x,y-radius*.65,x,y,x+radius*.61,y+2)
  if id=='swift':line(13,23,23,23,13,23,17,19);line(12,30,21,30,c=mid)
 elif id in ('photographer','cassette','radio_all'):
  poly(16,23,48,23,48,43,16,43)
  if id=='cassette':
   ring(25,31,4);ring(39,31,4);line(20,42,23,38,41,38,44,42)
  if id=='photographer':
   ring(32,33,8);ring(32,33,5,mid);line(24,23,26,19,38,19,40,23);ring(43,27,1)
  if id=='radio_all':
   line(20,23,16,13);line(23,27,43,27);ring(40,35,4)
   for i in range(4):line(20,31+i*2,31,31+i*2,w=.8)
 elif id in ('lullaby_bells','isabel','listener'):
  if id=='lullaby_bells':
   poly(18,40,22,36,24,24,29,20,35,20,40,24,42,36,46,40);ring(32,43,3);ring(32,18,2);line(23,36,41,36,c=mid)
  elif id=='listener':
   ring(32,31,13);d.rectangle((16*S,32*S,48*S,41*S),fill=bg)
   for x in [19,45]:poly(x-3,31,x+3,31,x+3,41,x-3,41)
   line(26,36,29,36,32,26,35,39,38,34,w=.9)
  else:
   line(25,38,25,22,42,17,42,33);line(25,26,42,21);ring(21,39,4,hi,1,mid);ring(38,34,4,hi,1,mid)
 elif id in ('following','follow_echo','follow_mimic','prologue','beam'):
  if id=='prologue':
   for radius in [6,12,18]:ring(32,32,radius,mid,.7)
   line(32,32,45,19);ring(40,25,2,hi,1,hi)
  elif id=='beam':
   poly(32,14,47,41,17,41);line(13,32,29,32,47,23);line(29,32,51,29,c=mid)
  else:
   for j in range(3 if id=='follow_mimic' else 2):
    line(*[a for x in range(15,50) for a in (x,28+j*5+5*math.sin(x*.27+j*.66))])
   if id=='follow_mimic':line(17,45,45,17,c=mid)
 elif id in ('four_drawings','all_drawings','all_notes','all_clippings'):
  poly(21,17,38,17,44,23,44,46,21,46);line(38,17,38,23,44,23,c=mid)
  if 'drawings' in id:text('4' if id=='four_drawings' else '6',32,32,21)
  else:
   for y in (25,29,33,37,41):line(25,y,39 if y!=41 else 33,y,w=1)
   if id=='all_clippings':line(18,22,18,48,40,48,c=mid)
 elif id in ('never_dark','braziers'):
  poly(25,33,31,26,32,16,38,28,39,34,32,39)
  if id=='never_dark':line(19,23,19,43,45,43,45,23,32,16,19,23);line(18,46,46,46)
  else:line(17,36,22,42,42,42,47,36,17,36);line(32,42,32,47)
 elif id in ('ending_answer','hid_keeper','ending_surface'):
  if id=='ending_answer':line(15,32,32,17,49,32,44,28,44,45,20,45,20,28);line(29,45,29,34,35,34,35,45)
  elif id=='hid_keeper':poly(20,17,44,17,44,45,20,45);line(32,17,32,45);ring(28,31,1);ring(36,31,1)
  else:ring(32,26,8);line(14,37,24,35,34,38,49,35);line(32,16,32,12);line(16,27,20,27);line(44,27,48,27)
 elif id in ('ending_undertow','carving'):
  if id=='ending_undertow':line(19,21,23,33,41,33,45,21);line(32,14,32,47);line(27,21,32,14,37,21);line(27,42,37,42)
  else:poly(21,45,21,25,26,18,38,18,43,25,43,45);line(26,29,38,29);line(32,24,32,39)
 elif id in ('brink','steady','never_caught'):
  if id=='steady':line(32,45,17,30,17,23,22,19,28,19,32,24,36,19,43,19,47,24,47,30,32,45)
  elif id=='brink':line(15,25,33,25,30,32,33,47);line(41,36,45,25,50,25)
  else:poly(13,32,23,25,32,23,41,25,51,32,41,39,32,41,23,39);ring(32,32,6);line(18,46,46,18,c=mid,w=2.2)
 elif id=='boot':poly(20,17,34,17,34,34,44,36,47,40,47,44,20,44);line(20,22,34,22);line(20,41,47,41)
 elif id=='family_tree':
  for x in (20,32,44):ring(x,23,4);line(x,27,x,31,32,31)
  line(32,31,32,37);ring(32,41,4)
 elif id=='daniel':ring(32,32,14);ring(32,32,10,mid);line(23,23,23,41);line(41,23,41,41);line(22,32,42,32)
 elif id=='forgave_tamsin':ring(26,32,10);ring(38,32,10);line(25,32,31,37,41,25,c=mid)
 elif id=='silent':ring(32,32,15);line(22,39,42,20);line(23,33,41,33,c=mid)
 elif id=='answered':line(22,16,17,21,18,29,35,46,43,46,48,41,39,33,34,37,26,29,30,24,22,16)
 else:raise ValueError(id)
 if locked:
  ring(51,50,10,mid,1,bg);ring(51,48,3);poly(47,48,55,48,55,54,47,54)
 return im.resize((256,256),Image.Resampling.LANCZOS)
for id,h in ids:
 for locked in (True,False):
  name=id+('_locked' if locked else '')+'.png'
  img=badge(id,locked)
  img.save(steam/'achievements'/name)
  img.save(target/name)
badge('hid_keeper',True).save(target/'hidden.png')
print('Verified',len(ids),'Steam IDs in',len(langs),'languages')
