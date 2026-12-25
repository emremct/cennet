"""How Cennet holds her pen: least squares on her own hand, so that thumb, first and middle finger touch it and the side of the hand lies on the paper.
Prints the turns of the finger bones that are written in Her.cs (Grip...).  blender -b --python art/grip.py"""
import struct,sys,os,math,json,numpy as np
F=os.path.join(os.path.dirname(os.path.abspath(sys.argv[sys.argv.index('--python')+1])),'../Assets/Cennet/Resources/Real/cennet.bytes')
d=open(F,'rb').read(); o=4
def i32():
    global o; v=struct.unpack_from('<i',d,o)[0]; o+=4; return v
def s():
    global o; n=i32(); v=d[o:o+n].decode(); o+=n; return v
def arr(t,n,c=1):
    global o; a=np.frombuffer(d,t,n*c,o); o+=a.nbytes; return a.reshape(-1,c) if c>1 else a
nb=i32(); names=[];par=[];head=[]
for _ in range(nb): names.append(s()); par.append(i32()); head.append(arr('<f4',3).copy())
head=np.array(head); bi={n:i for i,n in enumerate(names)}
meshes={}
for _ in range(i32()):
    nm,mt=s(),s(); nv,ni=i32(),i32(); P=arr('<f4',nv,3);N=arr('<f4',nv,3);U=arr('<f4',nv,2);C=arr('u1',nv,4);I=arr('u1',nv,4);W=arr('<f4',nv,4);T=arr('<i4',ni)
    for _ in range(i32()): s(); c=i32(); arr('<i4',c); arr('<f4',c,3)
    meshes[nm]=(P,N,I,W,T,mt)
P,N,I,W,T,mt=meshes['skin']; NP,NN,NI,NW,NT,_=meshes['nails']; H=lambda n:head[bi[n]]; unit=lambda v:v/np.linalg.norm(v)
def rv(v):
    a=np.linalg.norm(v)
    if a<1e-9: return np.eye(3)
    k=v/a; K=np.array([[0,-k[2],k[1]],[k[2],0,-k[0]],[-k[1],k[0],0]]); return np.eye(3)+math.sin(a)*K+(1-math.cos(a))*K@K
wr=H('wrist.R'); f=unit(H('finger3-1.R')-wr); across=H('finger2-1.R')-H('finger5-1.R'); across=unit(across-f*(across@f))
fin={}
for k in range(1,6):
    b=bi[f'finger{k}-3.R']; nm=(NI[np.arange(len(NI)),NW.argmax(1)]==b); nn=unit(NN[nm].mean(0)); nc=NP[nm].mean(0); j=[H(f'finger{k}-{i}.R') for i in(1,2,3)]; m=(I[np.arange(len(I)),W.argmax(1)]==b); d3=P[m]@unit(nc-j[2]); 
    dr=unit(j[2]-j[1]) if k>1 else unit(j[2]-j[1]); padn=unit(-(nn-dr*(nn@dr))); ax=unit(np.cross(dr,padn)); L=((P[m]-j[2])@dr).max(); sel=m&(((P-j[2])@dr)>L*.35)&(((P-j[2])@dr)<L*.80)
    def surf(n): q=P[sel]; c=j[2]+dr*L*.58; w=(q-c)@n-3*np.abs((q-c)@np.cross(n,dr))-.6*np.abs((q-c)@dr); return q[w.argmax()]
    side=unit(np.cross(padn,dr)); side=side if side@across>0 else -side; fin[k]=dict(j=j,dr=dr,padn=padn,ax=ax,L=L,pad=surf(padn),sn=unit(side*.85+padn*.5),sp=surf(unit(side*.85+padn*.5))); print(k,'len',round(L,4),'padn',padn.round(2),'ax',ax.round(2),'pad',(fin[k]['pad']-j[2]).round(4))
palm=unit(np.cross(f,across)); palm=palm if palm@fin[3]['padn']>0 else -palm; print('f',f.round(2),'across',across.round(2),'palm',palm.round(2))
D=math.radians; R0=.0045
# x: index mcp,abd,pip,dip | middle mcp,abd,pip,dip | thumb rv3, flex2, flex3 | pen tip 3 (rel to index mcp, in f/across/palm), pen dir az,el
prior=np.array([D(42),D(0),D(38),D(12), D(50),D(0),D(52),D(26), 0,0,0,D(12),D(22), .055,.0,.075, 0,0]); sig=np.array([D(14),D(5),D(14),D(8),D(14),D(5),D(14),D(8),D(16),D(16),D(16),D(14),D(16),.02,.02,.02,.5,.5]); B=np.stack([f,across,palm],1)
def fk(k,x):
    F=fin[k]; j=F['j']
    if k==1: r1=rv(x[8:11]); r2=rv(F['ax']*x[11]); r3=rv(F['ax']*x[12])
    else:
        o=0 if k==2 else 4; ab=unit(np.cross(F['ax'],F['dr'])); r1=rv(F['ax']*x[o])@rv(ab*x[o+1]); r2=rv(F['ax']*x[o+2]); r3=rv(F['ax']*x[o+3])
    a=r1; b_=a@r2; c=b_@r3; p2=j[0]+a@(j[1]-j[0]); p3=p2+b_@(j[2]-j[1]); return (r1,r2,r3),(a,b_,c),(j[0],p2,p3)
def pen(x): tip=fin[2]['j'][0]+B@x[13:16]; u=unit(B@np.array([-math.cos(x[17])*math.cos(x[16]+.35),math.cos(x[17])*math.sin(x[16]+.35),-math.sin(x[17]+.55)])); return tip,u
def res(x):
    r=list((x-prior)/sig*.55); tip,u=pen(x)
    def touch(k,p,n,s0,sw):
        _,(a,b_,c),(p1,p2,p3)=fk(k,x); q=p3+c@(p-fin[k]['j'][2]); nn=c@n; s=(q-tip)@u; e=q-tip-u*s; d=np.linalg.norm(e); r.append((d-R0)/.0004); r.extend((nn+e/max(d,1e-6))/.28); r.append((s-s0)/sw)
    touch(2,fin[2]['pad'],fin[2]['padn'],.031,.004); touch(1,fin[1]['pad'],fin[1]['padn'],.036,.004); touch(3,fin[3]['sp'],fin[3]['sn'],.023,.004)
    m=fin[2]['j'][0]+B@np.array([.006,.010,-.006]); s=(m-tip)@u; e=m-tip-u*s; r.append((np.linalg.norm(e)-.0135)/.0015); e2=(tip+u*s-m); r.append((e2@across-.006)/.004) # leans on the side of the first knuckle
    return np.array(r)
x=prior.copy(); lam=1e-2; r=res(x); c=r@r
for it in range(400):
    J=np.stack([(res(x+np.eye(len(x))[i]*1e-6)-r)/1e-6 for i in range(len(x))],1); A=J.T@J; st=np.linalg.solve(A+lam*np.diag(np.diag(A)+1e-9),-J.T@r); y=x+st; ry=res(y); cy=ry@ry
    if cy<c: 
        if c-cy<1e-9: break
        x,r,c=y,ry,cy; lam=max(lam*.4,1e-7)
    else: lam=min(lam*3,1e6)
print('cost',round(c,2)); print('deg index',np.degrees(x[:4]).round(1),'middle',np.degrees(x[4:8]).round(1),'thumb',np.degrees(x[8:13]).round(1),'pen',x[13:16].round(4),x[16:].round(2)); print('contacts',r[18:].round(2))
# all bones
rot={}
for k in(1,2,3): (a,b_,c_),_,_=fk(k,x); rot.update({f'finger{k}-1':a,f'finger{k}-2':b_,f'finger{k}-3':c_})
for k,(a1,a2,a3) in{4:(x[4]+D(5),x[6]+D(5),D(32)),5:(x[4]+D(6),x[6]+D(2),D(30))}.items():
    ax=fin[k]['ax']; rot.update({f'finger{k}-1':rv(ax*a1),f'finger{k}-2':rv(ax*a2),f'finger{k}-3':rv(ax*a3)})
G=[np.eye(3) for _ in names]; Tm=[h.copy() for h in head]
for i,n in enumerate(names):
    if not n.endswith('.R') or not('finger' in n or 'metacarpal' in n): continue
    p=par[i]; l=rot.get(n[:-2],np.eye(3)); G[i]=G[p]@l; Tm[i]=Tm[p]+G[p]@(head[i]-head[p])
G=np.array(G);Tm=np.array(Tm)
def skin(P,I,W): q=np.einsum('nkij,nkj->nki',G[I],P[:,None]-head[I])+Tm[I]; return (q*W[...,None]).sum(1)
hb=[i for i,n in enumerate(names) if n.endswith('.R') and('finger' in n or 'metacarpal' in n or n=='wrist.R')]; hs=np.isin(I[np.arange(len(I)),W.argmax(1)],hb); Q=skin(P,I,W); tip,u=pen(x)
q=Q[hs]; s=(q-tip)@u; d=np.linalg.norm(q-tip-np.outer(s,u),axis=1); m=(s>.012)&(s<.13); print('deepest skin inside pen mm',round(1000*(R0-d[m].min()),2),'count inside',int((d[m]<R0-.0005).sum()))
dom=I[np.arange(len(I)),W.argmax(1)][hs]
for i in hb: 
    k=(dom==i)&m
    if k.any() and d[k].min()<R0-.0005: print('  ',names[i],round(1000*(R0-d[k].min()),2),(d[k]<R0-.0005).sum())
# how the hand lies on the paper: right x, up y, forward z
best=None
for el in range(48,64,2):
    for az in range(-10,75,5):
        up=np.array([math.cos(D(el))*math.cos(D(az)),math.sin(D(el)),-math.cos(D(el))*math.sin(D(az))])
        v=np.cross(u,up); R1=rv(v/np.linalg.norm(v)*math.acos(np.clip(u@up,-1,1)))
        for ro in range(0,360,5):
            Rw=rv(up*D(ro))@R1; z=(q-tip)@Rw.T; low=z[:,1].min(); arm=Rw@(-f); want=unit(np.array([.50,.10,-.85])); bkz=(Rw@(-palm))[1]; ul=z[np.isin(dom,[bi['metacarpal4.R'],bi['wrist.R'],bi['finger5-1.R']])][:,1].min()
            c=((low-.0008)/.002)**2+(max(0,ul-.004)/.004)**2+(1-arm@want)*22+max(0,.2-bkz)*8+((el-55)/8)**2
            if best is None or c<best[0]: best=(c,el,az,ro,low,ul,arm,bkz,Rw)
print('lay',[b if not isinstance(b,np.ndarray) else b.round(2).tolist() for b in best[:8]]); Rw=best[8]
def quat(M):
    w=math.sqrt(max(0,1+M[0,0]+M[1,1]+M[2,2]))/2; 
    if w>1e-3: return [(M[2,1]-M[1,2])/(4*w),(M[0,2]-M[2,0])/(4*w),(M[1,0]-M[0,1])/(4*w),w]
    x_=math.sqrt(max(0,1+M[0,0]-M[1,1]-M[2,2]))/2; return [x_,(M[0,1]+M[1,0])/(4*x_),(M[0,2]+M[2,0])/(4*x_),(M[2,1]-M[1,2])/(4*x_)]
print(json.dumps(dict(wrist=quat(Rw),tip=(tip-wr).tolist(),dir=u.tolist(),bones={k:quat(v) for k,v in rot.items()}),indent=1))
