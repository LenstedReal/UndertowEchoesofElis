"""Rebuild the surgery and the ship's carved guardian after shipwright.
The carved head adapts the Reom mesh already in Tamsin (see docs/REOM.md).
"""
from harbour_models import *
import random
random.seed(317)
palette.update(linen=((.94,.85,.71),0,.85,'cloth'),paperedge=((1,.89,.64),0,.75,'parchment'),
               blood=((.145,.01,.006),.03,.31),steel=((.68,.77,.81),.72,.27),
               grain=((.96,.67,.38),0,.56,'wood_raw'),ebonwood=((.26,.14,.065),0,.46,'wood_dark'))

def tube(mat,path,radii,n=12):
    p=np.array(path);prev=None
    for j,v in enumerate(p):
        y=p[min(len(p)-1,j+1)]-p[max(0,j-1)]
        y=y/np.linalg.norm(y)
        x=np.cross(y,(0,0,1) if prev is None else z)
        if np.linalg.norm(x)<1e-6:x=np.cross(y,(0,1,0))
        x=x/np.linalg.norm(x);z=np.cross(x,y)
        pts=[v+radii[j]*(x*cos(tau*i/n)-z*sin(tau*i/n)) for i in range(n)]
        if prev is not None:
            for i in range(n):quad(mat,prev[i-1],prev[i],pts[i],pts[i-1])
        prev=pts

def guardian():
    src=(root/'Models/karakter_tamsin.glb.bytes').read_bytes()
    l=struct.unpack_from('<I',src,12)[0];d=json.loads(src[20:20+l])
    def read(i,n):
        a=d['accessors'][i];v=d['bufferViews'][a['bufferView']]
        off=l+28+v.get('byteOffset',0)+a.get('byteOffset',0)
        return np.frombuffer(src,{5126:'<f',5125:'<I',5123:'<H'}[a['componentType']],count=a['count']*n,offset=off).reshape(-1,n)
    for m in d['meshes']:
        for prim in m['primitives']:
            name=d['materials'][prim['material']]['name']
            material={'Reom_3':'grain','Reom_0':'opal','iris':'brass','pupil':'ebony','brow':'ebonwood','tamsin_sac_kapak':'ebonwood'}.get(name)
            if not material: continue
            p=(read(prim['attributes']['POSITION'],3)-[0,1.25,.03])*1.48
            a=.22
            p=p@np.array([[1,0,0],[0,cos(a),-sin(a)],[0,sin(a),cos(a)]])+[0,1.655,.053]
            faces=read(prim['indices'],1).reshape(-1,3)
            data.setdefault(material,[]).extend(p[faces[:,[0,1,2,2]]])
    # Billowing robe carved in continuous flutes with scalloped gilded hem.
    rows=[(.06,.26,.17),(.11,.31,.19),(.28,.279,.17),(.55,.223,.161),(.78,.206,.15),(.94,.153,.128),(1.03,.152,.122),(1.21,.223,.139),(1.33,.24,.141),(1.4,.211,.117),(1.45,.092,.081),(1.56,.071,.064)]
    def robe(row,t):
        y,x,z=row
        r=1+.056*cos(18*t+y*4)+.024*sin(9*t-y*7)
        return (x*r*cos(t),y,.032*y-z*r*sin(t))
    for i,(a,b) in enumerate(zip(rows,rows[1:])):
        for j in range(108):
            u=tau*j/108;v=tau*(j+1)/108
            quad('gold' if i in (0,5,9) else 'oak',robe(a,u),robe(a,v),robe(b,v),robe(b,u))
    # Arms, wrists and individual fingertips clasp the removable nail.
    for s in [-1,1]:
        tube('oak',[(s*.16,1.34,0),(s*.221,1.32,.012),(s*.26,1.18,.08),(s*.267,1.09,.146),(s*.221,1.137,.191),(s*.127,1.26,.229),(s*.046,1.35,.249)],[.077,.088,.069,.068,.069,.055,.044],24)
        tube('gold',[(s*.127,1.26,.229),(s*.102,1.29,.235)],[.059,.054],24)
        tube('grain',[(s*.05,1.34,.249),(s*.035,1.39,.25),(s*.025,1.433,.25)],[.041,.045,.035],18)
        for k in range(4):
            z=.211+.021*k
            tube('grain',[(s*.03,1.41,z),(s*.019,1.47,z),(s*.009,1.515-abs(k-1)*.012,z),(s*.009,1.52-abs(k-1)*.012,z)],[.016,.013,.01,0])
        # Raised curls taper into the shoulders.
        for j in range(12):
            pts=[]
            for t in np.linspace(0,1,24):
                pts.append((s*(.043+.013*j+.08*t+.023*sin(13*t+.37*j)),1.78-.65*t-.15*t*cos(.63*j),.012+.084*cos(.32*j+3*t)-.12*t))
            tube('ebonwood' if j%3 else 'walnut',pts,[.021+.007*sin(i*.25) if i<23 else 0 for i in range(24)],8)
        beam('walnut',(0,.18,-.16),(s*.29,.49,-.16),.134)
        for j in range(3):
            arc('gold',s*.23,.46,-.084,.1-.021*j,.1-.021*j,.015,0,tau,28)
    # Votive crown and carved backing.
    ring('brass',0,1.66,-.159,.24,.018,64)
    for j in range(13):
        a=j*pi/12
        beam('gold',(.223*cos(a),1.66+.223*sin(a),-.16),(.302*cos(a),1.66+.302*sin(a),-.16),.017)
    box('walnut',0,.81,-.22,.22,1.62,.182)
    lathe('walnut',0,0,0,[(0,0),(.327,0),(.327,.039),(.29,.065),(.26,.094),(0,.094)],48)
    ring('brass',0,.041,0,.322,.009,48,False)
    export('pruva_figuru',(.71,1.962,.654))

def surgery():
    for s in [-1,1]:
        for z in [-.316,.316]:
            x=.821*s
            lathe('walnut',x,0,z,[(.052,0),(.062,.024),(.063,.092),(.044,.114),(.046,.24),(.071,.3),(.047,.352),(.049,.53),(.074,.57),(.057,.624),(.058,.82)],16)
            for y,r in [(.06,.064),(.298,.072),(.57,.075)]:ring('iron',x,y,z,r,.006,20,False)
        box('oak',s*.821,.21,0,.086,.077,.66)
        box('hull',0,.746,s*.33,1.71,.119,.055)
        for k in [-1,1]:circle('brass',k*.824,.75,s*.362,.015,.016,n=12)
    box('oak',0,.21,0,1.71,.073,.084)
    for k in range(5):box('oak' if k%2 else 'walnut',0,.823,(k-2)*.16,1.9,.072,.158)
    for x in [-.46,0,.46]:
        box('walnut',x,.745,.362,.436,.084,.014)
        circle('brass',x,.745,.381,.021,.027)
        ring('brass',x,.715,.398,.027,.004)
    # A damp linen cloth falls over the near edge. The folds and scalloped edge are geometry.
    def sheet(u,v):
        x=-.78+u*1.485
        fold=.009*sin(x*48+v*5)+.006*cos(x*22-v*6)
        if v<.72:return x,.878+fold,-.337+v*1.02
        return x,.878-(v-.72)*(.95+.16*sin(x*6))+.01*sin(x*25),.413+fold
    for i in range(96):
        for j in range(40):
            a=i/96;b=(i+1)/96;c=j/40;d=(j+1)/40
            quad('linen' if j<39 else 'rope',sheet(a,c),sheet(a,d),sheet(b,d),sheet(b,c))
    # A cut chart, compass rose and interrupted coastline.
    for s in [-1,1]:
        box('paperedge',-.386+s*.142,.895,0,.263,.006,.42)
        for j in range(14):
            x=-.386+s*(.016+.017*j)
            z=.041*sin(j*.66)+.04*cos(j*.21)
            beam('rope',(x,.899,z),(x+s*.017,.899,.041*sin((j+1)*.66)+.04*cos((j+1)*.21)),.004)
    ring('rope',-.587,.901,-.119,.045,.002,32,False)
    for j in range(8):
        a=tau*j/8
        beam('red',(-.587,.9,-.119),(-.587+.062*cos(a),.9,-.119+.062*sin(a)),.003)
    # Irregular dried stains, scalpel and two steel knives with brass tang pins.
    for j in range(72):
        x=random.gauss(.17,.086);z=random.gauss(.019,.051)
        circle('blood',x,.895+random.random()*.001,z,.001+random.random()**5*.036,.0009,False,12)
    for i,(x,z,theta) in enumerate([(.223,.093,.38),(.49,-.13,-.2),(.519,.184,-.52)]):
        def knife():
            box('ebonwood',-.087,.912,0,.163,.023,.034)
            for xx in (-.147,-.087,-.032):circle('brass',xx,.924,0,.004,.003,False,10)
            box('brass',0,.912,0,.016,.031,.052)
            length=.191-.028*i
            if i==0:
                for k in range(18):
                    circle('blood',.044+.006*k,.9157,random.uniform(-.012,.006),.002+random.random()*.006,.00065,False,10)
            for k in range(14):
                def edge(u,y,z):return (length*u,y,z*(1-u**3)*(.031-i*.006))
                a=k/14;b=(k+1)/14
                quad('steel',edge(a,.915,-1),edge(a,.915,.62),edge(b,.915,.62),edge(b,.915,-1))
                quad('opal',edge(a,.915,.62),edge(a,.91,1),edge(b,.91,1),edge(b,.915,.62))
        rotate_y(knife,theta,(x,0,z))
    export('cerrah_masasi',(1.9,.928,.821))
if __name__=='__main__':
    guardian()
    surgery()
