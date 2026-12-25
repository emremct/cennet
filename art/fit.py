# solve MakeHuman's face sliders so that landmarks land where they are in the photograph
import bpy,os,json,numpy as np
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
m=TargetService.get_default_macro_info_dict(); m.update(gender=0.,age=.52,muscle=.42,weight=.66,height=.45,proportions=.5); m['race']=dict(asian=.04,caucasian=.92,african=.04)
b=HumanService.create_human(macro_detail_dict=m,scale=.1); n=len(b.data.vertices)
def mix():
    k=b.data.shape_keys; base=np.empty(n*3); k.key_blocks[0].data.foreach_get('co',base); v=base.copy(); a=np.empty(n*3)
    for q in k.key_blocks[1:]: q.data.foreach_get('co',a); v+=q.value*(a-base)
    return v.reshape(-1,3)
V0=mix(); basis=np.empty(n*3); b.data.shape_keys.key_blocks[0].data.foreach_get('co',basis); basis=basis.reshape(-1,3)
pair=['cheek-volume-decr','cheek-volume-incr','cheek-inner-incr','cheek-bones-decr','cheek-bones-incr','cheek-trans-down','eye-scale-decr','eye-scale-incr','eye-trans-in','eye-trans-out','eye-trans-up','eye-trans-down','eye-push1-in','eye-push1-out','eye-push2-in','eye-push2-out','eye-height1-decr','eye-height1-incr','eye-height2-decr','eye-height2-incr','eye-height3-decr','eye-height3-incr','eye-corner1-down','eye-corner1-up','eye-corner2-down','eye-corner2-up']
one=['head-fat-incr','head-fat-decr','head-oval','head-round','head-square','head-scale-horiz-decr','head-scale-horiz-incr','head-scale-vert-decr','head-scale-vert-incr','chin-height-decr','chin-height-incr','chin-width-decr','chin-width-incr','chin-bones-decr','chin-bones-incr','chin-jaw-drop-decr','chin-jaw-drop-incr','nose-scale-vert-decr','nose-scale-vert-incr','nose-scale-horiz-decr','nose-scale-horiz-incr','nose-trans-up','nose-trans-down','nose-base-up','nose-base-down','nose-point-up','nose-point-down','nose-width3-decr','nose-width3-incr','nose-flaring-incr','nose-flaring-decr','nose-point-width-incr','mouth-scale-horiz-incr','mouth-scale-horiz-decr','mouth-scale-vert-incr','mouth-scale-vert-decr','mouth-trans-up','mouth-trans-down','mouth-upperlip-height-incr','mouth-upperlip-height-decr','mouth-lowerlip-height-incr','mouth-lowerlip-height-decr','mouth-lowerlip-middle-down','mouth-lowerlip-middle-up','mouth-upperlip-middle-up','mouth-upperlip-middle-down','mouth-angles-up','mouth-angles-down']
D=[];names=[]
def delta(t):
    TargetService.load_target(b,TargetService.target_full_path(t),weight=0.); k=b.data.shape_keys.key_blocks[-1]; a=np.empty(n*3); k.data.foreach_get('co',a); return a.reshape(-1,3)-basis
for t in pair: D.append(delta('l-'+t)+delta('r-'+t)); names.append('*-'+t)
for t in one: D.append(delta(t)); names.append(t)
D=np.array(D); print('OUT sliders',len(D))
G={g.name:g.index for g in b.vertex_groups}
def grp(g): i=G[g]; return np.array([v.index for v in b.data.vertices if any(q.group==i and q.weight>.4 for q in v.groups)])
el,er=grp('joint-l-eye'),grp('joint-r-eye'); ears=set(grp('ears').tolist()); lips=grp('lips'); body=grp('body') if 'body' in G else np.arange(13380); head=np.array([i for i in body if V0[i,2]>V0[lips][:,2].min()-.09 and i not in ears]); d=.45
def proj(V):
    c=(V[el].mean(0)+V[er].mean(0))/2; o=c+np.array([0,-d,0]); q=V-o; P=np.stack([q[:,0]/q[:,1],q[:,2]/q[:,1]],1); L=P[el].mean(0);R=P[er].mean(0); s=abs(L[0]-R[0]); return (P-(L+R)/2)/s
P=proj(V0); hx=head[V0[head][:,1]<V0[el].mean(0)[1]+.03]
def near(x,y,pool=None,front=True): # the front-most vertex around a point
    p=hx if pool is None else pool; q=np.hypot(P[p][:,0]-x,P[p][:,1]-y); c=p[np.argsort(q)[:6]]; c=c[np.hypot(P[c][:,0]-x,P[c][:,1]-y)<q.min()+.035]; return c[V0[c][:,1].argmin()] if front else p[q.argmin()]
Lp=lips; corner=Lp[P[Lp][:,0].argmax()]; mid=Lp[np.abs(P[Lp][:,0])<.02]; up=mid[P[mid][:,1].argmax()]; lo=mid[P[mid][:,1].argmin()]; pk=[i for i in Lp if .05<P[i,0]<.13]; peak=pk[int(np.argmax(P[pk][:,1]))]
u=130.; f=lambda x,y:((x-350)/u,-(y-373)/u)
LM=[('inner',near(*f(389,376)),.243,-.010,2),('outer',near(*f(444,371)),.748,-.020,2),('lidup',near(*f(415,361)),.50,.080,2),('lidlo',near(*f(415,385)),.50,-.084,2),('tip',near(*f(350,440)),0,-.436,1.5),('alar',near(*f(378,452)),.257,-.615,2),('nbase',near(*f(350,463)),0,-.664,2),('corner',corner,.405,-1.025,3),('peak',peak,.10,-.943,2),('lowlip',lo,0,-1.178,2),]
CT=[(-.35,.985),(-.596,.965),(-.824,.909),(-1.05,.825),(-1.281,.70),(-1.509,.445),(-1.715,0)]
w=np.zeros(len(D)); 
for it in range(14):
    V=V0+np.tensordot(w,D,1); P=proj(V); A=[];r=[]; rows=[(i,x,y,k,1) for _,i,x,y,k in LM]
    for y,x in CT:
        if x==0: c=head[np.abs(P[head][:,0])<.05]; c=c[(P[c][:,1]<-1.4)&(V[c][:,1]<V[el].mean(0)[1]+.035)]; i=c[P[c][:,1].argmin()]; rows.append((i,0,y,3,1))
        else: c=head[(np.abs(P[head][:,1]-y)<.05)&(P[head][:,0]>0)&(V[head][:,1]<V[el].mean(0)[1]+.075)]; i=c[P[c][:,0].argmax()]; rows.append((i,x,None,2.5,1))
    J=np.zeros((len(rows)*2+2,len(D))); e=np.zeros(len(rows)*2+2); iris=lambda V:V[el].mean(0)[0]-V[er].mean(0)[0]; crown=lambda V:V[head][:,2].max()-V[el].mean(0)[2]; sg=np.sign(iris(V)); KS=60.
    e[-2]=KS*(.0610-abs(iris(V))); e[-1]=KS*.5*(.1140-crown(V))
    for k in range(len(D)): V2=V+.02*D[k]; J[-2,k]=KS*(abs(iris(V2))-abs(iris(V)))/.02; J[-1,k]=KS*.5*(crown(V2)-crown(V))/.02
    for k in range(len(D)):
        P2=proj(V+.02*D[k]); 
        for j,(i,x,y,g,_) in enumerate(rows): J[2*j,k]=g*(P2[i,0]-P[i,0])/.02; J[2*j+1,k]=g*(P2[i,1]-P[i,1])/.02 if y is not None else 0
    for j,(i,x,y,g,_) in enumerate(rows): e[2*j]=g*(x-P[i,0]); e[2*j+1]=g*(y-P[i,1]) if y is not None else 0
    lam=.012; H_=J.T@J+lam*np.eye(len(D)); g_=J.T@(e+J@w); x=w.copy(); st=1/np.linalg.eigvalsh(H_)[-1]
    for _ in range(3000): x=np.clip(x-st*(H_@x-g_),0,.95)
    w=w+.7*(x-w); 
    if it in(0,13): print('OUT it',it,'error',np.round(np.sqrt((e[:-2]**2).mean()),4),'iris mm',round(abs(iris(V))*1000,1),'crown mm',round(crown(V)*1000,1)); 
for (nm,i,x,y,g) in LM: print('OUT  %-7s want %.3f %.3f  got %.3f %.3f'%(nm,x,y,*P[i]))
for (i,x,y,g,_) in rows[len(LM):]: print('OUT  contour want %.3f got %.3f at %.2f'%(x,P[i,0],P[i,1]))
R={k:round(float(v),3) for k,v in zip(names,w) if v>.02}; json.dump(R,open(os.path.dirname(os.path.abspath(__file__))+'/face.json','w'),indent=0); print('OUT',R)
