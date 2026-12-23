"""Render Undertow's maritime sound banks. Python 3, numpy, scipy and ffmpeg/libvorbis.
Run from any directory with optional bank(s): weather music foley.
Pass verify alone to check delivered files without rewriting them.
Each bank has its own deterministic random stream. No sample library required.
"""
import sys
from pathlib import Path
import subprocess
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve

DST = Path(__file__).resolve().parents[1]/'Assets/_Project/Resources/Undertow/Audio'
SR = 48000
tau = 2*np.pi
def n(sec):
    return round(SR*sec)

def time(sec):
    return np.arange(n(sec))/SR

def band(t, lo, hi):
    filt = butter(2,[lo,hi],btype='bandpass',fs=SR,output='sos')
    y = sosfilt(filt,rng.standard_normal(len(t)))
    return y/(1e-6 + y.std())

def amp(t, attack=.002, release=.08):
    return -np.expm1(-t/attack)*np.exp(-t/release)

def modal(t, freq, fall, partials=(1,1.53,2.41,3.91), rise=.0008):
    return sum(np.sin(tau*freq*h*t)*amp(t,rise,fall/h**.45)/h for h in partials)

def droplet(t, f):
    return np.sin(tau*f*(t+t*t*1.9))*amp(t,.001,.016)+.25*band(t,1200,5100)*amp(t,.001,.006)

def add(x, at, y, level=1, pan=0):
    # Wrap tails over the seam of a circular soundscape.
    start=n(at)%len(x)
    z=y*level
    if x.ndim == 2:
        z=z[:,None]*np.sqrt([1-pan,1+pan])
    size=min(len(x)-start,len(z))
    x[start:start+size]+=z[:size]
    if size<len(z):
        x[:len(z)-size]+=z[size:]

def seam(y):
    # Constant-power transition between independent noise fields.
    length=n(.5)
    a=np.linspace(0,np.pi*.5,length)
    y[:length]=y[:length]*np.sin(a)+y[-length:]*np.cos(a)
    return y[:-length]

def save(name,x,db,loop=False):
    if not loop:
        x[:24]*=np.linspace(0,1,24)
        x[-960:]*=np.linspace(1,0,960)
    x -= x.mean(axis=0)
    x *= 10**(db/20)/x.std()
    # Smooth exceptional attacks, leave headroom for Vorbis peaks.
    x=.76*np.tanh(x/.76)
    target=DST/(name+'.ogg')
    subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(SR),'-ac',str(x.ndim),
                    '-i','pipe:0','-c:a','libvorbis','-q:a','7',str(target)],
                   input=x.astype('<f4').tobytes(),check=True)
    print(name,round(20*np.log10(x.std()),1),'dBFS RMS',flush=True)

def field(place,duration):
    x=np.zeros((n(duration),2))
    wet=place in ('temple','prologue_deep')
    rain=place.startswith('rain')
    t=time(duration+.5)
    def wind(lo,hi,count):
        gust=.63+.21*np.sin(tau*t*count/duration)+.11*np.cos(tau*t*(count+2)/duration)
        return seam(band(t,lo,hi)*gust)
    # Shared low-end centre, independent lateral wind and surface reflections.
    x[:]+=wind(32,88 if wet else 142,6)[:,None]*.46
    for k in range(2):
        x[:,k]+=.28*wind(120,335 if wet else 700,3+k)
        if not wet:
            x[:,k]+=(.63 if rain else .085)*wind(750,2400 if place=='rain_in' else 7800,5+k)
    if rain:
        inside=place=='rain_in'
        a=time(.10)
        for _ in range(520):
            f=rng.uniform(460,1350)*(0.48 if inside else 1)
            y=modal(a,f,.013)+.65*amp(a,.0002,.004)*band(a,700,1950 if inside else 8700)
            add(x,rng.uniform(0,duration),y,rng.uniform(.3,1.45),rng.uniform(-.94,.94))
    elif wet:
        # Expanding bubbles ascend in uneven clusters. No artificial sonar cues.
        a=time(.14)
        for start in np.arange(1,duration,5.3):
            for _ in range(25):
                add(x,start+rng.exponential(.48),droplet(a,rng.uniform(230,1400)),
                    rng.uniform(.09,.55),rng.uniform(-.85,.85))
        a=time(9)
        for start in np.arange(0,duration,12.4):
            y=np.sin(tau*72*(a+.029*np.sin(a*1.3)))*np.sin(np.pi*a/9)**2
            add(x,start,y,.31,rng.uniform(-.4,.4))
        if place=='temple':
            for start in [4.1,23.4,42.3,68.4]:
                a=time(8)
                for d in [0,.072,.101,.19,.54]:
                    add(x,start+d,modal(a,110,2.2,(1,2.01,3.04,5.45),.18),
                        .31*np.exp(-d*6),rng.uniform(-.8,.8))
    else:
        # Stagger the incoming wall of water, whitecaps and receding shingle.
        for start in np.arange(0,duration,6.4 if place=='shore' else 8.7):
            a=time(10)
            start+=rng.uniform(-1,1)
            l=rng.uniform(.32,.71)*(1.5 if place=='shore' else 1)
            p=rng.uniform(-.63,.63)
            add(x,start,band(a,55,250)*amp(a,.85,2.0),l*2,p)
            add(x,start+1,band(a,440,2200)*amp(a,.24,1.7),l,p*.45)
            add(x,start+1.7,band(a,1500,8100)*amp(a,.54,1.4),l*.45,-p)
        if place in ('menu','graveyard','galleon'):
            for start in np.arange(4,duration,11.3):
                # Hull strain with pitch slips, followed by rope tension clicks.
                a=time(3)
                f=rng.uniform(60,110)
                y=modal(a+.00028*np.sin(46*a),f,.61,(1,2.02,3.18,5.09),.15)
                p=rng.uniform(-.85,.85)
                add(x,start,y,.62,p)
                for _ in range(8):
                    add(x,start+rng.exponential(.39),modal(time(.25),f*3,.033),.44,p)
        if place in ('port','graveyard'):
            # Distant chain against a mooring bollard, never a puzzle bell.
            for start in np.arange(7,duration,15.3):
                p=rng.uniform(-.72,.72)
                for _ in range(5):
                    add(x,start+rng.gamma(2,.17),modal(time(.9),rng.uniform(511,762),.14),.25,p)
        if place in ('menu','port'):
            a=time(6)
            for start in (19.3,53.7):
                add(x,start,modal(a,83,1.35,(1,2,3.015),.52),.42,-.56)
    save('amb_'+place,x,-25 if rain else -24,True)

def weather():
    for place in 'galleon graveyard port temple menu shore prologue_deep rain rain_in'.split():
        field(place,32 if place.startswith('rain') or place=='prologue_deep' else 76)
    for i in (1,2):
        t=time(10)
        y=band(t,33,87)*amp(t,.22,1.95)
        for start,level in [(0,1),(.16,.42),(.37,.34),(1.13,.27),(2.91,.15),(4,.08)]:
            a=time(10-start)
            roll=band(a,48,200)*amp(a,.023,.82)
            crack=band(a,180,3500)*amp(a,.002,.062)
            y[n(start):]+=level*(1.14*roll+(.55 if i==2 else 1.23)*crack)
        save('sfx_thunder_'+str(i),y,-23)

def step(surface,index):
    # Heel, toe and shear are independent events. Surfaces alter the decay and
    # resonance as well as the noise spectrum.
    pitch,decay,friction={
        'wood': (116,.051,1700),'wetwood': (109,.043,1200),
        'stone': (207,.021,4800),'metal': (184,.115,2900),
        'sand': (92,.024,6400),'rug': (74,.022,1020),'water': (84,.036,1580)
    }[surface]
    y=np.zeros(n(.68))
    for at,gain in ((.009,1), (rng.uniform(.06,.117),rng.uniform(.39,.75))):
        t=time(.5)
        f=pitch*rng.uniform(.89,1.1)
        y0=band(t,64,238)*amp(t,.004,.039)
        y0+=modal(t,f,decay,(1,1.78,2.62,4.71),.003)*(.48 if surface in ('rug','sand') else 1)
        y0+=band(t,320,friction)*amp(t,.0009,.014)*.4
        add(y,at,y0,gain)
    t=time(.37)
    scrape=amp(t,.024,.044)*band(t,456,friction)
    add(y,.122,scrape,.6 if surface in ('sand','rug') else .19)
    if surface=='metal':
        add(y,.009,modal(t,649*rng.uniform(.94,1.03),.091),.16)
    if surface in ('water','wetwood'):
        t=time(.11)
        for _ in range(35 if surface=='water' else 6):
            add(y,rng.uniform(.016,.24),droplet(t,rng.uniform(210,1800)),rng.uniform(.03,.33))
        add(y,.03,band(t,800,4600)*amp(t,.014,.045),.71 if surface=='water' else .22)
    if surface=='sand':
        for _ in range(110):
            add(y,rng.uniform(.01,.18),band(t[:500],2100,6400)*amp(t[:500],.00024,.002),.17)
    save('step_'+surface+'_'+str(index),y,-25 if surface=='rug' else -23)

def foley():
    for material in 'wood wetwood water metal stone sand rug'.split():
        for i in range(1,5):
            step(material,i)
    # Contact sound and mechanical release, in seconds, Hz and relative gain.
    actions={
        'lever':[(.01,234,.42),(.24,519,.46),(.28,101,1)],
        'dial_turn':[(.01,585,.8),(.07,627,.55),(.13,711,.43),(.24,273,1)],
        'door_unlock':[(.01,1240,.6),(.065,889,.53),(.18,262,.92),(.22,107,1)],
        'locked':[(.01,683,.47),(.05,179,.98),(.16,427,.52),(.21,116,.67)],
        'pickup':[(.041,461,.42),(.098,1222,.21)],
        'crate_thud':[(.01,85,1),(.056,199,.51),(.162,255,.21)],
        'mirror_turn':[(.01,163,.78),(.36,561,.48),(.69,182,1),(.73,997,.28)],
        'lantern_on':[(.005,732,.84),(.064,1132,.69),(.084,415,.62)],
        'lantern_off':[(.005,431,.7),(.037,1053,.43),(.07,278,.42)],
        'radio_click':[(.004,763,1),(.03,467,.65)],
        'tape_play':[(.01,498,.67),(.08,321,.64),(.11,114,.89),(.15,1021,.37)],
        'paper':[]
    }
    for name,events in actions.items():
        y=np.zeros(n(1.2 if name=='mirror_turn' else .8))
        for start,f,g in events:
            t=time(.41)
            z=modal(t,f,.054 if f<300 else .032)
            z+=band(t,138,4100)*amp(t,.0005,.014)*.45
            add(y,start,z,g)
        if name=='mirror_turn':
            t=time(.73)
            add(y,0,(band(t,103,562)+.46*band(t,803,2140))*np.sin(np.pi*t/.73)**1.7,.24)
        if name in ('paper','pickup','lever','lantern_on','lantern_off','tape_play'):
            t=time(.35)
            for _ in range(22 if name=='paper' else 8):
                lo,hi=(880,7600) if name=='paper' else (90,1970)
                z=band(t,lo,hi)*amp(t,rng.uniform(.002,.031),rng.uniform(.014,.056))
                add(y,rng.uniform(.008,.41 if name=='paper' else .21),z,.19)
        save('sfx_'+name,y,-24 if name in ('paper','pickup','radio_click') else -22)

def music():
    # Original theme in D minor. Felt hammers and bowed low strings share
    # an eight-bar pedal. The last chord resolves across the loop seam.
    x=np.zeros((n(80),2))
    for i,(root,notes) in enumerate([
        (38,[62,69,65,64]),(34,[62,69,72,69]),(41,[65,64,60]),
        (33,[64,62,61]),(38,[62,69,74,76]),(36,[72,67,64]),
        (34,[65,62,57,60]),(33,[64,61,57])]):
        for interval,g,p in [(0,.59,0),(7,.22,-.4),(12,.17,.38)]:
            a=time(14)
            f=440*2**((root+interval-69)/12)
            vib=.00012*np.sin(tau*4.41*a)+.00041*np.sin(tau*.312*a)
            z=sum(np.sin(tau*f*h*(a+vib)+rng.uniform(0,tau))/h**1.51 for h in range(1,10))
            z+=band(a,187,740)*.026
            add(x,10*i-2,z*np.sin(np.pi*a/14)**2,g,p)
        for j,note in enumerate(notes):
            f=440*2**((note-69)/12)
            t=time(8)
            start=i*10+[0,2.5,4.375,6.25][j]+rng.uniform(-.061,.061)
            for detune,pan in [(.9993,-.27),(1.0007,.29)]:
                z=modal(t,f*detune,1.52,(1,2.001,3.003,4.009,5.019),.009)
                z+=.23*band(t,130,680)*amp(t,.002,.028)
                add(x,start,z,rng.uniform(.24,.39),pan)
    for c in range(2):
        t=time(4.5)
        ir=band(t,132,3400)*amp(t,.035,.65)
        ir/=np.linalg.norm(ir)
        tail=fftconvolve(x[:,c],ir)*.37
        x[:,c]+=tail[:len(x)]
        x[:len(tail)-len(x),c]+=tail[len(x):]
    save('mus_menu',x,-23,True)

def verify():
    loops = list(DST.glob('amb_*.ogg'))+[DST/'mus_menu.ogg']
    effects = ['lever','paper','locked','lantern_on','lantern_off','pickup','dial_turn',
               'door_unlock','radio_click','mirror_turn','crate_thud','tape_play','thunder_1','thunder_2']
    files = loops+list(DST.glob('step_*.ogg'))+[DST/('sfx_'+s+'.ogg') for s in effects]
    assert len(files)==52, len(files)
    for p in files:
        stream = subprocess.check_output(['ffprobe','-v','error','-show_entries','stream=sample_rate,channels',
                                          '-of','csv=p=0',str(p)]).decode().strip()
        assert stream==('48000,2' if p in loops else '48000,1'), (p,stream)
        y = np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-xerror','-i',str(p),
                                                  '-f','f32le','-']),dtype='<f4')
        assert np.isfinite(y).all() and .012<y.std()<.13 and abs(y).max()<.99, p
        if p in loops:
            stereo=y.reshape(-1,2)
            assert stereo.mean(axis=1).std()>.6*stereo.std(), 'mono cancellation: '+p.name
            assert abs(stereo[0]-stereo[-1]).max()<.075, 'loop discontinuity: '+p.name
    print('Verified',len(files),'48 kHz files. Stereo loops checked for mono cancellation and discontinuities.')

if __name__=='__main__':
    if 'verify' in sys.argv[1:]:
        verify()
    for key,fn,seed in [('weather',weather,709),('music',music,710),('foley',foley,711)]:
        if len(sys.argv)==1 or key in sys.argv[1:]:
            rng=np.random.default_rng(seed)
            fn()
