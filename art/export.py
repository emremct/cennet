# run by cennet.py: writes the figure as plain arrays (Unity axes: -x, z, -y) with bones that have no rotation at rest
import struct
def U3(a): a=np.asarray(a,float); return np.stack([-a[...,0],a[...,2],-a[...,1]],-1)
def rows(o,shapes=()):
    d=bpy.context.evaluated_depsgraph_get(); d.update(); e=o.evaluated_get(d); me=bpy.data.meshes.new_from_object(e,preserve_all_data_layers=True,depsgraph=d); me.calc_loop_triangles(); M=np.array(o.matrix_world); n=len(me.vertices); P=np.empty(n*3); me.vertices.foreach_get('co',P); P=P.reshape(-1,3)@M[:3,:3].T+M[:3,3]; N=np.empty(n*3); me.vertices.foreach_get('normal',N); N=N.reshape(-1,3)@M[:3,:3].T; T=np.empty(len(me.loop_triangles)*3,int); me.loop_triangles.foreach_get('loops',T); LV=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',LV); UV=np.zeros((len(LV),2))
    if me.uv_layers: me.uv_layers[0].data.foreach_get('uv',(q:=np.empty(len(LV)*2))); UV=q.reshape(-1,2)
    return me,P,N,T,LV,UV
arm=('upperarm','lowerarm','wrist','finger','metacarpal','shoulder','clavicle'); bi={n:i for i,n in enumerate(BN)}
def weights(me,o):
    g={x.index:bi[x.name] for x in o.vertex_groups if x.name in bi}; W=np.zeros((len(me.vertices),4)); I=np.zeros((len(me.vertices),4),int)
    for v in me.vertices:
        w=sorted(((q.weight,g[q.group]) for q in v.groups if q.group in g),reverse=True)[:4]; t=sum(x[0] for x in w) or 1
        for k,(a,i_) in enumerate(w): W[v.index,k]=a/t; I[v.index,k]=i_
    return I,W
OUTM=[]
def add(name,material,P,N,UV,T,I,W,C=None,shapes=()): OUTM.append((name,material,P,N,UV,T,I,W,C,shapes)); name in('bead','sstrap') or print('OUT mesh',name,len(P),'verts',len(T)//3,'tris')
def split(P,N,T,LV,UV):
    k=np.c_[LV,np.round(UV*8192).astype(int)]; _,first,inv=np.unique(k,axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); return LV[first],UV[first],inv[T]
# everything that can throw a shadow on her
occ_v=[];occ_f=[]
for o in bpy.data.objects:
    if o.type=='MESH' and not o.hide_render and o.name.split('.')[0] in('body','hair','dress','scalp'):
        v,f=ev(o); k=sum(map(len,occ_v)); occ_v.append(v); occ_f+=[[i+k for i in p] for p in f]
OB=BVHTree.FromPolygons(np.concatenate(occ_v).tolist(),occ_f); g_=np.random.default_rng(1); DIR=g_.normal(size=(20,3)); DIR/=np.linalg.norm(DIR,axis=1)[:,None]
def ao(P,N,dist=.22,seeall=False):
    A=np.ones(len(P))
    for i,(p,n) in enumerate(zip(P,N)):
        o=Vector(p+n*.0025); h=0
        for d in DIR:
            q=d+n*1.02
            if OB.ray_cast(o,Vector(q),dist)[0] is not None: h+=1
        A[i]=1-h/len(DIR)
    return A
if LOOK=='dark':
    # face shapes
    base_t=rows(b); sh={}
    ex=os.path.join(os.path.dirname(TargetService.target_full_path('head-oval')),'..','expression','units','caucasian')
    for nm,ts in dict(blink=('eye-left-closure','eye-right-closure'),smile=('mouth-corner-puller',),open=('mouth-open',),browup=('eyebrows-left-inner-up','eyebrows-right-inner-up'),sad=('mouth-depression',),squint=('eye-left-slit','eye-right-slit'),part=('mouth-part-later',)).items():
        ks=[]
        for t in ts:
            before=set(k.name for k in b.data.shape_keys.key_blocks); TargetService.load_target(b,os.path.join(ex,t+'.target.gz'),weight=1.); ks+=[k for k in b.data.shape_keys.key_blocks if k.name not in before]
        bpy.context.view_layer.update(); P2=rows(b)[1]; sh[nm]=P2-base_t[1]; print('OUT shape',nm,len(ks),round(float(np.abs(sh[nm]).max()),4))
        for k in ks: k.value=0
    me,P,N,T,LV,UV=base_t; I,W=weights(me,b); dom=np.array([BN[i] for i in I[:,0]]); isarm=np.array([d.startswith(arm) for d in dom]); hid=(~isarm)&(P[:,2]<ztop-.045)&(P[:,2]>zb+.12); t3=T.reshape(-1,3); t3=t3[~hid[LV[t3]].all(1)]
    gn=b.vertex_groups['fingernails'].index; nail=np.array([any(q.group==gn and q.weight>.5 for q in v.groups) for v in me.vertices]); gt=b.vertex_groups['toenails'].index; nail|=np.array([any(q.group==gt and q.weight>.5 for q in v.groups) for v in me.vertices]); isn=nail[LV[t3]].all(1)
    A_=np.ones(len(P)); used=np.unique(LV[t3]); A_[used]=ao(P[used],N[used])
    face_=np.clip(1-np.linalg.norm(P-np.array([0,EY[1]-.02,EY[2]-.05]),axis=1)/.12,0,1)
    for nm,mt,sel in(('skin','skin',~isn),('nails','nails',isn)):
        vi,uv,tt=split(P,N,t3[sel].ravel(),LV,UV); u_,tt=np.unique(tt,return_inverse=True); vi=vi[u_]; uv=uv[u_]; lipg=b.vertex_groups['lips'].index; lip=np.array([max([q.weight for q in me.vertices[i].groups if q.group==lipg] or [0]) for i in vi]); add(nm,mt,P[vi],N[vi],uv,tt.ravel(),I[vi],W[vi],np.c_[A_[vi],face_[vi],lip,np.ones(len(vi))],[(k,d[vi]) for k,d in sh.items()] if nm=='skin' else [])
    KB=P; KI,KW=I,W; from mathutils.kdtree import KDTree
    kd=KDTree(len(KB)); [kd.insert(p,i) for i,p in enumerate(KB)]; kd.balance()
    def near(P,skip=None): return np.array([kd.find(p)[1] for p in P])
    def rigid(n,bone): I=np.zeros((n,4),int); I[:,0]=bi[bone]; W=np.zeros((n,4)); W[:,0]=1; return I,W
    for o in list(bpy.data.objects):
        nm=o.name.split('.')[0]
        if o.type!='MESH' or o==b or nm=='hair' or o.hide_render: continue
        if 'lash' in o.name.lower(): nm='lash'
        me,P,N,T,LV,UV=rows(o); vi,uv,tt=split(P,N,T,LV,UV); P,N=P[vi],N[vi]; C=None; shp=[]; mt=o.data.materials[0].name.split('.')[0] if o.data.materials and o.data.materials[0] else nm
        if nm in('rim','temple','bridge','nosering','lens','hoop','scalp'): I,W=rigid(len(P),'head')
        elif nm in('eyeL','eyeR'): I,W=rigid(len(P),'eye.'+nm[-1])
        elif nm=='dress':
            q=near(P); I=np.zeros((len(P),4),int); W=np.zeros((len(P),4)); hz=J['root'][2]
            Li,Ri=bi['upperleg02.L'],bi['upperleg02.R']; dr={}
            for i,p in enumerate(P):
                low=st(hz+.06,hz-.10,p[2]); w={}
                kk=[kd.find_n(p,6)][0]
                for (_,ix,_) in kk:
                    if BN[KI[ix,0]].startswith(arm): continue
                    for a,b_ in zip(KI[ix],KW[ix]):
                        if BN[a].startswith('upperleg'): a=bi['root']
                        w[a]=w.get(a,0)+b_*(1-low)
                t_=sum(w.values()) or 0; w={a:v/t_*(1-low) for a,v in w.items()} if t_ else {bi['root']:1-low}
                lr=st(-.13,.13,p[0]); th_=low*(.92-.30*st(cy,cy+.14,p[1])); w[Li]=w.get(Li,0)+th_*lr; w[Ri]=w.get(Ri,0)+th_*(1-lr); w[bi['root']]=w.get(bi['root'],0)+low-th_
                top4=sorted(w.items(),key=lambda x:-x[1])[:4]; s_=sum(x[1] for x in top4)
                for k,(a,v) in enumerate(top4): I[i,k]=a; W[i,k]=v/s_
            C=np.c_[ao(P,N,.3),np.clip((zw-P[:,2])/(zw-zb),0,1),np.zeros(len(P)),np.ones(len(P))]
        else:
            q=near(P); I,W=KI[q].copy(),KW[q].copy()
            if nm=='strap': # every ring of the band moves as one piece, and gently along its length
                me_,Pa,*_r=rows(o); R_=Pa.reshape(-1,10,3).mean(1); A_w=np.zeros((len(R_),len(BN)))
                for i,p in enumerate(R_):
                    for _,ix,ds in kd.find_n(p,60):
                        k_=math.exp(-(ds/.011)**2)
                        for a,b_ in zip(KI[ix],KW[ix]): A_w[i,a]+=k_*b_
                A_w/=A_w.sum(1)[:,None]; gs=np.exp(-(np.arange(-14,15)/6.5)**2); gs/=gs.sum(); A_w=np.stack([np.convolve(np.r_[[c[0]]*14,c,[c[-1]]*14],gs,'valid') for c in A_w.T],1); o4=np.argsort(-A_w,1)[:,:4]; w4=np.take_along_axis(A_w,o4,1); w4/=w4.sum(1)[:,None]; I=o4[vi//10]; W=w4[vi//10]
            if nm=='cord': # smoother than the skin below, so that they do not tear
                I=np.zeros((len(P),4),int); W=np.zeros((len(P),4))
                for i,p in enumerate(P):
                    w={}
                    for _,ix,ds in kd.find_n(p,40):
                        k_=math.exp(-(ds/.022)**2)
                        for a,b_ in zip(KI[ix],KW[ix]): w[a]=w.get(a,0)+k_*b_
                    t4=sorted(w.items(),key=lambda x:-x[1])[:4]; s_=sum(x[1] for x in t4)
                    for k,(a,v) in enumerate(t4): I[i,k]=a; W[i,k]=v/s_
            if nm in('bead',): I,W=rigid(len(P),'lowerarm02.L')
            if nm=='sole' or nm=='sstrap': 
                for i,p in enumerate(P): I[i]=[bi['foot.L' if p[0]>0 else 'foot.R'],0,0,0]; W[i]=[1,0,0,0]
            if nm in('pendant','pendantring'): # hangs from the lowest point of the cord
                w={}
                for _,ix,ds in kd.find_n(pc,60):
                    k_=math.exp(-(ds/.022)**2)
                    for a,b_ in zip(KI[ix],KW[ix]): w[a]=w.get(a,0)+k_*b_
                t4=sorted(w.items(),key=lambda x:-x[1])[:4]; s_=sum(x[1] for x in t4); I=np.zeros((len(P),4),int); W=np.zeros((len(P),4))
                for k,(a,v) in enumerate(t4): I[:,k]=a; W[:,k]=v/s_
            if nm.startswith(('Human','eyelash','brow')) or 'lash' in nm.lower(): shp=[(k,d[q]) for k,d in sh.items()]; I,W=rigid(len(P),'head')
        if nm in('strap','sstrap'): C=np.tile([1.,0,0,1],(len(P),1)) # green is how much the wind may move it: not at all
        add(nm,'lash' if 'lash' in nm.lower() else mt,P,N,uv,tt,I,W,C,shp)
o=bpy.data.objects['hair']; me,P,N,T,LV,UV=rows(o); vi,uv,tt=split(P,N,T,LV,UV); ca_=np.empty(len(me.vertices)*4); me.color_attributes['Col'].data.foreach_get('color',ca_); ca_=ca_.reshape(-1,4); P,N=P[vi],N[vi]; I=np.zeros((len(P),4),int); W=np.zeros((len(P),4)); I[:]=[bi['head'],bi['neck02'],bi['spine01'],0]; lo=st(EY[2]-.07,EY[2]-.21,P[:,2]); W[:,0]=1-lo*.92; W[:,1]=lo*.42; W[:,2]=lo*.50; hz_=np.clip((EY[2]-.02-P[:,2])/.22,0,1); n_out=P-np.array([0,HC[1],0])-np.outer(P[:,2],[0,0,1])+[0,0,0]; n_out/=np.linalg.norm(n_out,axis=1)[:,None]; low_=st(EY[2]+.09,EY[2]+.02,P[:,2])[:,None]; hr=P-HC; hr/=np.linalg.norm(hr,axis=1)[:,None]; N2=hr*(1-low_)+n_out*low_; N2/=np.linalg.norm(N2,axis=1)[:,None]; A_=np.zeros(len(P)); A_=ao(P,N2,.08); add('hair' if LOOK=='dark' else 'hair_'+LOOK,'hair',P,N2,uv,tt,I,W,np.c_[A_,np.clip(ca_[vi,0],0,1.2)/1.2,hz_,ca_[vi,2]])
def wstr(f,s): s=s.encode(); f.write(struct.pack('<i',len(s))+s)
merged={}
for m_ in OUTM: merged.setdefault((m_[1],bool(m_[9]),m_[0] if m_[0] in('skin','hair') else ''),[]).append(m_)
with open(f'{OUT}/{"cennet" if LOOK=="dark" else "hair_"+LOOK}.bytes','wb') as f:
    f.write(b'CNT1'+struct.pack('<i',len(BN)))
    for n in BN: x=rig.data.bones[n]; wstr(f,n); f.write(struct.pack('<i3f',bi[x.parent.name] if x.parent else -1,*U3(np.array(x.head_local))))
    f.write(struct.pack('<i',len(merged)))
    for (mt,_,_),L in merged.items():
        P=np.concatenate([l[2] for l in L]); N=np.concatenate([l[3] for l in L]); UV=np.concatenate([l[4] for l in L]); I=np.concatenate([l[6] for l in L]); W=np.concatenate([l[7] for l in L]); C=np.concatenate([l[8] if l[8] is not None else np.ones((len(l[2]),4)) for l in L]); T=[];k=0
        for l in L: T.append(np.asarray(l[5]).ravel()+k); k+=len(l[2])
        T=np.concatenate(T); wstr(f,L[0][0] if len(L)==1 else mt); wstr(f,mt); f.write(struct.pack('<ii',len(P),len(T))); f.write(U3(P).astype('<f4').tobytes()+U3(N).astype('<f4').tobytes()+UV.astype('<f4').tobytes()+(np.clip(C,0,1)*255).astype('u1').tobytes()+I.astype('u1').tobytes()+W.astype('<f4').tobytes()+T.astype('<i4').tobytes()); names=[s[0] for s in L[0][9]]; f.write(struct.pack('<i',len(names)))
        for j,nm in enumerate(names):
            d=np.concatenate([l[9][j][1] for l in L]); ix=np.nonzero(np.abs(d).max(1)>2e-5)[0]; wstr(f,nm); f.write(struct.pack('<i',len(ix))+ix.astype('<i4').tobytes()+U3(d[ix]).astype('<f4').tobytes())
if LOOK=='dark':
    for i in bpy.data.images: 
        if 'female_diffuse' in i.name: i.scale(2048,2048); i.filepath_raw=f'{OUT}/skin.jpg'; i.file_format='JPEG'; i.save(); print('OUT skin saved',i.name)
if LOOK=='dark':
    for o in bpy.data.objects:
        if o.type=='MESH' and 'lash' in o.name.lower():
            for m in o.data.materials:
                for x in (m.node_tree.nodes if m and m.node_tree else []):
                    if x.type=='TEX_IMAGE' and x.image: i=x.image; print('OUT lash image',i.name,i.size[:],i.channels); i.scale(512,512); i.filepath_raw=f'{OUT}/lash.png'; i.file_format='PNG'; i.save()
print('OUT exported',LOOK,os.path.getsize(f'{OUT}/{"cennet" if LOOK=="dark" else "hair_"+LOOK}.bytes')//1024,'KB')
