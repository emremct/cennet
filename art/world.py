"""Her place: a room with a desk that opens onto a moonlit stone courtyard, a skin of water on the floor, drawings on lines like laundry.
PH=<poly haven folder> INK=<atlas of 16 drawings> blender -b --disable-autoexec --python art/world.py -- <out> <shot> [w h samples]"""
import bpy,bmesh,os,sys,math,glob,random
from mathutils import Vector
A=sys.argv[sys.argv.index('--')+1:]; OUT,SHOT=A[0],A[1]; W,H,N=(int(x) for x in (A[2:5] or (960,540,48))); PH=os.environ['PH']; INK=os.environ['INK']; random.seed(4); R=random.uniform
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
sc=bpy.context.scene; COL=sc.collection
def img(p,raw=False): i=bpy.data.images.load(p,check_existing=True); i.colorspace_settings.name='Non-Color' if raw else 'sRGB'; return i
def pbr(name,tex,scale,tint=(1,1,1),rough=1.,bump=1.):
    m=bpy.data.materials.new(name); m.use_nodes=True; n=m.node_tree; b=n.nodes['Principled BSDF']; tc=n.nodes.new('ShaderNodeTexCoord'); mp=n.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(scale,)*3; n.links.new(tc.outputs['UV'],mp.inputs[0])
    def t(k,raw): x=n.nodes.new('ShaderNodeTexImage'); x.image=img(f'{PH}/t/{tex}_{k}.jpg',raw); n.links.new(mp.outputs[0],x.inputs[0]); return x
    mx=n.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1; mx.inputs[7].default_value=(*tint,1); n.links.new(t('diff',False).outputs[0],mx.inputs[6]); n.links.new(mx.outputs[2],b.inputs['Base Color'])
    r=n.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY'; r.inputs[1].default_value=rough; n.links.new(t('rough',True).outputs[0],r.inputs[0]); n.links.new(r.outputs[0],b.inputs['Roughness']); nm=n.nodes.new('ShaderNodeNormalMap'); nm.inputs[0].default_value=bump; n.links.new(t('nor',True).outputs[0],nm.inputs[1]); n.links.new(nm.outputs[0],b.inputs['Normal']); return m
def box(name,x0,x1,y0,y1,z0,z1,m):
    """a block with uvs in metres"""
    v=[(x,y,z) for z in(z0,z1) for y in(y0,y1) for x in(x0,x1)]; f=[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)]; me=bpy.data.meshes.new(name); me.from_pydata(v,[],f); u=me.uv_layers.new(name='UVMap')
    for p in me.polygons:
        ax=max(range(3),key=lambda k:abs(p.normal[k]))
        for l in p.loop_indices: c=me.vertices[me.loops[l].vertex_index].co; u.data[l].uv=(c[1],c[2]) if ax==0 else (c[0],c[2]) if ax==1 else (c[0],c[1])
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); me.materials.append(m); o=bpy.data.objects.new(name,me); COL.objects.link(o); return o
def cut(o,cx,cy,w,h,d,arch=True,z0=0):
    """an opening with a round top"""
    n=20; pr=[(-w/2,z0-.1),(w/2,z0-.1)]+([(w/2*math.cos(a),h-w/2+w/2*math.sin(a)) for a in [math.pi*i/n for i in range(n+1)]] if arch else [(w/2,h),(-w/2,h)]); k=len(pr); v=[(cx+x,cy-d,z) for x,z in pr]+[(cx+x,cy+d,z) for x,z in pr]; f=[tuple(range(k))[::-1],tuple(range(k,2*k))]+[(i,(i+1)%k,k+(i+1)%k,k+i) for i in range(k)]; me=bpy.data.meshes.new('cut'); me.from_pydata(v,[],f); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); c=bpy.data.objects.new('cut',me); COL.objects.link(c); c.hide_render=True; q=o.modifiers.new('b','BOOLEAN'); q.object=c; q.operation='DIFFERENCE'; q.solver='EXACT'
def bring(a,loc,rot=0,s=1.,only=None):
    with bpy.data.libraries.load(f'{PH}/m/{a}/{a}.blend') as (src,dst): dst.objects=list(src.objects)
    obs=[o for o in dst.objects if o]; [COL.objects.link(o) for o in obs]; bpy.context.view_layer.update(); mw={o:o.matrix_world.copy() for o in obs}; from mathutils import Matrix
    E=Matrix.Translation(loc)@Matrix.Rotation(math.radians(rot),4,'Z')@Matrix.Scale(s,4); keep=[]
    for o in obs:
        if o.type!='MESH' or 'stash' in o.name or 'wdg' in o.name or not len(o.data.polygons) or (only and not only(o.name.split('.')[0])): continue
        keep.append(o)
    for o in keep: o.constraints.clear(); o.animation_data_clear(); o.parent=None; o.matrix_world=E@mw[o]
    for o in obs:
        if o not in keep: COL.objects.unlink(o)
    bpy.context.view_layer.update(); return None,keep
wall=pbr('stone','old_stone_wall',.42,(.92,.88,.84)); plas=pbr('plaster','white_plaster_02',.40,(.90,.90,.88)); flo=pbr('floor','large_floor_tiles_02',.36,(.80,.76,.72),.8); wood=pbr('planks','oak_wood_planks',.55,(.50,.44,.38)); trim=pbr('trim','sandstone_blocks_05',.45,(.95,.88,.78))
def simple(name,col,rough,metal=0,**k):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*col,1); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal
    for q,v in k.items(): b.inputs[q].default_value=v
    return m
# courtyard: x -5..5, y 0 (her room) .. 15 ---------------------------------------
box('ground',-6,6,-.4,16,-.4,0,flo); L=box('left',-5.5,-5,-.4,16,0,4.6,wall); Rr=box('right',5,5.5,-.4,16,0,4.6,wall); E_=box('end',-5.5,5.5,15,15.5,0,4.6,wall); F=box('house',-5.5,5.5,-.45,0,0,5.4,plas)
cut(F,1.2,-.2,1.5,2.75,.6); cut(F,-2.6,-.2,1.1,2.3,.6,True,.95); cut(E_,0,15.2,2.2,3.3,.6)
for y in(3.2,7.2,11.2): 
    for w_,x in((L,-5.25),(Rr,5.25)):
        o=box('pier',x-.42 if x<0 else x-.38,x+.38 if x<0 else x+.42,y-.28,y+.28,0,4.6,trim)
for x0,x1,y0,y1 in((-5.6,-4.85,-.4,15.6),(4.85,5.6,-.4,15.6),(-5.6,5.6,14.85,15.6)): box('cap',x0,x1,y0,y1,4.6,4.72,trim)
# water: thin, still, a breath of ripples
wm=bpy.data.materials.new('water'); wm.use_nodes=True; n=wm.node_tree; b=n.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(.75,.85,.9,1); b.inputs['Roughness'].default_value=.015; b.inputs['Transmission Weight'].default_value=1; b.inputs['IOR'].default_value=1.33; ns=n.nodes.new('ShaderNodeTexNoise'); ns.inputs['Scale'].default_value=2.2; ns.inputs['Detail'].default_value=2; bp=n.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=.055; tc=n.nodes.new('ShaderNodeTexCoord'); n.links.new(tc.outputs['Object'],ns.inputs[0]); n.links.new(ns.outputs[0],bp.inputs['Height']); n.links.new(bp.outputs[0],b.inputs['Normal'])
me=bpy.data.meshes.new('water'); me.from_pydata([(-5,.0,.045),(5,.0,.045),(5,15,.045),(-5,15,.045)],[],[(0,1,2,3)]); me.materials.append(wm); COL.objects.link(bpy.data.objects.new('water',me))
# her room behind the door ----------------------------------------------------------
box('rfloor',-5,5,-6,-.4,-.2,.06,wood); box('rback',-5,5,-6.3,-6,0,3.4,plas); box('rl',-5.2,-5,-6,-.4,0,3.4,plas); box('rr',5,5.2,-6,-.4,0,3.4,plas); box('rceil',-5,5,-6,-.4,3.4,3.6,plas)
t,to=bring('WoodenTable_01',(1.2,-3.9,.06),0,1.24); zt=max((o.matrix_world@Vector(c)).z for o in to for c in o.bound_box); ext=[(o.matrix_world@Vector(c)) for o in to for c in o.bound_box]; print('OUT table top',round(zt,3),'x',round(min(e.x for e in ext),2),round(max(e.x for e in ext),2),'y',round(min(e.y for e in ext),2),round(max(e.y for e in ext),2))
lp,lo=bring('desk_lamp_arm_01',(1.95,-4.10,zt),215); print('OUT lamp',[tuple(round(c,2) for c in (o.matrix_world@Vector(o.bound_box[6]))) for o in lo][:4]); bring('tea_set_01',(.42,-4.12,zt),20,.62,only=lambda n:not n.lower().startswith('plate')); bring('book_encyclopedia_set_01',(2.02,-3.66,zt),8,.9,only=lambda n:n[-2:] in('01','02','03','04','05','06','07','08')); bring('stationery_supplies',(.62,-3.70,zt),30,1.1); bring('wooden_lantern_01',(-.6,-1.1,.06),20,1.0); bring('antique_ceramic_vase_01',(-1.9,-5.4,.06),0,1.1); bring('potted_plant_04',(2.35,-4.05,zt),0,1.0)
gold=simple('gold',(.83,.55,.22),.2,1); paper=simple('paper',(.86,.82,.74),.85); ink_=simple('ink',(.02,.05,.06),.25); z=zt+.002
def sheet(x,y,rot,w=.30,h=.425,m=paper,dz=0): me=bpy.data.meshes.new('sheet'); c,q=math.cos(rot),math.sin(rot); me.from_pydata([(x+a*c-b*q,y+a*q+b*c,z+dz) for a,b in((-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2))],[],[(0,1,2,3)]); u=me.uv_layers.new(name='UVMap'); [setattr(u.data[i],'uv',v) for i,v in enumerate(((.55,.9),(.15,.9),(.15,.1),(.55,.1)))]; me.materials.append(m); o=bpy.data.objects.new('sheet',me); COL.objects.link(o)
def ring(x,y,zz,R_,r_,m,tilt=(0,0,0)): bpy.ops.mesh.primitive_torus_add(location=(x,y,zz),rotation=tilt,major_radius=R_,minor_radius=r_,major_segments=64,minor_segments=10); bpy.context.object.data.materials.append(m); bpy.ops.object.shade_smooth()
sheet(1.12,-3.98,.06); [sheet(.80+R(-.05,.05),-3.86+R(-.05,.05),R(-.5,.5),dz=-.0012+.0003*i) for i in range(3)]
bpy.ops.mesh.primitive_cylinder_add(radius=.0045,depth=.135,location=(1.34,-3.99,z+.005),rotation=(math.pi/2,0,.5)); bpy.context.object.data.materials.append(ink_); bpy.ops.mesh.primitive_cone_add(radius1=.0044,radius2=.0006,depth=.02,location=(1.34-.0775*math.sin(.5)*-1,-3.99-.0775*math.cos(.5),z+.005),rotation=(math.pi/2,0,.5)); bpy.context.object.data.materials.append(gold)
gx,gy=1.50,-3.80; [ring(gx+d,gy+d*.25,z+.024,.025,.0008,gold,(math.pi/2-.25,0,.25)) for d in(-.032,.032)]; ring(gx,gy,z+.030,.008,.0008,gold,(math.pi/2-.25,0,.25))
for (bx,by,m1) in((.98,-3.66,simple('garnet',(.10,.006,.014),.12)),(1.06,-3.63,simple('jade',(.012,.10,.045),.15))):
    for i in range(22): a=6.283*i/22; bpy.ops.mesh.primitive_uv_sphere_add(radius=.0046,location=(bx+.031*math.cos(a),by+.031*math.sin(a),z+.0046),segments=14,ring_count=8); bpy.context.object.data.materials.append(m1); bpy.ops.object.shade_smooth()
bring('planter_pot_clay',(-4.2,1.2,.0),0,1.4); bring('planter_pot_clay',(4.2,1.3,.0),30,1.2); bring('fern_02',(4.2,1.3,.38),0,1.1)
with bpy.data.libraries.load(f'{PH}/m/jacaranda_tree/jacaranda_tree.blend') as (src,dst): dst.objects=[n for n in src.objects if n in('jacaranda_tree_trunk_LOD1','jacaranda_tree_leaves_a_LOD1')]
tk,lf=sorted(dst.objects,key=lambda o:'leaves' in o.name); [COL.objects.link(o) for o in(tk,lf)]; tk.parent=lf.parent=None; bpy.context.view_layer.update()
vs=[tk.matrix_world@v.co for v in tk.data.vertices]; h0=min(v.z for v in vs); h1=max(v.z for v in vs); sc_t=5.6/(h1-h0); base=[v for v in vs if v.z<h0+.3]; cx=sum(v.x for v in base)/len(base); cy=sum(v.y for v in base)/len(base); X=Vector((-3.7,8.6,0)); T_=lambda v:Vector(((v.x-cx)*sc_t,(v.y-cy)*sc_t,(v.z-h0)*sc_t))+X
dc=tk.modifiers.new('d','DECIMATE'); dc.ratio=.45; tk.matrix_world=__import__('mathutils').Matrix.Translation(X)@__import__('mathutils').Matrix.Scale(sc_t,4)@__import__('mathutils').Matrix.Translation(Vector((-cx,-cy,-h0)))@tk.matrix_world; tk.name='trunk'
tips=[T_(v) for v in vs if v.z>h0+(h1-h0)*.42]; random.shuffle(tips); crown=[]
for q in tips:
    if all((q-c).length>.42 for c in crown): crown.append(q)
    if len(crown)>=150: break
me=lf.data; k_=.95
for c in crown:
    for rep in range(2):
        o=bpy.data.objects.new('leaf',me); COL.objects.link(o); s_=k_*R(.7,1.25); o.scale=(s_,)*3; o.location=c+Vector((R(-.25,.25),R(-.25,.25),R(-.05,.25))); o.rotation_euler=(R(-.5,.5),R(-.5,.5),R(0,6.3))
lf.hide_render=True; bpy.data.objects.remove(lf); print('OUT crown',len(crown))
# a plain stool, a rug, a shelf, drawings on her walls, a string of small lamps
seat=wood; bpy.ops.mesh.primitive_cylinder_add(radius=.19,depth=.035,location=(1.14,-4.62,.515),vertices=48); bpy.context.object.data.materials.append(simple('stool',(.30,.17,.09),.45)); bpy.context.object.name='stool'
for k in range(3): a_=2.1*k+.5; bpy.ops.mesh.primitive_cylinder_add(radius=.016,depth=.46,location=(1.14+.13*math.cos(a_),-4.62+.13*math.sin(a_),.28),rotation=(-.14*math.sin(a_),.14*math.cos(a_),0),vertices=16); bpy.context.object.data.materials.append(bpy.data.materials['stool'])
box('shelf',-1.6,-.1,-.62,-.42,1.45,1.49,wood) if False else None
sh=box('shelf',2.4,4.6,-.72,-.46,1.34,1.38,wood); sh2=box('shelf',2.4,4.6,-.72,-.46,1.86,1.90,wood); bring('book_encyclopedia_set_01',(2.9,-.60,1.38),180,.95); bring('antique_ceramic_vase_01',(4.2,-.60,1.38),40,.7); bring('planter_pot_clay',(3.1,-.60,1.90),0,.6); bring('fern_02',(3.1,-.60,2.02),0,.42,only=lambda n:n.endswith('_c')); bring('tea_set_01',(4.0,-.60,1.90),0,.7,only=lambda n:'teapot' in n)
def atlas_uv(i): return (i%4)/4,1-(i//4+1)/4
def page(name,P,w,h,m,i,seg=(1,1)):
    """a sheet of paper; P maps (q -.5.5, r 0..1) to a place"""
    nx,nz=seg; u0,v0=atlas_uv(i); v=[];uv=[];fc=[]
    for a in range(nz+1):
        for k in range(nx+1): v.append(P(k/nx-.5,a/nz)); uv.append((u0+(.012+k/nx*.976)/4,v0+(.012+(1-a/nz)*.976)/4))
    for a in range(nz): fc+=[(a*(nx+1)+k,a*(nx+1)+k+1,(a+1)*(nx+1)+k+1,(a+1)*(nx+1)+k) for k in range(nx)]
    me=bpy.data.meshes.new(name); me.from_pydata(v,[],fc); l=me.uv_layers.new(name='UVMap')
    for lp in me.loops: l.data[lp.index].uv=uv[lp.vertex_index]
    me.materials.append(m); o=bpy.data.objects.new(name,me); COL.objects.link(o); return o
def pagemat(name,em):
    m=bpy.data.materials.new(name); m.use_nodes=True; n=m.node_tree; b=n.nodes['Principled BSDF']; x=n.nodes.new('ShaderNodeTexImage'); x.image=img(INK); n.links.new(x.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.85
    if em: mu=n.nodes.new('ShaderNodeMix'); mu.data_type='RGBA'; mu.blend_type='MULTIPLY'; mu.inputs[0].default_value=1; mu.inputs[7].default_value=(1,.70,.38,1); n.links.new(x.outputs[0],mu.inputs[6]); n.links.new(mu.outputs[2],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=em
    return m
pin=pagemat('pinned',0); hung=pagemat('hung',2.4); k=0
for (wx,wz) in((-.05,1.95),(-.05,1.42),(-.50,1.70),(-.95,2.05),(-.95,1.52),(-1.42,1.80),(.10,2.45),(-.42,2.30),(2.15,2.35),(2.12,1.78)):
    w=R(.26,.36); h=w*1.42; t=R(-.07,.07); page('pin',lambda q,r_:(wx-q*w*math.cos(t)-(.5-r_)*h*math.sin(t)*0,-.462-.004*r_*r_*R(.5,2),wz+(.5-r_)*h-q*w*math.sin(t)),w,h,pin,(k*5+3)%16); k+=1
for i in range(9): w=R(.30,.42); h=w*1.42; y=-5.4+i*.55; z_=1.75+.35*math.sin(i*2.1); page('pin',lambda q,r_:(-4.985+.01*r_,y+q*w,z_+(.5-r_)*h),w,h,pin,(i*7+2)%16)
bulb=simple('bulb',(1,.8,.5),.3); bulb.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value=(1,.60,.24,1); bulb.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=38
wire=simple('wire',(.02,.02,.02),.6); cu=bpy.data.curves.new('w','CURVE'); cu.dimensions='3D'; cu.bevel_depth=.003; sp=cu.splines.new('POLY'); pts=[]
for i in range(61): x=-4.6+9.2*i/60; q=(x+4.6)/9.2*4; pts.append((x,-.50,3.02-.20*math.sin((q%1)*math.pi)))
sp.points.add(60); [setattr(sp.points[i],'co',(*p,1)) for i,p in enumerate(pts)]; cu.materials.append(wire); COL.objects.link(bpy.data.objects.new('wire',cu))
for i in range(2,60,4): bpy.ops.mesh.primitive_uv_sphere_add(radius=.017,location=(pts[i][0],pts[i][1],pts[i][2]-.03),segments=12,ring_count=8); bpy.context.object.data.materials.append(bulb); bpy.context.object.name='bulb'; bpy.ops.object.shade_smooth()
# drawings on lines -------------------------------------------------------------------
cnt=0; HUNG=[]; rope=bpy.data.materials.new('rope'); rope.use_nodes=True; rope.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.35,.28,.2,1)
for li,y in enumerate((1.7,2.7,3.7,4.7,5.8,6.9,8.1,9.3,10.6,11.9)):
    z0=2.62+R(-.15,.45); sag=.38+R(0,.15); sl=R(-.9,.9); f=lambda x:z0-sag*(1-(x/5)**2); cu=bpy.data.curves.new('rope','CURVE'); cu.dimensions='3D'; cu.bevel_depth=.007; s=cu.splines.new('POLY'); s.points.add(24)
    for i in range(25): x=-5+10*i/24; s.points[i].co=(x,y+sl*x/5,f(x),1)
    cu.materials.append(rope); COL.objects.link(bpy.data.objects.new('rope',cu)); x=-4.3+R(0,.4)
    while x<4.3:
        w=R(.30,.66); h=w*R(1.15,1.4); 
        if abs(x+w/2-.6)>R(.35,.75): # a way to walk through
            tw=R(-.25,.25); ph=R(0,6); ys=y+sl*(x+w/2)/5; c_=(x+w/2,ys,f(x+w/2)-.02); page('hung',lambda q,r_:(c_[0]-q*w*math.cos(tw*r_),c_[1]+q*w*math.sin(tw*r_)+.035*r_*math.sin(q*5+ph)+.05*r_*r_*math.sin(ph),c_[2]-r_*h),w,h,hung,cnt*7%16,(6,8)); HUNG.append((*c_,w,h)); cnt+=1
        x+=w+R(.08,.35)
print('OUT pages',cnt)
# light ---------------------------------------------------------------------------------
def light(k,loc,en,col,size=.1,to=None): l=bpy.data.lights.new(k,k); l.energy=en; l.color=col; o=bpy.data.objects.new(k,l); COL.objects.link(o); o.visible_glossy=(k=='SUN'); o.visible_transmission=False; o.visible_camera=False; o.location=loc; (setattr(l,'angle',.012) if k=='SUN' else setattr(l,'shadow_soft_size',size) if k!='AREA' else setattr(l,'size',size)); o.rotation_euler=((Vector(to)-Vector(loc)).to_track_quat('-Z','Y').to_euler() if to else (0,0,0)); return o
light('SUN',(6,4,12),1.5,(.56,.70,1.),to=(-1,7,0)); light('POINT',(1.62,-3.98,zt+.42),20,(1,.74,.48),.05); light('POINT',(.6,-2.4,2.5),70,(1,.76,.52),.5); light('POINT',(-2.6,-2.2,1.9),26,(1,.74,.50),.4)
for y in(2.4,4.6,6.8,9.2,11.4): light('POINT',(R(-3.2,3.2),y,2.1),5,(1,.68,.36),.5)
if SHOT=='export': exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'bake.py')).read()); sys.exit()
w=sc.world or bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; n=w.node_tree; e=n.nodes.new('ShaderNodeTexEnvironment'); e.image=bpy.data.images.load(f'{PH}/h/rogland_moonlit_night.hdr'); n.links.new(e.outputs[0],n.nodes['Background'].inputs[0]); n.nodes['Background'].inputs[1].default_value=.16
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); COL.objects.link(cam); sc.camera=cam; S_={'yard':((.9,13.6,1.55),(.7,0,1.75),24),'walk':((.75,7.4,1.45),(1.15,0,1.55),28),'desk':((.72,-3.02,1.42),(1.30,-4.02,.80),34)}[SHOT]; cam.location=S_[0]; cam.rotation_euler=(Vector(S_[1])-Vector(S_[0])).to_track_quat('-Z','Y').to_euler(); cam.data.lens=S_[2]
sc.render.engine='CYCLES'; pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='METAL'; pr.get_devices(); [setattr(d,'use',True) for d in pr.devices]; sc.cycles.device='GPU'; sc.cycles.samples=N; sc.cycles.use_denoising=True; sc.cycles.max_bounces=6; sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; sc.view_settings.exposure=.7
sc.render.resolution_x=W; sc.render.resolution_y=H; sc.render.image_settings.file_format='JPEG'; sc.render.image_settings.quality=93; sc.render.filepath=f'{OUT}/world_{SHOT}.jpg'; bpy.ops.render.render(write_still=True); print('OUT rendered',SHOT)
