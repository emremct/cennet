# run by world.py -- <out> export: bakes the light of a night and a morning into textures and writes the place as plain arrays for Unity
import struct,shutil,numpy as np
SIZE={'yard':1536,'room':2048,'desk':1024}; NS=int(os.environ.get('NS','160')); pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='METAL'; pr.get_devices(); [setattr(d,'use',True) for d in pr.devices]; sc.render.engine='CYCLES'; sc.cycles.device='GPU'; sc.cycles.samples=NS; sc.cycles.max_bounces=6; sc.cycles.use_denoising=False; sc.cycles.sample_clamp_indirect=4
w=sc.world or bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; nw=w.node_tree; env=nw.nodes.new('ShaderNodeTexEnvironment'); nw.links.new(env.outputs[0],nw.nodes['Background'].inputs[0]); NIGHT=bpy.data.images.load(f'{PH}/h/rogland_moonlit_night.hdr'); DAWN=bpy.data.images.load(f'{PH}/h/kiara_1_dawn.hdr')
bpy.context.view_layer.update(); VL=set(o.name for o in bpy.context.view_layer.objects); dg=bpy.context.evaluated_depsgraph_get(); groups={'yard':[],'room':[],'desk':[]}; loose=[]; mats_used={}
for o in list(bpy.data.objects):
    if o.type not in('MESH','CURVE') or o.hide_render or o.name.startswith('cut') or o.name not in VL: continue
    nm=o.name.split('.')[0]; e=o.evaluated_get(dg); me=bpy.data.meshes.new_from_object(e,preserve_all_data_layers=True,depsgraph=dg)
    if not me or not len(me.polygons): continue
    n=bpy.data.objects.new('X_'+nm,me); n.matrix_world=o.matrix_world.copy(); COL.objects.link(n); c=n.matrix_world@(sum((Vector(q) for q in e.bound_box),Vector())/8)
    if me.uv_layers and me.uv_layers[0].name!='UVMap': me.uv_layers[0].name='UVMap'
    if not me.uv_layers: me.uv_layers.new(name='UVMap')
    while len(me.uv_layers)>1: me.uv_layers.remove(me.uv_layers[-1])
    if nm=='water': loose.append(('water',n)); n.hide_render=True; o.hide_render=True; continue
    if nm in('hung','leaf','trunk','bulb','rope','pin','wire') or 'fern' in nm: loose.append((nm,n)); n.hide_render=True; continue
    keep={'rfloor':(0,-3,1.7),'rback':(0,-3,1.7),'rl':(0,-3,1.7),'rr':(0,-3,1.7),'rceil':(0,-3,1.7),'ground':(0,7,2),'left':(0,7,2),'right':(0,7,2),'end':(0,7,2)}.get(nm)
    if keep: # surfaces nobody can see take no space
        bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm,geom=[q for q in bm.faces if q.normal.dot(Vector(keep)-(n.matrix_world@q.calc_center_median()))<=0],context='FACES'); bm.to_mesh(me); bm.free()
    z='yard' if c.y>-.1 or nm in('house','cap') else 'desk' if (c.z>.55 and c.y<-3.2 and c.x>-.1 and c.x<2.7 and nm not in('rback',)) or nm.startswith('WoodenTable') else 'room'
    if nm in('rfloor','rback','rl','rr','rceil'): z='room'
    groups[z].append(n); o.hide_render=True
    ar=sum(q.area for q in me.polygons)*(n.matrix_world.to_scale().x**2)
    if os.environ.get('LIST'): print('OUT area',z,nm,round(ar,2),[round(v,2) for v in c],[round(v,2) for v in e.dimensions])
for o in bpy.data.objects:
    if o.name.split('.')[0] in('leaf','trunk'): o.hide_render=False
def join(z,obs):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active=obs[0]; bpy.ops.object.make_single_user(object=True,obdata=True); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); bpy.ops.object.join(); o=bpy.context.object; o.name=z; me=o.data; me.uv_layers.new(name='LM'); me.uv_layers.active=me.uv_layers['LM']; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.reveal(); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0025,area_weight=.0,correct_aspect=True,scale_to_bounds=False); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=False,scale=True,merge_overlap=False,margin_method='FRACTION',margin=.0012,shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT'); 
    if os.environ.get('LIST'):
        uv=np.empty(len(me.loops)*2); me.uv_layers['LM'].data.foreach_get('uv',uv); uv=uv.reshape(-1,2); A={}
        for q in me.polygons:
            u=uv[q.loop_start:q.loop_start+q.loop_total]; a=abs(sum(u[i][0]*u[i-1][1]-u[i-1][0]*u[i][1] for i in range(len(u))))/2; k=me.materials[q.material_index].name; x=A.setdefault(k,[0,0,0]); x[0]+=a; x[1]+=q.area; x[2]=max(x[2],a)
        [print('OUT uv',z,k,'uv',round(v[0],4),'area',round(v[1],2),'biggest',round(v[2],4)) for k,v in sorted(A.items(),key=lambda t:-t[1][0])]
    return o
Z={k:join(k,v) for k,v in groups.items()}
if os.environ.get('LIST'): sys.exit()
lights=[o for o in bpy.data.objects if o.type=='LIGHT']; extra=[]
def blur(a,m):
    # a small edge-friendly blur that only takes texels that hold light
    for _ in range(2):
        k=np.zeros_like(a); s_=np.zeros(m.shape)
        for dy in(-1,0,1):
            for dx in(-1,0,1): q=(4 if dx==dy==0 else 2 if dx==0 or dy==0 else 1); mm=np.roll(m,(dy,dx),(0,1)); k+=q*np.roll(a,(dy,dx),(0,1))*mm[...,None]; s_+=q*mm
        a=np.where(m[...,None],k/np.maximum(s_,1e-6)[...,None],a)
    return a
def bake(name):
    for z,o in Z.items():
        S_=SIZE[z]; im=bpy.data.images.new(f'lm_{z}_{name}',S_,S_,float_buffer=True); im.colorspace_settings.name='Non-Color'
        for m in o.data.materials:
            if not m: continue
            nt=m.node_tree; x=nt.nodes.get('BAKE') or nt.nodes.new('ShaderNodeTexImage'); x.name='BAKE'; x.image=im; [setattr(q,'select',False) for q in nt.nodes]; x.select=True; nt.nodes.active=x
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; o.data.uv_layers.active=o.data.uv_layers['LM']; o.data.uv_layers['UVMap'].active_render=True
        bpy.ops.object.bake(type='DIFFUSE',pass_filter={'DIRECT','INDIRECT'},margin=5,use_clear=True,uv_layer='LM')
        a=np.empty(S_*S_*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(S_,S_,4); m_=a[...,:3].max(-1)>1e-6; c=blur(a[...,:3],m_); enc=np.sqrt(np.clip(c/8,0,1)); out=bpy.data.images.new('o',S_,S_); out.colorspace_settings.name='Non-Color'; out.pixels.foreach_set(np.dstack([enc,np.ones((S_,S_))]).astype(np.float32).ravel()); out.filepath_raw=f'{OUT}/lm_{z}_{name}.jpg'; out.file_format='JPEG'; sc.render.image_settings.quality=95; out.save(quality=95) if 'quality' in bpy.types.Image.bl_rna.functions['save'].parameters else out.save(); print('OUT baked',z,name,'mean',c[m_].mean(0).round(3),'max',c.max().round(1),'fill',m_.mean().round(2))
which=os.environ.get('BAKE','night,day').split(',')
if 'night' in which: env.image=NIGHT; nw.nodes['Background'].inputs[1].default_value=.30; bake('night')
if 'day' in which:
    for l in lights: l.hide_render=True
    for m in bpy.data.materials:
        if m.name.startswith(('hung','bulb')) and m.node_tree: m.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=0 if m.name.startswith('hung') else 4
    env.image=DAWN; nw.nodes['Background'].inputs[1].default_value=2.6; light('SUN',(3.6,12,6.4),11,(1,.76,.52),to=(1.2,-3.7,.85)); light('AREA',(-1.2,-1.2,3.0),150,(1,.92,.84),2.5,to=(.6,-4,0)); light('AREA',(1.2,-.1,1.7),60,(1,.90,.80),1.4,to=(1.2,-4,.9)); bake('day')
# arrays ---------------------------------------------------------------------------
def U3(a): return np.stack([-a[...,0],a[...,2],-a[...,1]],-1)
def wstr(f,s): s=s.encode(); f.write(struct.pack('<i',len(s))+s)
parts=[]
def emit(name,o,lm=True):
    me=o.data; me.calc_loop_triangles(); M=np.array(o.matrix_world); n=len(me.vertices); P=np.empty(n*3); me.vertices.foreach_get('co',P); P=P.reshape(-1,3)@M[:3,:3].T+M[:3,3]; T=np.empty(len(me.loop_triangles)*3,int); me.loop_triangles.foreach_get('loops',T); mi=np.empty(len(me.loop_triangles),int); me.loop_triangles.foreach_get('material_index',mi); LV=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',LV); N=np.empty(len(LV)*3); me.corner_normals.foreach_get('vector',N); N=N.reshape(-1,3)@np.linalg.inv(M[:3,:3]).astype(float); N/=np.maximum(np.linalg.norm(N,axis=1),1e-9)[:,None]
    def uv(k): q=np.zeros(len(LV)*2); k in me.uv_layers and me.uv_layers[k].data.foreach_get('uv',q); return q.reshape(-1,2)
    U0,U1=uv('UVMap'),uv('LM') if lm else np.zeros((len(LV),2))
    for k,m in enumerate(me.materials):
        t=T[np.repeat(mi==k,3)]
        if not len(t) or not m: continue
        key=np.c_[LV[t],np.round(U0[t]*4096),np.round(U1[t]*8192),np.round(N[t]*60)].astype(int); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); c=t[first]; parts.append((name,m.name.split('.')[0],P[LV[c]],N[c],U0[c],U1[c],np.zeros((len(c),4)),inv.ravel()))
for z,o in Z.items(): emit(z,o)
# loose things: many small objects merged by material; colour holds the middle of a hanging page or how high on the tree a leaf is
by={}
for nm,o in loose: by.setdefault(nm if 'fern' not in nm else 'fern',[]).append(o)
for nm,obs in by.items():
    k0=len(parts)
    for o in obs: emit(nm,o,False)
    new=parts[k0:]; del parts[k0:]; G_={}
    for i,p in enumerate(new):
        c=np.zeros((len(p[2]),4)); r_=random.random(); lo,hi=p[2].min(0),p[2].max(0); c[:,0]=r_; c[:,1]=(hi[2]-p[2][:,2])/max(hi[2]-lo[2],1e-4); c[:,2]=i%7/7; u1=np.c_[np.full(len(c),(lo[0]+hi[0])/2),np.full(len(c),(lo[1]+hi[1])/2)]; G_.setdefault(p[1],[]).append((*p[:5],u1 if nm in('hung','leaf') else p[5],c,p[7]))
    for mt,L in G_.items():
        T=[];n=0
        for l in L: T.append(l[7]+n); n+=len(l[2])
        parts.append((nm,mt,*[np.concatenate([l[j] for l in L]) for j in(2,3,4,5,6)],np.concatenate(T)))
def flat(m):
    b=m.node_tree.nodes.get('Principled BSDF') if m and m.node_tree else None; return (list(b.inputs['Base Color'].default_value)[:3]+[b.inputs['Roughness'].default_value,b.inputs['Metallic'].default_value]) if b else [.5,.5,.5,.6,0]
with open(f'{OUT}/world.bytes','wb') as f:
    f.write(b'CNW1'+struct.pack('<i',len(parts)))
    for nm,mt,P,N,U0,U1,C,T in parts:
        m=bpy.data.materials.get(mt) or next(x for x in bpy.data.materials if x.name.split('.')[0]==mt); print('OUT part',nm,mt,len(P),len(T)//3); wstr(f,nm); wstr(f,mt); f.write(struct.pack('<5f',*flat(m))); f.write(struct.pack('<ii',len(P),len(T))+U3(P).astype('<f4').tobytes()+U3(N).astype('<f4').tobytes()+U0.astype('<f4').tobytes()+U1.astype('<f4').tobytes()+(np.clip(C,0,1)*255).astype('u1').tobytes()+T.astype('<i4').tobytes())
        for x in (m.node_tree.nodes if m.node_tree else []):
            if x.type=='TEX_IMAGE' and x.image and x.name!='BAKE' and x.image.filepath and '/m/' in bpy.path.abspath(x.image.filepath): mats_used.setdefault(mt,set()).add(x.image.name)
with open(f'{OUT}/textures.txt','w') as f:
    for k,v in mats_used.items():
        for i in sorted(v): f.write(f'{k}\t{i}\t{bpy.path.abspath(bpy.data.images[i].filepath)}\n')
with open(f'{OUT}/marks.txt','w') as f:
    f.write(f'tabletop {zt}\n'); [f.write('hung %.3f %.3f %.3f %.3f %.3f\n'%h) for h in HUNG]
print('OUT world',os.path.getsize(f'{OUT}/world.bytes')//1024,'KB')
