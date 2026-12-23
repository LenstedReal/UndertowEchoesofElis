"""Draw maritime story flags from dimension ratios. Requires Pillow. See Docs/FLAGS.md."""
from PIL import Image,ImageDraw
from pathlib import Path
from math import cos,sin,tau,pi,sqrt
root=Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow/UI'
h=3000
def start(width,col):
    global img,draw
    img=Image.new('RGB',(round(width*h),h),col)
    draw=ImageDraw.Draw(img)
def polygon(p,col):
    draw.polygon([(round(x*h),round(y*h)) for x,y in p],fill=col)
def star(x,y,r,col,theta=-pi/2):
    points=[]
    for i in range(10):
        a=theta+i*pi/5
        rad=r if i%2==0 else r*sin(pi/10)/sin(3*pi/10)
        points.append((x+rad*cos(a),y+rad*sin(a)))
    polygon(points,col)
def circle(x,y,r,col):
    draw.ellipse(tuple(round(v*h) for v in [x-r,y-r,x+r,y+r]),fill=col)
def save(code):
    img.resize((img.width//3,1000),Image.Resampling.LANCZOS).save(root/('ensign_'+code+'.png'))
red='#e30a17'
start(1.5,red)
circle(.5,.5,.25,'white')
circle(.5625,.5,.2,red)
star(.5625-.2+1/3+.125,.5,.125,'white',pi)
save('tr')
start(1.5,'#003399')
for i in range(12):
    a=i*tau/12
    star(.75+cos(a)/3,.5+sin(a)/3,1/18,'#ffcc00')
save('eu')
start(1.9,'white')
for i in range(0,13,2):
    draw.rectangle((0,round(h*i/13),img.width,round(h*(i+1)/13)-1),fill='#B31942')
draw.rectangle((0,0,round(.76*h)-1,round(7*h/13)-1),fill='#0A3161')
for j in range(9):
    for i in range(6-j%2):
        star(.76*(1+2*i+j%2)/12,(7/13)*(1+j)/10,.0616/2,'white')
save('us')
def union(ratio,code):
    start(ratio,'#012169')
    def stripe(sign,lo,hi,x1,x2,col):
        def pt(x,d):
            return (x,.5+sign*(x/ratio-.5)+d/30*sqrt(1+ratio**-2))
        polygon([pt(x1,lo),pt(x1,hi),pt(x2,hi),pt(x2,lo)],col)
    for sign in [-1,1]:stripe(sign,-3,3,0,ratio,'white')
    red='#C8102E'
    for sign in [-1,1]:
        stripe(sign,0,2,0,ratio*.5,red)
        stripe(sign,-2,0,ratio*.5,ratio,red)
    for v,col in [(5/30,'white'),(3/30,red)]:
        polygon([(0,.5-v),(ratio,.5-v),(ratio,.5+v),(0,.5+v)],col)
        polygon([(ratio/2-v,0),(ratio/2+v,0),(ratio/2+v,1),(ratio/2-v,1)],col)
    save(code)
union(2,'uk')
