"""Cennet's score, synthesised from nothing but numpy.
   /opt/homebrew/bin/blender -b --python tools/music.py -- [name ...]     (Blender's Python has numpy)
One theme, eight bars in D minor. Every chapter knows a little more of it; the last one plays it in D major."""
import numpy as np, sys, os, subprocess, wave
SR=44100; OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','Cennet','Resources','Audio'); TMP=os.environ.get('TMPDIR','/tmp')
rng=np.random.default_rng(7); N=lambda s:int(s*SR)
def hz(m): return 440*2**((m-69)/12)
NAMES={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def nt(s):
    a=NAMES[s[0]]; i=1
    while s[i] in '#b': a+=1 if s[i]=='#' else -1; i+=1
    return a+12*(int(s[i:])+1)
def fftfilt(x,f):
    n=len(x); X=np.fft.rfft(x); fr=np.fft.rfftfreq(n,1/SR); return np.fft.irfft(X*f(fr),n)
def lp(x,c,o=2): return fftfilt(x,lambda f:1/np.sqrt(1+(f/c)**(2*o)))
def hp(x,c,o=2): return fftfilt(x,lambda f:1/np.sqrt(1+(c/np.maximum(f,1e-3))**(2*o)))
def bp(x,c,q): return fftfilt(x,lambda f:1/np.sqrt(1+(q*(f/c-c/np.maximum(f,1e-3)))**2))
class Mix:
    def __init__(s,sec,tail=6): s.n=N(sec); s.b=np.zeros((2,N(sec+tail))); s.w=np.zeros_like(s.b)
    def add(s,x,t,g=1,pan=0,wet=.35):
        i=max(0,N(t)); x=x[:max(0,s.b.shape[1]-i)]; l=np.cos((pan+1)*np.pi/4)*g; r=np.sin((pan+1)*np.pi/4)*g
        s.b[0,i:i+len(x)]+=x*l; s.b[1,i:i+len(x)]+=x*r; s.w[0,i:i+len(x)]+=x*l*wet; s.w[1,i:i+len(x)]+=x*r*wet
    def done(s,rev=3.2,loop=True,peak=.8,dark=5200):
        n=s.b.shape[1]; L=N(rev*1.6); t=np.arange(L)/SR; out=s.b.copy()
        for c in range(2):
            ir=rng.standard_normal(L)*np.exp(-t*6.9/rev); lo=lp(ir,900); hi=lp(ir-lo,dark)*np.exp(-t*2.2/rev); ir=(lo+hi)*np.minimum(1,t/.018); ir/=np.sqrt((ir**2).sum())
            m=n+L; w=np.fft.irfft(np.fft.rfft(s.w[c]*.8+s.w[1-c]*.2,m)*np.fft.rfft(ir,m),m); out=np.pad(out,((0,0),(0,m-out.shape[1]))) if out.shape[1]<m else out; out[c,:m]+=w*1.5
        if loop: o=out[:,:s.n].copy(); r=out[:,s.n:]; k=min(r.shape[1],s.n); o[:,:k]+=r[:,:k]; out=o   # the tail returns at the beginning: seamless
        out=np.tanh(out/np.abs(out).max()*1.15)/np.tanh(1.15)*peak; return out
def save(name,x,q=5):
    p=os.path.join(TMP,name+'.wav'); d=(np.clip(x.T,-1,1)*32767).astype('<i2'); w=wave.open(p,'wb'); w.setnchannels(x.shape[0]); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes()); w.close()
    import aud; o=os.path.join(OUT,name+'.ogg'); aud.Sound.file(p).write(o,SR,x.shape[0],aud.FORMAT_FLOAT32,aud.CONTAINER_OGG,aud.CODEC_VORBIS,q*32000); os.remove(p); print(name,round(x.shape[1]/SR,1),'s')
# instruments ---------------------------------------------------------------
def env(n,a,r,s=1.0):
    e=np.ones(n)*s; k=min(N(a),n); e[:k]=np.sin(np.linspace(0,np.pi/2,k))**2*s; k=min(N(r),n); e[-k:]*=np.cos(np.linspace(0,np.pi/2,k))**2; return e
def piano(m,dur=4,v=.7,felt=1):
    f=hz(m); n=N(min(9,dur+2.5)); t=np.arange(n)/SR; x=np.zeros(n); B=.00035*2**((m-60)/14)
    for k in range(1,22):
        fk=f*k*np.sqrt(1+B*k*k)
        if fk>9000: break
        a=np.exp(-k*(.34+.22*felt)*(1.25-.5*v))/(1+.02*k)*(1+.35*np.sin(k*2.1)); d=(.55+m*.012)*(1+.33*k)
        for det in (-.35,.4): x+=a*np.sin(2*np.pi*(fk+det*.6*k**.3)*t+rng.random()*6.28)*(np.exp(-t*d*1.9)*.7+np.exp(-t*d*.45)*.3)
    h=lp(rng.standard_normal(n),700)*np.exp(-t*55)*.9; x+=h*(.25+.5*v); x*=np.minimum(1,t/.004); r=N(dur); 
    if r<n: x[r:]*=np.exp(-np.arange(n-r)/SR*3.2)
    return x*v*.22
def strings(m,dur,v=.6,a=.9,r=1.4,bright=1.0,vib=1,nv=7):
    n=N(dur+r); t=np.arange(n)/SR; f=hz(m); x=np.zeros(n)
    for i in range(nv):
        vb=1+vib*.0032*np.sin(2*np.pi*(4.8+.7*rng.random())*t+rng.random()*6)*np.minimum(1,t/1.2)+.0012*np.sin(2*np.pi*.3*t+rng.random()*6); ph=2*np.pi*np.cumsum(f*(1+(rng.random()-.5)*.007)*vb)/SR+rng.random()*6
        for k in range(1,int(min(26,9000/f))+1): x+=np.sin(k*ph)/k*np.exp(-k*.05)
    x=lp(x,(900+f*2.2)*bright,1); x+=.35*bp(x,480,2.5)+.25*bp(x,1250,3); return x/nv*env(n,a,r)*v*.30
def cello(m,dur,v=.7,a=.16,r=.5): 
    n=N(dur+r); t=np.arange(n)/SR; f=hz(m); vb=1+.0055*np.sin(2*np.pi*5.3*t)*np.clip((t-.25)/.7,0,1); ph=2*np.pi*np.cumsum(f*vb)/SR; x=sum(np.sin(k*ph+k*.7)/k**.95*(1+.5*np.sin(k*1.7)) for k in range(1,int(min(30,8000/f))+1))
    x+=.05*bp(rng.standard_normal(n),f*3,1); x=lp(x,1800+900*v,1); x+=.5*bp(x,230,3)+.45*bp(x,520,3)+.3*bp(x,1500,4); e=env(n,a,r)*(.75+.25*np.sin(np.linspace(0,np.pi,n))); return x*e*v*.17
def ney(m,dur,v=.6,a=.22,r=.5):
    n=N(dur+r); t=np.arange(n)/SR; f=hz(m); sc=1-.035*np.exp(-t*9); vb=sc*(1+.006*np.sin(2*np.pi*4.6*t)*np.clip((t-.5)/.9,0,1)); ph=2*np.pi*np.cumsum(f*vb)/SR; x=np.sin(ph)+.42*np.sin(2*ph+.5)+.20*np.sin(3*ph)+.07*np.sin(4*ph)+.04*np.sin(5*ph)
    b=rng.standard_normal(n); x+=(bp(b,f*2,3)*.9+bp(b,f*3.1,4)*.5+hp(b,3500)*.07)*(.35+.6*np.exp(-t*5)); return x*env(n,a,r)*v*.16
def box(m,v=.6,dec=2.4):
    n=N(5); t=np.arange(n)/SR; f=hz(m); x=sum(a*np.sin(2*np.pi*f*k*t)*np.exp(-t*d) for k,a,d in((1,1,dec*.55),(2.01,.28,dec*1.1),(5.4,.22,dec*3.5),(8.9,.09,dec*7))); x+=bp(rng.standard_normal(n),f*7,2)*np.exp(-t*120)*.6; return x*np.minimum(1,t/.002)*v*.17
def choir(m,dur,v=.6,a=1.2,r=1.8,vow=(700,1150,2700)):
    n=N(dur+r); t=np.arange(n)/SR; f=hz(m); x=np.zeros(n)
    for i in range(8):
        vb=1+.006*np.sin(2*np.pi*(4.9+.8*rng.random())*t+rng.random()*6)*np.minimum(1,t/1.5)+.003*np.sin(2*np.pi*.23*t*(1+rng.random())+rng.random()*6); ph=2*np.pi*np.cumsum(f*(1+(rng.random()-.5)*.011)*vb)/SR+rng.random()*6
        for k in range(1,int(min(22,7000/f))+1): x+=np.sin(k*ph)/k**.9
    y=sum(g*bp(x,c,q) for c,g,q in((vow[0],1,5),(vow[1],.6,7),(vow[2],.22,9)))+.12*lp(x,500); y+=bp(rng.standard_normal(n),2600,1.5)*.12; return y/8*env(n,a,r)*v*.50
def hum(m,dur,v=.6):
    n=N(dur+.3); t=np.arange(n)/SR; f=hz(m)*(1-.03*np.exp(-t*10)); vb=1+.004*np.sin(2*np.pi*5.1*t)*np.clip((t-.3)/.6,0,1)+.0025*np.sin(2*np.pi*1.3*t); ph=2*np.pi*np.cumsum(f*vb)/SR; x=sum(np.sin(k*ph)/k**1.7 for k in range(1,9)); x=x+.5*bp(x,300,3)+.18*bp(x,2500,5); x+=bp(rng.standard_normal(n),900,1)*.04; return x*env(n,.09,.22)*v*.2
def drum(v=.7,f0=62): n=N(2.2); t=np.arange(n)/SR; return (np.sin(2*np.pi*(f0*t+f0*.35*(1-np.exp(-t*22))/22*4))*np.exp(-t*3.4)+lp(rng.standard_normal(n),900)*np.exp(-t*42)*.5)*v*.75
def bendir(v=.6): n=N(1); t=np.arange(n)/SR; return (np.sin(2*np.pi*(98*t+3*(1-np.exp(-t*40))))*np.exp(-t*8)+bp(rng.standard_normal(n),1900,.9)*np.exp(-t*16)*.55)*v*.5
def drone(m,dur,v=.5): 
    n=N(dur+4); t=np.arange(n)/SR; f=hz(m); x=sum(np.sin(2*np.pi*f*k*(1+.0008*np.sin(2*np.pi*.07*t+k))*t+k)/k**1.4*(.6+.4*np.sin(2*np.pi*(.05+.017*k)*t+k*2)) for k in range(1,12)); return x*env(n,4,4)*v*.16
def air(dur,v=.3): n=N(dur); x=rng.standard_normal(n); t=np.arange(n)/SR; lfo=.55+.45*np.sin(2*np.pi*t*round(dur/11)/dur); y=bp(x,420,.8)*lfo+bp(x,1300,1.2)*(1-lfo)*.5; return y*v*.16
# the theme: (note, beats) ---------------------------------------------------
TH=[('A4',1),('D5',1),('E5',.5),('F5',1.5), ('F5',1),('E5',.5),('D5',2.5), ('A4',1),('C5',1),('F5',1),('A5',1), ('G5',1.5),('F5',.5),('E5',2),
    ('Bb4',1),('D5',1),('G5',1.5),('F5',.5), ('F5',1),('E5',.5),('D5',2.5), ('D5',1),('F5',1),('E5',1),('D5',1), ('C#5',2.5),('E5',1.5)]
TE=TH[:-2]+[('D5',4)]
CH=['D2 A3 D4 F4','Bb1 F3 D4 F4','F2 C4 F4 A4','C2 G3 E4 G4','G2 Bb3 D4 G4','D2 A3 D4 F4','Bb1 F3 Bb3 D4','A1 E3 A3 C#4']
def maj(s,b): # D minor -> D major, chord by chord
    return s.replace('Bb','B').replace('F','F#').replace('C5','C#5').replace('C##','C#').replace('F##','F#')
CM=['D2 A3 D4 F#4','B1 F#3 D4 F#4','G2 B3 D4 A4','A1 E3 C#4 E4','G2 B3 D4 G4','D2 A3 F#4 A4','E2 B3 D4 G4','A1 E3 A3 C#4']
TMJ=[('A4',1),('D5',1),('E5',.5),('F#5',1.5), ('F#5',1),('E5',.5),('D5',2.5), ('A4',1),('D5',1),('F#5',1),('B5',1), ('A5',1.5),('F#5',.5),('E5',2),
    ('B4',1),('D5',1),('G5',1.5),('F#5',.5), ('F#5',1),('E5',.5),('D5',2.5), ('D5',1),('G5',1),('F#5',1),('E5',1), ('E5',2.5),('C#5',1.5)]
def sing(mx,th,t0,b,fn,g,pan=0,wet=.5,tr=0,leg=1.0,**k):
    t=t0
    for i,(n,d) in enumerate(th): mx.add(fn(nt(n)+tr,d*b*leg,**k),t+(rng.random()-.5)*.02,g,pan,wet); t+=d*b
def pads(mx,ch,t0,bar,fn,g,wet=.5,skipbass=False,tr=0,**k):
    for i,c in enumerate(ch):
        for j,n in enumerate(c.split()):
            if skipbass and j==0: continue
            mx.add(fn(nt(n)+tr,bar,**k),t0+i*bar,g*(1.1 if j==0 else .8),(-.5+j*.33),wet)
def arp(mx,ch,t0,bar,fn,g,pat=(0,1,2,3,2,1,2,3),wet=.5,tr=0,vary=True,**k):
    for i,c in enumerate(ch):
        ns=[nt(x) for x in c.split()]
        for j,p in enumerate(pat): mx.add(fn(ns[p]+tr,**k),t0+i*bar+j*bar/len(pat)+(rng.random()*.014),g*(1 if j%4==0 else .72)*(1+(rng.random()-.5)*.25*vary),-.3+.2*p,wet)
P=lambda d,v:(lambda m,**k:piano(m,d,v))
def desk():   # night, one lamp: only half of the theme, and gaps
    b=1.0; m=Mix(64); m.add(air(64,.5),0,.6,0,.1); [m.add(drone(38,30,.5),t,1,0,.4) for t in(0,32)]
    for i,c in enumerate(CH+CH): ns=[nt(x) for x in c.split()]; m.add(piano(ns[0]+12,5,.38),i*4,1,-.3,.6); m.add(piano(ns[2]+12*(i%2),4,.26),i*4+2+(i%3)*.5,1,.3,.7)
    sing(m,TH[:4],8,b,lambda n,d:piano(n,d+1,.45),1,.1,.7); sing(m,TH[14:18],36,b,lambda n,d:piano(n,d+1,.45),1,.1,.7); pads(m,CH[4:],32,4,strings,.30,.7,True,v=.4,a=2); return m.done(4)
def dot():    # paper, first lines: pizzicato steps, ney
    b=.72; bar=4*b; m=Mix(bar*24)
    for r in range(3): arp(m,CH,r*8*bar,bar,lambda n:box(n+12,.42,3.4) if r else box(n+12,.32,4),.55,(0,2,1,3,2,3,1,2),.45)
    for r in range(3):
        for i in range(32): m.add(piano(nt(CH[i//4].split()[0 if i%4==0 else 1])+(12 if i%4==0 else 0),.5,.42 if i%4==0 else .26),(r*32+i)*b,1,-.2,.35)
    pads(m,CH,8*bar,bar,strings,.36,.6,v=.5,a=1.1); pads(m,CH,16*bar,bar,strings,.42,.6,v=.55,a=1.1); sing(m,TH,8*bar,b,ney,.95,.15,.65,-12,v=.62); sing(m,TE,16*bar,b,lambda n,d:piano(n,d+.8,.62),1.05,.05,.55); sing(m,TE,16*bar,b,ney,.4,.4,.7,v=.5); return m.done(3)
def listen(): # the others: cello speaks, nobody answers
    b=.94; bar=4*b; m=Mix(bar*24); m.add(drone(38,bar*22,.4),0,1,0,.4)
    for r in range(3):
        pads(m,CH,r*8*bar,bar,strings,.34+.05*r,.6,v=.5,a=1.5,bright=.8); arp(m,CH,r*8*bar,bar,P(3,.34),.75,(1,2,3,2),.6)
    sing(m,TH,0,b,cello,.95,-.15,.45,-24,.98); sing(m,TE,8*bar,b,cello,1,-.15,.45,-12,.98,v=.8); sing(m,TH,16*bar,b,cello,1,-.2,.45,-12,.98,v=.8); sing(m,TH,16*bar+2*b,b,ney,.45,.4,.8,-12,v=.5); return m.done(3.6)
def loop():   # the labyrinth: one bar, over and over, that never resolves
    b=.75; bar=4*b; m=Mix(bar*24); [m.add(drone(n,bar*11,.7),t*bar,1,0,.4) for n in(26,38) for t in(0,12)]
    seq=[nt(x) for x in('D4','A4','Bb4','A4','E5','A4','F5','E5')]
    for i in range(192):
        g=.5+.5*np.sin(np.pi*(i%96)/96)**2; m.add(box(seq[i%8]+(12 if i%16>=8 else 0),.5,3),i*b/2,.42*g+.15,.6*np.sin(i*.7),.7)
    for i in range(24): m.add(drum(.5,46),i*bar,.8 if i%2==0 else .45,0,.5); m.add(choir(nt(('D3','D3','Eb3','D3')[i%4]),bar,.5,vow=(420,800,2300)),i*bar,.55,-.4,.7); m.add(choir(nt(('A3','Bb3','Bb3','A3')[i%4]),bar,.45,vow=(420,800,2300)),i*bar,.5,.4,.7)
    for i in range(0,24,4): m.add(ney(nt(('D5','C#5','Eb5')[i//4%3])-12,bar*1.6,.5),i*bar+bar*2,.6,.2,.9)
    return m.done(5,dark=4000)
def child():  # someone small is humming it, a little out of tune
    b=.98; bar=4*b; m=Mix(bar*16); m.add(air(bar*16,.3),0,.5,0,.1)
    sing(m,TE,0,b,lambda n,d:hum(n-(.18 if d>1 else 0),d*.95,.75),.95,.12,.4); sing(m,TE,8*bar,b,lambda n,d:hum(n,d*.95,.75),.8,.12,.4); arp(m,CH,8*bar,bar,lambda n:box(n+24,.4,3),.42,(1,3,2,3),.6); arp(m,CH,0,bar,P(4,.30),.75,(0,2),.6,12); arp(m,CH,8*bar,bar,P(4,.36),.8,(0,1,3,2),.6); pads(m,CH,8*bar,bar,strings,.34,.7,True,v=.45,a=1.6); return m.done(3.2)
def bloom():  # colour: the same tune, awake
    b=.60; bar=4*b; m=Mix(bar*40); 
    for r in range(5):
        g=(.55,.8,1,.8,1.1)[r]; t=r*8*bar; pads(m,CM,t,bar,strings,.40*g,.55,v=.62,a=.6,bright=1.25); arp(m,CM,t,bar,P(1.6,.55),.8*g,(0,1,2,3,2,3,1,2),.45,0)
        if r>0: 
            for i in range(32): 
                for o,v in((0,.7),(1.5,.35),(2,.45),(3,.3),(3.5,.3)) : m.add(bendir(v),t+i*0+((i*4+o)*b if i<8 else 1e9 if False else 0) ,.0) if i>=8 else m.add(bendir(v),t+(i*4+o)*b,.55*g,.15,.3)
            for i in range(8): m.add(drum(.6,54),t+i*bar,.8*g,0,.3)
        if r>=2: pads(m,CM,t,bar,choir,.34*g,.7,True,v=.6,a=.7)
        if r in(1,2,4): sing(m,TMJ,t,b,ney if r==1 else strings,1.1 if r==1 else 1.5,.1,.55,0 if r!=1 else -12,v=.7,**({} if r==1 else dict(a=.12,r=.5,bright=1.6)))
        if r in(2,4): sing(m,TMJ,t,b,lambda n,d:piano(n,d+.6,.75),.8,-.1,.5,12)
        if r==3: sing(m,TMJ,t,b,lambda n,d:choir(n,d*.95,.75,.15,.6),1.1,0,.8)
    return m.done(3.4,peak=.85)
def portrait(): # not a loop. dawn, every line comes home, then the voice of the whole room
    b=1.0; bar=4; m=Mix(136,8); t=0
    arp(m,CM,0,bar,P(5,.36),.85,(0,2,1,3),.65); sing(m,TMJ,0,b,lambda n,d:piano(n,d+1.5,.52),1,.05,.65)
    pads(m,CM,32,bar,strings,.42,.6,v=.6,a=1.4); arp(m,CM,32,bar,P(3,.5),.8,(0,1,2,3,2,3,1,2),.5); sing(m,TMJ,32,b,cello,1.05,-.2,.5,-12,1,v=.85); sing(m,TMJ,32,b,ney,.55,.35,.7,0,v=.5)
    end=TMJ[:-2]+[('D5',4)]
    pads(m,CM[:7]+['D2 A3 D4 F#4'],64,bar,strings,.60,.6,v=.8,a=.7,bright=1.4); pads(m,CM[:7]+['D2 A3 D4 F#4'],64,bar,choir,.62,.8,v=.8,a=.8); pads(m,CM[:7]+['D2 A3 D4 F#4'],64,bar,choir,.40,.8,True,12,v=.7,a=.9); arp(m,CM,64,bar,P(2,.75),.95,(0,1,2,3,2,3,1,2),.45,12); sing(m,end,64,b,strings,1.9,.05,.6,0,v=.9,a=.10,r=.6,bright=1.8); sing(m,end,64,b,lambda n,d:choir(n,d*.96,.9,.12,.7),1.5,0,.8); sing(m,end,64,b,lambda n,d:piano(n,d+1,.9),1,-.1,.5,12)
    for i in range(8): m.add(drum(.9,50),64+i*4,1.1,0,.4); m.add(drum(.6,50),64+i*4+2.5,.7,0,.4)
    for i in range(24): m.add(drum(.25+.025*i,50),60+i*4/24,.5+.02*i,0,.4)
    m.add(piano(nt('D2'),8,.8),96,1.1,-.2,.6); arp(m,CM[:4],100,bar*1.25,P(5,.36),.8,(0,2,3),.7); sing(m,TMJ[:7],100,1.25,lambda n,d:hum(n,d*.95,.8),.9,.1,.5); sing(m,[('A4',1.5),('E5',1.5),('D5',5)],118,1.25,lambda n,d:piano(n,d+3,.42),1,.05,.7); m.add(piano(nt('D3'),8,.4),121.7,1,-.2,.7); m.add(piano(nt('D6'),6,.25),125,1,.3,.9)
    x=m.done(4.5,loop=False,peak=.9); return x[:,:N(140)]*np.concatenate([np.ones(N(130)),np.cos(np.linspace(0,np.pi/2,N(140)-N(130)))**2])
# sounds ----------------------------------------------------------------------
def sfx():
    os.makedirs(OUT,exist_ok=True); st=lambda x:np.vstack([x,x])
    def S(name,x,rev=1.4,wet=.3,pk=.8,loop=False,sec=None):
        m=Mix(len(x)/SR,2 if not loop else 1); m.add(x,0,1,0,wet); save(name,m.done(rev,loop,pk) if wet>0 else st(x/np.abs(x).max()*pk),4)
    n=N(4); t=np.arange(n)/SR; g=np.interp(t*37%len(t),np.arange(400)/100*1.0,rng.random(400)); x=bp(rng.standard_normal(n),3300,.8)*(.5+.5*lp(rng.standard_normal(n),14)/.03*.02+.5)+bp(rng.standard_normal(n),900,1)*.35; k=N(.2); x[:k]=x[:k]*np.linspace(0,1,k)+x[-k:]*np.linspace(1,0,k); S('pen',x[:-k],wet=0,pk=.5)
    n=N(4); x=bp(rng.standard_normal(n),1500,.6)*(.6+.4*np.sign(np.sin(np.arange(n)/SR*2*np.pi*23))*lp(rng.random(n),40)); x[:k]=x[:k]*np.linspace(0,1,k)+x[-k:]*np.linspace(1,0,k); S('crayon',x[:-k],wet=0,pk=.5)
    n=N(3.4); t=np.arange(n)/SR; w=rng.standard_normal(n); S('inhale',(bp(w,1500,1.1)*(t/3.4)**1.2+bp(w,3200,1.5)*.5*(t/3.4)**2)*np.minimum(1,(3.4-t)/.25),wet=.25,pk=.4); S('exhale',(bp(w,700,1)*np.minimum(1,t/.25)*np.exp(-t*.9)+bp(w,1700,1.4)*.4*np.exp(-t*1.4)*np.minimum(1,t/.2)),wet=.25,pk=.4)
    n=N(3); t=np.arange(n)/SR; w=rng.standard_normal(n); S('whoosh',bp(w,600,1)*np.exp(-((t-1)/.45)**2)+bp(w,2400,1.3)*.5*np.exp(-((t-1.15)/.3)**2),2,.4,.6)
    n=N(1.2); t=np.arange(n)/SR; S('heart',(np.sin(2*np.pi*48*t)*np.exp(-t*13)+.7*np.where(t>.26,np.sin(2*np.pi*42*(t-.26))*np.exp(-np.maximum(t-.26,0)*13),0)),.8,.15,.9)
    m=Mix(3,3); [m.add(box(nt(a),.7,2),i*.07,1,-.4+.2*i,.6) for i,a in enumerate(('D5','A5','D6','E6','A6'))]; save('open',m.done(3,False,.55),4)
    m=Mix(4,4); [m.add(piano(nt(a),5,.7),i*.04,1,-.3+.15*i,.6) for i,a in enumerate(('D3','A3','D4','F4','A4','E5'))]; save('gate',m.done(3.5,False,.7),4)
    n=N(1.4); t=np.arange(n)/SR; c=sum(np.where(t>d,rng.standard_normal(n)*np.exp(-np.maximum(t-d,0)*90),0)*g for d,g in((0,1),(.05,.5),(.11,.7),(.24,.35),(.4,.2))); S('crack',hp(c,700)+drum(.5,70)[:n]*.5,1.6,.35,.8)
    n=N(1.1); t=np.arange(n)/SR; S('page',bp(rng.standard_normal(n),2600,.7)*np.exp(-((t-.35)/.16)**2)*(1+.6*np.sin(t*190)),.8,.15,.45)
    m=Mix(6,5); m.add(drum(1,44),0,1.2,0,.6); [m.add(choir(nt(a),3.5,.8,.4,2.4),.05,.8,-.5+.25*i,.9) for i,a in enumerate(('D3','A3','D4','F#4','A4'))]; [m.add(box(nt(a),.6,1.4),.2+i*.09,.5,.5*np.sin(i),.9) for i,a in enumerate(('D5','F#5','A5','D6','F#6','A6','D7'))]; save('light',m.done(5,False,.85),5)
    for a in('D4','E4','F4','F#4','G4','A4','Bb4','B4','C5','C#5','D5','E5','F5','F#5','G5','A5','D6'): 
        m=Mix(2.6,.6); m.add(piano(nt(a),1.6,.5),0,1,0,.35); m.add(box(nt(a)+12,.22,3),0,.6,0,.5); save('n_'+a.replace('#','s'),m.done(1.8,False,.6)[:, :N(2.9)],3)
if __name__=='__main__':
    want=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    all_=dict(desk=desk,dot=dot,listen=listen,loop=loop,child=child,bloom=bloom,portrait=portrait)
    for k in(want or list(all_)+['sfx']): sfx() if k=='sfx' else save(k,all_[k]())
