"""The realistic Cennet: a MakeHuman body (CC0, through MPFB) whose face was fitted to measurements, with her own hair, glasses and jewellery.
BLENDER_USER_RESOURCES=<folder with mpfb> blender -b --python art/cennet.py -- <out folder> [look: dark|copper|pink] [shot: front|three|side|full|export]"""
import bpy,os,sys,json,math,numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService
from bl_ext.user_default.mpfb.services.locationservice import LocationService
U=LocationService.get_user_data(); HERE=os.path.dirname(os.path.abspath(__file__)); A=sys.argv[sys.argv.index('--')+1:]; OUT=A[0]; LOOK=A[1] if len(A)>1 else 'dark'; SHOT=A[2] if len(A)>2 else 'front'
rng=np.random.default_rng(5); unit=lambda v:v/max(np.linalg.norm(v),1e-9)
def st(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
COL=bpy.context.scene.collection
def lin(h): return tuple(((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in(0,2,4))+(1,)
def mat(name,col,rough=.5,metal=0,**k):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=col; b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal
    for q,v in k.items(): b.inputs[q].default_value=v
    return m
def mesh(name,v,f,uv=None,m=None,smooth=True):
    me=bpy.data.meshes.new(name); me.from_pydata([tuple(map(float,p)) for p in v],[],f); o=bpy.data.objects.new(name,me); COL.objects.link(o)
    if uv is not None: l=me.uv_layers.new(name='UVMap'); idx=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',idx); l.data.foreach_set('uv',np.asarray(uv,float)[idx].ravel())
    if m: me.materials.append(m)
    if smooth: me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
    return o
def tube(name,path,r,m,seg=10,closed=False):
    path=np.asarray(path,float); n=len(path); v=[];f=[]; T=np.gradient(path,axis=0) if not closed else np.roll(path,-1,0)-np.roll(path,1,0); ref=np.array([0,0,1.])
    for p,t in zip(path,T):
        t=unit(t); a=np.cross(t,ref); a=unit(a) if np.linalg.norm(a)>.05 else unit(np.cross(t,[1,0,0])); b=np.cross(t,a); v+=[p+r*(math.cos(h)*a+math.sin(h)*b) for h in np.linspace(0,2*np.pi,seg+1)[:-1]]
    for i in range(n if closed else n-1): f+=[[i*seg+k,i*seg+(k+1)%seg,((i+1)%n)*seg+(k+1)%seg,((i+1)%n)*seg+k] for k in range(seg)]
    return mesh(name,v,f,None,m)
# body ----------------------------------------------------------------------
m=TargetService.get_default_macro_info_dict(); m.update(gender=0.,age=.54,muscle=.36,weight=.78,height=.45,proportions=.5); m['race']=dict(asian=.04,caucasian=.92,african=.04)
b=HumanService.create_human(macro_detail_dict=m,scale=.1); b.name='body'
FACE=json.load(open(HERE+'/face.json')); FACE.pop('mouth-angles-down',None); FACE.update({'mouth-angles-up':.22,'eyebrows-trans-up':.15,'*-eye-scale-incr':.22,'*-eye-height2-decr':.16,'*-eye-height3-decr':.10,'chin-triangle':.42,'chin-width-decr':.30,'chin-width-incr':0,'nose-point-up':.45})
for k,v in FACE.items():
    for t in([k.replace('*',s) for s in 'lr'] if '*' in k else [k]): TargetService.load_target(b,TargetService.target_full_path(t),weight=v)
rig=HumanService.add_builtin_rig(b,'default')
add=lambda k,f,t:HumanService.add_mhclo_asset(f'{U}/{k}/{f}/{f}.mhclo',b,asset_type=t,subdiv_levels=0,material_type='MAKESKIN',import_subrig=False)
eyes=add('eyes','high-poly','Eyes'); brows=add('eyebrows','eyebrow001','Eyebrows'); lash=add('eyelashes','eyelashes01','Eyelashes')
HumanService.set_character_skin(f'{U}/skins/young_caucasian_female2/young_caucasian_female2.mhmat',b,skin_type='ENHANCED_SSS'); bpy.context.view_layer.update()
for mm in b.data.materials:
    if not mm or not mm.node_tree: continue
    for nd in list(mm.node_tree.nodes):
        if nd.type=='TEX_IMAGE' and nd.image and 'diffuse' in (nd.image.name+nd.name).lower():
            print('OUT skin image',nd.image.name,nd.image.size[:]); hs=mm.node_tree.nodes.new('ShaderNodeHueSaturation'); hs.inputs['Value'].default_value=1.12; hs.inputs['Saturation'].default_value=1.08
            for l in list(mm.node_tree.links):
                if l.from_node==nd and l.from_socket.name=='Color': to=l.to_socket; mm.node_tree.links.remove(l); mm.node_tree.links.new(nd.outputs['Color'],hs.inputs['Color']); mm.node_tree.links.new(hs.outputs['Color'],to)
sub=b.modifiers.new('sub','SUBSURF'); sub.levels=sub.render_levels=1
def ev(o):
    d=bpy.context.evaluated_depsgraph_get(); me=o.evaluated_get(d).to_mesh(); v=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',v); v=v.reshape(-1,3); f=[list(p.vertices) for p in me.polygons]; M=np.array(o.matrix_world); return v@M[:3,:3].T+M[:3,3],f
sub.show_viewport=False; V,F=ev(b); sub.show_viewport=True; EL,ER=np.array(rig.pose.bones['eye.L'].head),np.array(rig.pose.bones['eye.R'].head); EY=(EL+ER)/2; u=EL[0]-ER[0]; u=abs(u)
bvh=BVHTree.FromPolygons(V.tolist(),F); top=V[:,2].max(); HC=np.array([0,EY[1]+.085,EY[2]+.030]); print('OUT iris distance',round(u,4),'crown',round(top-EY[2],4),'eye',EY.round(4))
# hair ----------------------------------------------------------------------
HC_={'dark':('1E1412','3C281F','5E4132'),'copper':('5A2210','B4501C','E88C48'),'pink':('8E1E34','D8465A','FF9A80')}[LOOK]; LEN={'dark':2.55,'copper':2.5,'pink':4.2}[LOOK]*u
def atlas():
    W,H,K=1024,1024,8; im=np.zeros((H,W,4),np.float32); im[...,:3]=.5; cw=W/K; y=np.linspace(0,1,H)
    for k in range(K):
        n=[150,130,110,95,70,46,26,12][k]
        for j in range(n):
            x0=np.clip(rng.normal(.5,.21),.05,.95); end=rng.uniform(.80,1.) if k<5 else rng.uniform(.6,1.); th=rng.uniform(.55,1.25); sh=rng.uniform(.30,1.); wob=rng.uniform(0,6.3); x=(x0+(.5-x0)*.38*y**3+.014*np.sin(y*5+wob))*cw+k*cw; hw=th*np.clip((end-y)/.22,0,1)**.7
            for i in range(H):
                if hw[i]<.08: continue
                a,c=max(int(x[i]-hw[i]-1),int(k*cw)+1),min(int(x[i]+hw[i]+2),int((k+1)*cw)-1)
                if a>=c: continue
                q=np.arange(a,c); d=np.clip(hw[i]+.5-np.abs(q-x[i]),0,1); im[i,a:c,0]=im[i,a:c,0]*(1-d)+sh*d; im[i,a:c,3]=np.maximum(im[i,a:c,3],d)
    im[...,1]=im[...,2]=im[...,0]; return im
def image(name,a,srgb=True):
    h,w=a.shape[:2]; i=bpy.data.images.new(name,w,h,alpha=True,float_buffer=False); i.colorspace_settings.name='sRGB' if srgb else 'Non-Color'; i.pixels.foreach_set(a[::-1].astype(np.float32).ravel()); i.filepath_raw=f'{OUT}/{name}.png'; i.file_format='PNG'; i.save(); return i
hv=[];hf=[];huv=[];hc=[]
def card(P,N,w,col,tone):
    """a strip along points P whose surface looks along N; slightly bent like a lock"""
    n=len(P); T=np.gradient(P,axis=0); b0=len(hv)
    for i in range(n):
        t=unit(T[i]); s=unit(np.cross(t,N[i])); q=i/(n-1); ww=w*(.55+.45*min(1,q*4))*(1-.35*q**3)
        for e in(-1,0,1): hv.append(P[i]+s*e*ww+N[i]*(.0016 if e==0 else 0)); huv.append(((col+.5+e*.48)/8,1-q)); hc.append(tone)
    for i in range(n-1):
        for e in(0,1): hf.append([b0+i*3+e,b0+i*3+e+1,b0+(i+1)*3+e+1,b0+(i+1)*3+e])
def push(p,off):
    loc,no,_,d=bvh.find_nearest(Vector(p)); loc,no=np.array(loc),np.array(no); h=np.dot(p-loc,no); return (p+no*(off-h) if h<off else p),no
def smooth(P,k=2):
    P=np.array(P)
    for _ in range(k): P[1:-1]=.25*P[:-2]+.5*P[1:-1]+.25*P[2:]
    return P
zline=lambda x:EY[2]+(.70+.03*math.sin(x*170)-.62*max(0,abs(x)/u-.80)**1.0*1.3)*u
# the curtains: from a middle parting over the crown, past the temples, to the shoulders
LAY=[(150,.0035,.0105,0,3),(150,.0080,.0095,1,5),(130,.0130,.0065,2,7),(120,.0180,.0030,5,8)]
for li,(cnt,off,wid,c0,c1) in enumerate(LAY):
    for i in range(cnt):
        sd=1 if i%2 else -1; a=(i//2+rng.random())/(cnt//2); back=a  # 0: beside the face, 1: the back of the head
        th=math.radians(18+150*back); rt=np.array([sd*rng.uniform(.002,.012),HC[1]-.052+.105*back+rng.normal(0,.004),top+.03]); h=bvh.ray_cast(Vector(rt),Vector((0,0,-1)),.2); p=np.array(h[0]) if h[0] else rt; d=np.array([sd*math.sin(th),-math.cos(th)*.55+.25*back,0]); d=unit(d); pts=[p];nn=[np.array([0,0,1.])]; ph=rng.uniform(0,6.3); amp=rng.uniform(.6,1.3); L=(top-EY[2])+LEN*rng.uniform(.80,1.06)+.050; step=L/26; vel=d.copy()
        for k in range(26):
            t=k/25; o=pts[-1]; low=st(EY[2]-.10*u,EY[2]-.95*u,o[2]); g=.30+.75*st(.05,.40,t); vel=unit(vel*.62+np.array([0,0,-1])*g+d*(.30*(1-st(.0,.35,t)))); wave=(.0010+.0060*low*(1+.35*li))*amp*np.array([math.sin(k*.62+ph*.35+sd)*1.0,math.cos(k*.55+ph*.35)*.7,0]); x=o+vel*step+wave
            loc,no,_,ds_=bvh.find_nearest(Vector(x)); loc,no=np.array(loc),np.array(no); h_=np.dot(x-loc,no); want=off*(.15+.85*st(0,.34,t))+.0020*st(0,.25,t)
            if low<=0: x=loc+no*want                                  # combed over the skull
            elif h_<off: x=x+no*(off-h_)                               # neck and shoulders push it out
            mx=(1.22+.07*li+.52*low)*u
            if abs(x[0])>mx: x[0]=sd*mx
            if x[2]<EY[2]+.045 and x[1]<HC[1]-.03:                     # frames the face, never crosses it
                lim=(.96+.035*li)*u*(1-.10*low)
                if abs(x[0])<lim: x[0]=sd*lim
            if low>0: x[1]=max(x[1],EY[1]-.004+.012*low) if back<.5 else x[1]
            pts.append(x); nn.append(unit(np.array([x[0],x[1]-HC[1],0])) if x[2]<EY[2]-.2*u else no)
        card(smooth(pts),smooth(nn),wid*rng.uniform(.75,1.2),int(rng.integers(c0,c1)),(rng.uniform(.62,1.02)+(.18 if rng.random()<.12 else 0),back,li/3))
# the fringe: short, straight, a little sheer towards her left temple
for i in range(430):
    lay=i%3; x0=rng.uniform(-1,1); X=x0*1.13*u; sheer=st(.30,.45,x0)*st(.85,.70,x0)
    if rng.random()<.50*sheer: continue
    rt=np.array([X*.42,HC[1]-.050-.014*rng.random(),top+.03]); h=bvh.ray_cast(Vector(rt),Vector((0,0,-1)),.2); p=np.array(h[0]); pts=[p];nn=[np.array([0,-.4,1.])]; end=zline(X)+rng.normal(0,.0026)-(.007*rng.random() if rng.random()<.22 else 0); n=13
    f0=np.array([X,EY[1]-.035,EY[2]+.80*u]); g=bvh.ray_cast(Vector((X*.97,EY[1]-.2,end+.004)),Vector((0,1,0)),.4); fy=g[0][1] if g[0] else EY[1]-.02
    for k in range(1,n):
        t=k/(n-1); z=p[2]+(end-p[2])*t**1.25; x=np.array([p[0]+(X-p[0])*st(0,.85,t),p[1]+(fy-.012-p[1])*math.sin(t*math.pi/2)**.85,z+.010*math.sin(t*math.pi)]); x,no=push(x,.0045+.0028*lay); pts.append(x); nn.append(no)
    card(smooth(pts,1),smooth(nn,1),rng.uniform(.0045,.0085),int(rng.integers(0,6)),(rng.uniform(.6,1.0),0,lay/3))
hm=mat('hair',(1,1,1,1),.42); nt=hm.node_tree; bs=nt.nodes['Principled BSDF']; tx=nt.nodes.new('ShaderNodeTexImage'); tx.image=image('hair_atlas',atlas(),False); at=nt.nodes.new('ShaderNodeVertexColor'); at.layer_name='Col'; rp=nt.nodes.new('ShaderNodeValToRGB'); rp.color_ramp.elements[0].color=lin(HC_[0]); rp.color_ramp.elements[1].color=lin(HC_[2]); e=rp.color_ramp.elements.new(.55); e.color=lin(HC_[1]); mu=nt.nodes.new('ShaderNodeMath'); mu.operation='MULTIPLY'; sp=nt.nodes.new('ShaderNodeSeparateColor')
nt.links.new(at.outputs[0],sp.inputs[0]); nt.links.new(tx.outputs[0],mu.inputs[0]); nt.links.new(sp.outputs[0],mu.inputs[1]); nt.links.new(mu.outputs[0],rp.inputs[0]); nt.links.new(rp.outputs[0],bs.inputs['Base Color']); nt.links.new(tx.outputs[1],bs.inputs['Alpha']); bs.inputs['Anisotropic'].default_value=.7
hair=mesh('hair',hv,hf,huv,hm); ca=hair.data.color_attributes.new('Col','FLOAT_COLOR','POINT'); ca.data.foreach_set('color',np.c_[np.array(hc),np.ones(len(hc))].astype(np.float32).ravel()); print('OUT hair cards',len(hf)//2,'faces',len(hf))
# scalp under the hair is dark: a close cap
sc_=[i for i,p in enumerate(V) if p[2]>EY[2]+.98*u-.10*max(0,(p[1]-(EY[1]+.02))/.10)*1.0 and p[2]>EY[2]-.035 and (p[1]>EY[1]+.055 or p[2]>EY[2]+.98*u)]; ss=set(sc_); vn=[np.array(bvh.find_nearest(Vector(p))[1]) for p in V[sc_]]; mp={v:i for i,v in enumerate(sc_)}; mesh('scalp',[p+n*.0012 for p,n in zip(V[sc_],vn)],[[mp[q] for q in f] for f in F if all(q in ss for q in f)],None,mat('scalp',tuple(c*.7 for c in lin(HC_[0])[:3])+(1,),.8))
def eyeball(name,c,r):
    """a ball whose iris is painted by angle from the line of sight: dark brown, a darker rim, fine fibres, a clear cornea on top"""
    nu,nv=64,40; v=[];f=[];uv=[]
    for i in range(nv+1):
        th=math.radians(100)*i/nv
        for k in range(nu): ph=2*math.pi*k/nu; bul=1+.040*math.exp(-(th/.40)**4); d=np.array([math.sin(th)*math.cos(ph),-math.cos(th),math.sin(th)*math.sin(ph)]); v.append(c+d*r*bul); uv.append((.5+.5*th/math.radians(100)*math.cos(ph),.5+.5*th/math.radians(100)*math.sin(ph)))
    for i in range(nv): f+=[[i*nu+k,i*nu+(k+1)%nu,(i+1)*nu+(k+1)%nu,(i+1)*nu+k] for k in range(nu)]
    return mesh(name,v,f,uv,em)
def iris(N=1024):
    y,x=np.mgrid[0:N,0:N]/(N-1)*2-1; r=np.hypot(x,y)*100; a=np.arctan2(y,x); g=np.random.default_rng(3); fib=sum(g.uniform(.4,1)*np.sin(a*k+g.uniform(0,6)+.12*r*g.uniform(-1,1)) for k in(23,37,51,71,97))/3; fib=.5+.5*np.clip(fib,-1,1)
    IR,PU=27.5,9.5; c0=np.array([.30,.165,.085]); c1=np.array([.46,.27,.13]); t=np.clip((r-PU)/(IR-PU),0,1)[...,None]; ir=c0*(1-fib[...,None]*.5)+(c1-c0)*np.exp(-((t-.25)/.22)**2)*fib[...,None]; ir=ir*(1-.72*st(.72,1,t)); ir=np.where((r<PU)[...,None],.012,ir); e=st(PU-.8,PU+.8,r)[...,None]; ir=.012*(1-e)+ir*e
    vein=.5+.5*np.sin(a*19+r*.25+2*np.sin(a*7)); wh=np.stack([.90-.02*st(35,80,r),.86-.10*st(35,80,r)-.02*vein,.83-.12*st(35,80,r)-.02*vein],-1); k=st(IR-1.6,IR+1.2,r)[...,None]; o=ir*(1-k)+wh*k; return np.dstack([o,np.ones((N,N))])
em=mat('eye',(1,1,1,1),.05,0,**{'Coat Weight':1.,'Coat Roughness':.01,'Subsurface Weight':.15,'Subsurface Radius':(.004,.002,.001)}); t_=em.node_tree.nodes.new('ShaderNodeTexImage'); t_.image=image('eye',iris()); em.node_tree.links.new(t_.outputs[0],em.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
Ve,_=ev(eyes); eyes.hide_render=True
for sg,nm in((1,'eyeL'),(-1,'eyeR')): q=Ve[Ve[:,0]*sg>0]; r_=(q[:,0].max()-q[:,0].min())/2; eyeball(nm,np.array([(q[:,0].max()+q[:,0].min())/2,q[:,1].min()+r_*1.045,(q[:,2].max()+q[:,2].min())/2]),r_)
# brows darker and fuller --------------------------------------------------
for mm in brows.data.materials:
    for nd in mm.node_tree.nodes:
        if nd.type=='BSDF_PRINCIPLED':
            for l in list(mm.node_tree.links):
                if l.to_socket==nd.inputs['Base Color']: mm.node_tree.links.remove(l)
            nd.inputs['Base Color'].default_value=lin('2A1C17')
# glasses: thin gold wire, perfectly round, sitting a little low -------------
gold=mat('gold',lin('E2B565'),.18,1.); R=.385*u; gy=V[(np.abs(V[:,0])<.004)&(np.abs(V[:,2]-(EY[2]-.25*u))<.006)][:,1].min()+.0035; gz=EY[2]-.185*u; gx=.585*u; ring=np.linspace(0,2*np.pi,72)[:-1]; wrap=lambda x:gy-.0015+.16*max(0,abs(x)-.01)**1.0*.35
for s in(1,-1):
    tube('rim',[(s*gx+R*math.cos(a),wrap(gx+R*math.cos(a)*1),gz+R*math.sin(a)) for a in ring],.00075,gold,8,True)
    ex=s*(gx+R); y0=wrap(gx+R); tube('temple',[(ex*.995,y0,gz+.12*R),(ex*1.03,y0+.004,gz+.13*R),(ex*1.06+s*.001,y0+.02,gz+.14*R),(s*1.09*(gx+R)*1.0,EY[1]+.085,gz+.10*R)],.0009,gold)
    gl=mat('lens',(1,1,1,1),0.,0,**{'Transmission Weight':1.,'IOR':1.02}); mesh('lens',[(s*gx,wrap(gx)-.0004,gz)]+[(s*gx+R*math.cos(a),wrap(gx+R*math.cos(a)),gz+R*math.sin(a)) for a in ring],[[0,1+i,1+(i+1)%len(ring)] for i in range(len(ring))],None,gl)
bx=gx-R; tube('bridge',[(x*bx*1.02,gy-.0025-.002*(1-x*x),gz+.30*R+.0035*(1-x*x)) for x in np.linspace(-1,1,13)],.0009,gold)
# nose ring on her right nostril ---------------------------------------------
al=V[(V[:,0]<-.10*u)&(np.abs(V[:,2]-(EY[2]-.60*u))<.004)&(V[:,1]<EY[1]-.0)]; q=al[al[:,1].argmin()]; q=al[np.abs(al[:,0]+.235*u).argmin()]; tube('nosering',[(q[0]-.0006+.0004*math.sin(a),q[1]+.0012+.0040*math.cos(a),q[2]-.0005+.0042*math.sin(a)) for a in np.linspace(.4,5.6,24)],.00045,gold,6)
# eyebrows: straight, thick, drawn hair by hair ------------------------------
brows.hide_render=True; bv=[];bf=[];bu=[]
for sd in(1,-1):
    for j in range(620):
        t=rng.random(); q=rng.normal(0,.34); x=(.20+.80*t)*u; z=EY[2]+(.285+.105*math.sin(min(1,t*1.25)*1.75)-.10*max(0,t-.62)*2.0)*u+q*.075*u*(1-.62*t**1.6); a=math.radians(52*(1-t)**2.0+ (8 if q<0 else -4)-16*t); L=u*rng.uniform(.065,.105)*(1-.25*t); p0=np.array([sd*(.04*u+x*.97),EY[1]-.05,z]); pts=[]
        for k in range(4):
            p=p0+np.array([sd*math.cos(a)*L*k/3,0,math.sin(a)*L*k/3-.0006*k*k*.3]); h=bvh.ray_cast(Vector((p[0],EY[1]-.2,p[2])),Vector((0,1,0)),.4)
            if h[0] is None: break
            pts.append(np.array(h[0])+np.array(h[1])*(.0005+.0004*k))
        if len(pts)<4: continue
        b0=len(bv); sn=np.array([-sd*math.sin(a),0,math.cos(a)])
        for k,p in enumerate(pts): w_=.00027*(1-.75*k/3); bv+=[p-sn*w_,p+sn*w_]; bu+=[(0,k/3),(1,k/3)]
        bf+=[[b0+2*k,b0+2*k+1,b0+2*k+3,b0+2*k+2] for k in range(3)]
brow=mesh('brow',bv,bf,bu,mat('brow',lin({'dark':'2A1C17','copper':'4A2E22','pink':'33211E'}[LOOK]),.6))
# clothes ---------------------------------------------------------------------
GN=[g.name for g in b.vertex_groups]; BN=[x.name for x in rig.data.bones]; gi={g.index:g.name for g in b.vertex_groups}
base=np.array([v.co for v in b.data.vertices]); 
for kb in (b.data.shape_keys.key_blocks if b.data.shape_keys else []):
    if kb.name!='Basis': d=np.empty(len(base)*3); kb.data.foreach_get('co',d); r_=np.empty(len(base)*3); kb.relative_key.data.foreach_get('co',r_); base=base+(d-r_).reshape(-1,3)*kb.value
torso=[];
for v in b.data.vertices:
    w=[(g.weight,gi[g.group]) for g in v.groups if gi[g.group] in BN]; nm=max(w)[1] if w else ''
    if v.index<13380 and (nm.startswith(('spine','pelvis','breast','root','upperleg01')) or (nm.startswith(('clavicle','shoulder')) and abs(base[v.index][0])<.15)): torso.append(v.index)
To=base[torso]; J={k:np.array(rig.data.bones[k].head_local) for k in('root','upperleg02.L','spine02','spine01','spine03','neck01','lowerleg01.L','foot.L','upperarm01.L','wrist.L','wrist.R','head')}
NA,NR=192,76; ztop=J['spine01'][2]+.012; zw=J['spine03'][2]-.01; zh=J['root'][2]-.02; zb=.30; zs=np.concatenate([np.linspace(ztop,zw,22)[:-1],np.linspace(zw,zh,14)[:-1],np.linspace(zh,zb,NR-34)]); th=np.linspace(0,2*np.pi,NA,endpoint=False); D=np.c_[np.cos(th),np.sin(th)]; cy=np.median(To[:,1]); Rr=[]
for z in zs[:34]:
    s_=To[np.abs(To[:,2]-z)<.013][:,:2]-[0,cy]; h=(s_@D.T).max(0); k=D@np.linalg.inv(np.eye(2)); rr=np.array([min((h[j]/max(.05,D[i]@D[j])) for j in range(max(0,0),NA,1) if D[i]@D[j]>.55) for i in range(NA)]); Rr.append(rr)
Rr=np.array(Rr); K=np.ones(9)/9
for _ in range(2): Rr=np.array([np.convolve(np.r_[x[-8:],x,x[:8]],K,'same')[8:-8] for x in Rr])
Rr[1:-1]=.25*Rr[:-2]+.5*Rr[1:-1]+.25*Rr[2:]
dv=[];duv=[];ph=rng.uniform(0,6.3,5)
for i,z in enumerate(zs):
    g=np.clip((zw-z)/(zw-zb),0,1); r0=Rr[min(i,33)]+.0032+.004*st(0,.2,g); fold=(.55*np.sin(9*th+ph[0])+.35*np.sin(14*th+ph[1]+2.2*g)+.30*np.sin(5*th+ph[2])+.15*np.sin(23*th+ph[3])); fl=.215*g**1.15; rr=r0+fl*(1+.16*np.cos(2*th+math.pi))+fold*(.002+.036*g**1.2)*st(.0,.25,g)
    front=np.clip(-D[:,1],0,1); dz=(.010*np.exp(-((np.abs(D[:,0])-.42)/.22)**2)*(D[:,1]<0)-.040*np.clip(D[:,1],0,1)**2 )*(1-st(0,5,i)) ; sag=.012*np.sin(3*th+ph[4])*g**3
    for a_ in range(NA): dv.append((D[a_,0]*rr[a_],cy+D[a_,1]*rr[a_],z+dz[a_]+sag[a_])); duv.append((a_/NA*2.0,(ztop-z)*1.15))
dv=np.array(dv)
# the top of the bodice lies on her: closely at the back and under the arms, more freely in front
for i in range(12):
    k=1-st(1,12,i)
    for a_ in range(NA):
        p=dv[i*NA+a_]; loc,no,_,_=bvh.find_nearest(Vector(p)); hug=k*(.25+.72*st(-.45,.15,D[a_,1])); q=np.array(loc)+np.array(no)*.0030; q[2]=p[2]; dv[i*NA+a_]=p*(1-hug)+q*hug
df=[[i*NA+k,i*NA+(k+1)%NA,(i+1)*NA+(k+1)%NA,(i+1)*NA+k] for i in range(NR-1) for k in range(NA)]
def leaves(N=1024,seed=6):
    """her summer dress: big leaves in every colour, one over the other"""
    g=np.random.default_rng(seed); im=np.ones((N,N,3),np.float32)*np.array([.93,.88,.80]); y,x=np.mgrid[0:N,0:N]; C=[('C2307E'),('E8622A'),('1F8088'),('7A8530'),('5A2A6A'),('E9A0A8'),('F2E8D8'),('C8283C'),('F0913A'),('8E2358'),('2A5A70'),('F4D8C0')]
    for i in range(330):
        c=np.array(lin(C[g.integers(len(C))])[:3])**(1/2.2); cx,cy_=g.uniform(0,N,2); a=g.uniform(0,6.3); L=g.uniform(.075,.15)*N; W=L*g.uniform(.22,.34); bend=g.uniform(-.5,.5); dx=(x-cx+N/2)%N-N/2; dy=(y-cy_+N/2)%N-N/2; m_=(np.abs(dx)<L*1.1)&(np.abs(dy)<L*1.1); X=dx[m_]*math.cos(a)+dy[m_]*math.sin(a); Y=-dx[m_]*math.sin(a)+dy[m_]*math.cos(a); t=X/L; Y=Y-bend*W*(1-t*t); w=W*np.clip(1-t*t,0,1)**.8*(1-.25*t); q=np.clip(w-np.abs(Y)+.5,0,1)*(np.abs(t)<1); vein=np.clip(1.6-np.abs(Y),0,1)*.35+np.clip(1.2-np.abs(((np.abs(Y)*1.1-X*.8)%(L*.24))),0,1)*.16; c2=c*(1-.14*(Y>0))[:,None]; o=im[m_]; im[m_]=o*(1-q[:,None])+(c2*(1-vein[:,None])+vein[:,None]*.92)*q[:,None]
    return np.dstack([im,np.ones((N,N))])
dm=mat('dress',(1,1,1,1),.75); t_=dm.node_tree.nodes.new('ShaderNodeTexImage'); t_.image=image('dress',leaves()); dm.node_tree.links.new(t_.outputs[0],dm.node_tree.nodes['Principled BSDF'].inputs['Base Color']); u2=list(duv); dress=mesh('dress',dv,df,None,dm); l_=dress.data.uv_layers.new(name='UVMap')
for p in dress.data.polygons:
    for li_ in p.loop_indices: v_=dress.data.loops[li_].vertex_index; uu=duv[v_]; seam=(v_%NA==0 and any(dress.data.loops[q].vertex_index%NA==NA-1 for q in p.loop_indices)); l_.data[li_].uv=(uu[0]+(2.0 if seam else 0),1-uu[1])
def onbody(p,off):
    loc,no,_,d=bvh.find_nearest(Vector(p)); return np.array(loc)+np.array(no)*off
strapm=mat('strap',lin('C2557A'),.7)
def ribbon(name,P,N,w,h,m_,seg=10):
    """a flat band with rounded edges; w and h are half its width and thickness"""
    T=np.gradient(P,axis=0); v=[];n_=len(P)
    for p,t,no in zip(P,T,N): t=unit(t); sd_=unit(np.cross(t,no)); up_=unit(np.cross(sd_,t)); v+=[p+sd_*w*math.cos(a)+up_*h*math.sin(a) for a in np.linspace(0,2*np.pi,seg+1)[:-1]]
    return mesh(name,v,[[i*seg+k,i*seg+(k+1)%seg,(i+1)*seg+(k+1)%seg,(i+1)*seg+k] for i in range(n_-1) for k in range(seg)],None,m_)
def edge(x,back):
    """the point on the upper hem of the dress at this distance from the middle"""
    q=dv[:NA]; k=np.where((q[:,1]>cy)==back)[0]; return q[k[np.abs(q[k,0]-x).argmin()]]
for sd in(1,-1): # thin straps that lie on the skin all the way, from the front hem over the shoulder to the back
    eA,eB=edge(sd*.076,False),edge(sd*.074,True); c0=np.array([0,(eA[1]+eB[1])/2,min(eA[2],eB[2])-.02]); an=lambda p:math.atan2(p[2]-c0[2],-(p[1]-c0[1])); a0,a1=an(eA),an(eB); a1=a1 if a1>0 else a1+2*math.pi; P=[];N_=[]
    for t in np.linspace(0,1,70):
        a=a0+(a1-a0)*t; x=eA[0]+(eB[0]-eA[0])*t+sd*.008*math.sin(math.pi*t); d=np.array([0,-math.cos(a),math.sin(a)]); o=np.array([x,c0[1],c0[2]])+d*.32; h=bvh.ray_cast(Vector(o),Vector(-d),.32); p=np.array(h[0]); no=np.array(h[1]); P.append(p+no*.0034); N_.append(no)
    P=smooth(P,2); N_=smooth(N_,4)
    for e_,i0,sg_ in((eA,0,1),(eB,len(P)-1,-1)): # the ends go down behind the hem
        for k in range(9): i=i0+sg_*k; w_=(1-k/9)**1.5; P[i]=P[i]*(1-w_)+(e_+np.array([0,0,-.004]))*w_
    ribbon('strap',P,N_,.0046,.0011,strapm)
# jewellery: a dark round stone on a cord, beads on her left wrist, small hoops
cord=mat('cord',lin('2A1614'),.6); garnet=mat('garnet',lin('4A0C1C'),.12,0,**{'Coat Weight':1.}); jade=mat('jade',lin('1E5A38'),.22,0,**{'Coat Weight':.6}); quartz=mat('quartz',lin('E4DAD8'),.2)
def ball(name,c,r,m_,sc_=(1,1,1),n=12):
    v=[];f=[]
    for i in range(n//2+1):
        for k in range(n): a,e=2*math.pi*k/n,math.pi*i/(n//2); v.append(np.array(c)+r*np.array([math.sin(e)*math.cos(a),math.sin(e)*math.sin(a),math.cos(e)])*sc_)
    for i in range(n//2): f+=[[i*n+k,(i+1)*n+k,(i+1)*n+(k+1)%n,i*n+(k+1)%n] for k in range(n)]
    return mesh(name,v,f,None,m_)
nk=J['neck01']; P=[]
for t in np.linspace(-1,1,41): P.append(onbody([.085*math.sin(t*1.9)*(1 if abs(t)<.95 else 1),nk[1]-.055*math.cos(t*2.6)-.05,nk[2]+.030-.122*(1-abs(t)**1.5)],.0050))
cp_=smooth(P,8); tube('cord',cp_,.0011,cord,6); pc=cp_[20]; pn=np.array(bvh.find_nearest(Vector(pc))[1]); ball('pendant',pc+pn*.006+[0,0,-.016],.0155,garnet,(1,.45,1),24); tube('pendantring',[pc+pn*.006+[.0165*math.cos(a),0,-.016+.0165*math.sin(a)] for a in ring],.0014,gold,8,True)
wl=J['wrist.L']; ax=unit(wl-np.array(rig.data.bones['lowerarm02.L'].head_local)); e1=unit(np.cross(ax,[0,0,1])); e2=np.cross(ax,e1)
for row,(ms,rb,at) in enumerate(((garnet,.0036,-.030),(jade,.0050,-.018))):
    c_=wl+ax*at; n_=26 if row==0 else 19; hits=[]
    for k in range(n_):
        d_=math.cos(6.2832*k/n_)*e1+math.sin(6.2832*k/n_)*e2; h=bvh.ray_cast(Vector(c_+d_*.08),Vector(-d_),.1); p=np.array(h[0]) if h[0] else c_+d_*.028; hits.append(np.linalg.norm(p-c_))
    rm=max(hits)*.98
    for k in range(n_): d_=math.cos(6.2832*k/n_)*e1+math.sin(6.2832*k/n_)*e2; ball('bead',c_+d_*(max(hits[k],rm*.86)+rb*.9),rb*(1+.12*math.sin(k*5)),quartz if row and k in(3,4,5) else ms,(1,1,1),10)
for sd in(1,-1):
    e_=V[(V[:,0]*sd>.055)&(np.abs(V[:,2]-(EY[2]-.045))<.006)]; q=e_[(e_[:,0]*sd).argmax()] if len(e_) else np.array([sd*.075,EY[1]+.09,EY[2]-.045]); tube('hoop',[q+[sd*.002,.010*math.cos(a),-.010+.010*math.sin(a)] for a in ring],.0007,gold,6,True)
# sandals with teal, yellow and pale straps
sole=mat('sole',lin('4A4450'),.8); teal=mat('teal',lin('1F9A98'),.7); yel=mat('yellow',lin('E8B53A'),.7); lil=mat('pale',lin('E6DCDC'),.7)
for sd in(1,-1):
    F_=V[(V[:,0]*sd>0)&(V[:,2]<.030)]; x0_=F_[:,0].mean(); n_=0; pr=[]
    pp=sorted(set((round(float(p[0]),4),round(float(p[1]),4)) for p in F_)); hull=[]
    for seq in(pp,pp[::-1]):
        ch=[]
        for p in seq:
            while len(ch)>1 and (ch[-1][0]-ch[-2][0])*(p[1]-ch[-2][1])-(ch[-1][1]-ch[-2][1])*(p[0]-ch[-2][0])<=0: ch.pop()
            ch.append(p)
        hull+=ch[:-1]
    c2=np.mean(hull,0); H=[c2+(np.array(p)-c2)*1.07 for p in hull]; n_=len(H)
    vs=[(p[0],p[1],-.012) for p in H]+[(p[0],p[1],.004) for p in H]; mesh('sole',vs,[list(range(n_))[::-1],list(range(n_,2*n_))]+[[k,(k+1)%n_,n_+(k+1)%n_,n_+k] for k in range(n_)],None,sole,False)
    ys,ye=F_[:,1].min(),F_[:,1].max(); ln=ye-ys
    for (fy,m_,wd,zz) in((ys+.22*ln,teal,.010,.0),(ys+.44*ln,yel,.008,.0),(ye-.24*ln,teal,.011,.075)):
        rows=[]
        for t in np.linspace(0,1,21):
            a=math.pi*t if zz==0 else 2*math.pi*t; d_=np.array([math.cos(a)*sd,0,math.sin(a)]) if zz==0 else np.array([math.cos(a),math.sin(a),0]); cc=np.array([x0_,fy,.004 if zz==0 else zz]); r2=[]
            for e in(-1,1): o=cc+(np.array([0,e*wd,0]) if zz==0 else np.array([0,0,e*wd])); h=bvh.ray_cast(Vector(o+d_*.12),Vector(-d_),.14); r2.append((np.array(h[0]) if h[0] else o+d_*.045)+d_*.0025)
            rows+=r2
        mesh('sstrap',rows,[[2*k,2*k+1,2*k+3,2*k+2] for k in range(20)],None,m_)
if SHOT=='export': exec(open(HERE+'/export.py').read()); sys.exit()
# light and camera -----------------------------------------------------------
sc=bpy.context.scene; c=Vector(EY)
def area(loc,en,sz,col=(1,1,1)): l=bpy.data.lights.new('l','AREA'); l.energy=en; l.size=sz; l.color=col; o=bpy.data.objects.new('l',l); COL.objects.link(o); o.location=c+Vector(loc); o.rotation_euler=(c-o.location).to_track_quat('-Z','Y').to_euler()
area((-.75,-.85,.40),18,.55,(1,.93,.85)); area((.9,-.8,.05),11,1.0,(.95,.97,1)); area((.3,.7,.8),12,.5)
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); COL.objects.link(cam); sc.camera=cam; cam.data.sensor_width=36; an={'front':0,'three':-38,'side':-85,'full':-24}[SHOT]; tgt=c+Vector((0,.02,-.040)); ds=.52; cam.location=tgt+Vector((ds*math.sin(math.radians(an)),-ds*math.cos(math.radians(an)),.0)); cam.rotation_euler=(tgt-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.lens=74
if SHOT=='full': tgt=Vector((0,0,.88)); ds=3.6; cam.location=tgt+Vector((ds*math.sin(math.radians(an)),-ds*math.cos(math.radians(an)),.1)); cam.rotation_euler=(tgt-cam.location).to_track_quat('-Z','Y').to_euler(); area((-1.5,-2,.6),160,1.4,(1,.95,.9)); area((1.5,-2,-.4),80,1.4)
sc.render.engine='CYCLES'; pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='METAL'; pr.get_devices(); [setattr(d,'use',True) for d in pr.devices]; sc.cycles.device='GPU'; sc.cycles.samples=48; sc.cycles.use_auto_tile=True; sc.cycles.tile_size=512; sc.cycles.use_denoising=True; sc.cycles.transparent_max_bounces=24
w=sc.world or bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.40,.38,1); w.node_tree.nodes['Background'].inputs[1].default_value=.55
sc.render.resolution_x=720; sc.render.resolution_y=745; sc.render.filepath=f'{OUT}/{LOOK}_{SHOT}.png'; bpy.ops.render.render(write_still=True); print('OUT rendered',SHOT)
