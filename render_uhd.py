import bpy as b, sys, math, random
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parent
args=sys.argv[sys.argv.index('--')+1:]
res=int(args[0])
def mat(col,rough=.6,tex=None,scale=3,emit=0):
 m=b.data.materials.new("surface");m.use_nodes=True
 n=m.node_tree.nodes;link=m.node_tree.links.new;p=n.get("Principled BSDF")
 p.inputs["Base Color"].default_value=(*col,1);p.inputs["Roughness"].default_value=rough
 if emit:
  p.inputs["Emission Color"].default_value=(*col,1);p.inputs["Emission Strength"].default_value=emit
 if tex:
  coord=n.new('ShaderNodeTexCoord'); mp=n.new('ShaderNodeVectorMath');mp.operation='SCALE';mp.inputs[3].default_value=1/scale
  link(coord.outputs['Object'],mp.inputs[0])
  for kind in ['Diffuse','nor_gl']:
   t=n.new('ShaderNodeTexImage');t.image=b.data.images.load(str(root/'build'/'textures'/(tex+'-'+kind+'.jpg')),check_existing=True)
   t.projection='BOX';link(mp.outputs[0],t.inputs[0])
   if kind=='Diffuse':
    mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=(*col,1)
    link(t.outputs[0],mix.inputs[1]);link(mix.outputs[0],p.inputs['Base Color'])
   else:
    t.image.colorspace_settings.name='Non-Color';nm=n.new('ShaderNodeNormalMap');nm.inputs[0].default_value=.36;link(t.outputs[0],nm.inputs[1]);link(nm.outputs[0],p.inputs['Normal'])
 return m
def box(x,y,z,w,d,h,m,bevel=0):
 mesh=b.data.meshes.new('block')
 mesh.from_pydata([(i*w/2,j*d/2,k*h/2) for i in (-1,1) for j in (-1,1) for k in (-1,1)],[],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)])
 ob=b.data.objects.new('block',mesh);s.collection.objects.link(ob);ob.location=(x,y,z);mesh.materials.append(m)
 if bevel:
  mod=ob.modifiers.new('edge','BEVEL');mod.width=bevel;mod.segments=2
 return ob
def aim(ob,v):ob.rotation_euler=(Vector(v)-ob.location).to_track_quat('-Z','Y').to_euler()
def light(pos,target,power,size,kind='AREA'):
 bdata=b.data.lights.new('fixture',kind);o=b.data.objects.new('fixture',bdata);s.collection.objects.link(o);o.location=pos;o.data.energy=power;o.data.color=(1,.92,.79);aim(o,target)
 if kind=='AREA':o.data.size=size
 else:o.data.angle=size
 return o
def number(x,y,z,label,sz,m):
 b.ops.object.text_add(location=(x,y,z),rotation=(math.pi/2,0,0));t=b.context.object.data;t.body=label;t.size=sz;t.align_x='CENTER';t.align_y='CENTER';t.materials.append(m);return b.context.object
def camera(pos,target,lens):
 b.ops.object.camera_add(location=pos);s.camera=b.context.object;s.camera.data.lens=lens;aim(s.camera,target)
sys.path.insert(0,str(root))
import daylight, photographic as photo
for job in args[1:]:
 scene,period=job.split(':') if ':' in job else (job,'day')
 b.ops.wm.read_factory_settings(use_empty=True);s=b.context.scene;random.seed(4)
 s.render.engine='CYCLES';s.cycles.samples=5 if res<1000 else (32 if scene in ("outdoor","reference100","indoor") else 18);s.cycles.use_denoising=True;s.cycles.max_bounces=6
 pref=b.context.preferences.addons['cycles'].preferences;pref.compute_device_type='OPTIX';pref.get_devices()
 for dev in pref.devices:dev.use=dev.type=='OPTIX'
 s.cycles.device='GPU'
 s.render.resolution_x=res;s.render.resolution_y=res*9//16;s.render.resolution_percentage=100
 s.world=b.data.worlds.new('sky');s.world.color=(.52,.69,.94) if scene!='indoor' else (.008,.009,.01)
 s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
 black=mat((.013,.016,.018));metal=mat((.14,.17,.19),.3);yellow=mat((.94,.6,.06));ivory=mat((.85,.84,.76))
 white=mat((3.6,3.4,3.25),.8,'grey_plaster',4)
 grey=mat((1.3,1.32,1.4),.55,'concrete_wall_004',4)
 green=mat((.015,.105,.067),.26)

 def view(height,lens,horizon):
  camera((0,0,height),(0,50,height),lens)
  s.camera.data.clip_end=600
  s.camera.data.shift_y=(horizon-.5)*9/16
 def grain(m,size,strength):
  n=m.node_tree.nodes;link=m.node_tree.links.new;p=n.get("Principled BSDF")
  c=n.new('ShaderNodeTexCoord');t=n.new('ShaderNodeTexNoise');t.inputs['Scale'].default_value=size
  link(c.outputs['Object'],t.inputs[0])
  bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=strength;bump.inputs['Distance'].default_value=.015
  link(t.outputs[0],bump.inputs['Height']);link(bump.outputs[0],p.inputs['Normal'])
 def backdrop(y,width,z):
  if scene not in ('outdoor','reference100'):
   path,line={'atrium':('toa_payoh',.69),'urban':('singapore',.63),'garden':('bukit_timah',.49),'rainforest':('bukit_timah',.37),'courtyard':('toa_payoh',.72),'heritage':('singapore',.66),'civic':('toa_payoh',.57)}[scene]
   photo.background('assets/'+path+'.jpg',y,104 if scene!='urban' else 152,line,period,1.5)
   return
  b.ops.mesh.primitive_plane_add(size=2,location=(0,y,z),rotation=(math.pi/2,0,0))
  o=b.context.object;o.scale=(width/2,width/6,1)
  m=mat((0,0,0),emit=1.3);t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=b.data.images.load(str(root/'art/trees.png'))
  m.node_tree.links.new(t.outputs[0],m.node_tree.nodes.get("Principled BSDF").inputs['Emission Color']);o.data.materials.append(m)
 if scene in ('rainforest','waterfront','heritage','garden','courtyard','civic','coastal'):
  sys.path.insert(0,str(root))
  s.cycles.use_adaptive_sampling=True;s.cycles.adaptive_threshold=.032
  import environments
  environments.build(scene,s,view,box,mat,grain,light,backdrop,res,period)
 elif scene=='indoor':
  view(1.45,32.15,.493)
  floor=photo.floor(mat,'concrete_floor_02',5,(.57,.6,.62),.52)
  box(0,31,-.1,19,74,.2,floor)
  band=mat((.023,.115,.065),.38)
  for y in [3.95,19,35]:
   box(0,y,.002,18,1.13,.003,band)
   for offset in [-.59,.59]:box(0,y+offset,.003,18,.04,.003,ivory)
  for i in range(-4,5):
   box(i*2,3.94,.005,.033,1.09,.004,ivory)
  box(0,31,5.5,19,74,.3,black)
  seam=mat((.06,.059,.055))
  for x in range(-8,9,3):box(x+.5,30,.0006,.008,68,.001,seam)
  for y in range(5,59,5):box(0,y,.0006,18,.007,.001,seam)
  wall=mat((2.25,2.32,2.29),.66,'grey_plaster',2.4)
  grain(wall,68,.1)
  foam=mat((.031,.031,.037),.95,'concrete_wall_004',3);grain(foam,160,.6)
  steel=mat((.13,.14,.14),.32)
  for side in [-1,1]:
   for z in (1.24,2.55,3.91):
    box(side*8.991,30,z,.033,63,.014,seam)
   for y in range(6,59,6):
    box(side*8.954,y,3.05,.085,.86,.41,steel,.015)
    for j in range(8):box(side*8.90,y,2.9+j*.041,.031,.8,.02,black)
    for z in (1.13,1.36,2.44,2.66):box(side*8.964,y-.83,z,.056,.032,.032,steel)
    box(side*8.95,y-.98,4,.055,.062,2.25,steel)
    box(side*8.96,y-.98,2.89,.079,.17,.22,steel,.01)
   box(side*8.94,30,4.54,.09,64,.08,steel)
   box(side*9.16,29,2.7,.3,70,5.5,wall)
   box(side*9,29,.07,.025,70,.14,steel)
   for y in range(2,60,3):
    box(side*9.004,y,2.6,.02,.012,5.2,seam)
    for z in [.35,3.5]:box(side*8.99,y+.08,z,.014,.023,.023,metal)
   for y in range(3,59,4):
    light((side*8.32,y,4.16),(side*9.1,y,1.38),495,.32)
    box(side*8.33,y,4.24,.42,.86,.08,mat((1,.94,.83),emit=8))
   for y in [13,29,45]:
    box(side*8.97,y,1.2,.1,1.48,2.4,black)
    box(side*8.91,y,1.16,.05,1.34,2.32,steel)
    box(side*8.85,y+.4,1,.09,.26,.04,ivory)
    box(side*8.88,y,2.59,.09,.58,.19,green)
    for z in [.26,1.96]:box(side*8.865,y-.64,z,.045,.05,.17,metal)
   # Recessed service channels and individually fastened wall panels.
   for z in (0.22,2.88,3.04):
    box(side*8.976,32,z,.047,64,.031,steel,.003)
   for y in range(4,60,3):
    for z in (.22,2.88,3.04):box(side*8.942,y,z,.022,.045,.067,black,.003)
    for j in range(7):box(side*8.98,y+.043*j,3.58,.04,.012,.29,steel)
   for y in range(3,61,4):
    box(side*8.33,y,4.31,.51,.97,.075,black,.01)
    for offset in (-.48,.48):box(side*8.33,y+offset,4.21,.52,.032,.16,steel)
   for y in range(5,60,5):
    box(side*8.48,y,.003,.34,.033,.004,ivory)
    number(side*8.89,y,1.65,str(y),.21,black).rotation_euler.z=-side*math.pi/2
  for y in range(3,60,2):
   box(0,y,4.78,18,.24,1.07,foam,.012).rotation_euler.x=.17
   box(0,y+.086,4.251,18,.253,.042,black,.006)
   for x in [-8,-4,0,4,8]:box(x,y-.14,4.78,.025,.02,1,black).rotation_euler.x=.17
  for y in range(2,59,5):
   for x in (-3.55,3.55):
    box(x,y,4.16,1.44,.42,.115,steel,.018)
    box(x,y,4.09,1.28,.33,.036,mat((.87,.93,1),emit=5))
    light((x,y,4.04),(x*.95,y,0),202+27*math.sin(x+y),2.25)
  for y in range(5,55,10):
   for side in (-1,1):
    light((side*6.2,y,3.64),(side*4,y,4.5),48,2)
  for y in range(59,322,4):
   for side in [-1,1]:
    light((side*8.32,y,4.16),(side*9.1,y,1.38),495,.32)
    box(side*8.33,y,4.24,.42,.86,.08,white)
  for y in [65,100,200,300]:box(0,y,.002,18,1.1,.003,band)
  box(0,193,0,18,260,.001,floor)
  for side in [-1,1]:box(9.16*side,195,2.7,.3,270,5.5,wall)
  for y in range(61,322,5):
   box(0,y,4.87,18,4.98,1.15,foam)
   light((0,y,4.12),(0,y,0),415,4.6)
  box(0,322,2.4,18,.3,5,metal)
  for z in [.3,2.8,4.1]:
   box(0,321,z,18,1,.5,black)
   box(0,320.49,z+.23,18,.05,.11,steel)
  for i in range(-4,5):
   box(i*1.95,320.42,3.28,.11,.11,.09,ivory)
  light((0,316,4),(0,322,2),1450,9)
  for i in range(36):box((i-17.5)*.5,321.68,1.6,.493,.1,2.42,foam)
  s.view_settings.exposure=-.56
 else:
  s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.55,.67,.85,1)
  b.ops.object.light_add(type='SUN',rotation=(.49,-.5,.06));sun=b.context.object.data;sun.energy=2.3;sun.angle=.06
  s.view_settings.exposure=.13
  grass=mat((1.15,1.57,.91),.85,'grass_ground',7)
  if scene in ('outdoor','reference100'):
   view(1.58,36,.5)
   grass=photo.floor(mat,'Ground037',5.6,(.63,.74,.49),.86)
   box(0,165,-.15,65,350,.3,grass)
   backdrop(365,396,51)
   bank=mat((1.05,1.33,.81),.87,'leafy_grass',6)
   # Break up repeated ground tiles with broad uneven moisture and wear.
   for soil in (grass,bank):
    nodes=soil.node_tree.nodes;wire=soil.node_tree.links.new
    base=nodes.get('Principled BSDF').inputs['Base Color']
    patch=nodes.new('ShaderNodeTexNoise');patch.inputs['Scale'].default_value=.32
    patch.inputs['Detail'].default_value=6
    wire(nodes.new('ShaderNodeTexCoord').outputs['Object'],patch.inputs[0])
    ramp=nodes.new('ShaderNodeValToRGB')
    for key,pos,rgb in zip(ramp.color_ramp.elements,[.28,.72],[(.36,.39,.32,1),(1.26,1.02,.81,1)]):
     key.position=pos;key.color=rgb
    wire(patch.outputs[0],ramp.inputs[0])
    shade=nodes.new('ShaderNodeMixRGB');shade.blend_type='MULTIPLY';shade.inputs[0].default_value=1
    wire(base.links[0].from_socket,shade.inputs[1]);wire(ramp.outputs[0],shade.inputs[2]);wire(shade.outputs[0],base)
   for side in [-1,1]:
    # A continuous bank with a rolling crest and a sheltered foot.
    verts=[];faces=[]
    for row in range(351):
     y=row-8
     for col in range(14):
      x=11.7+col
      z=-.23+min(col,10)*.585+(.48*math.sin(y*.14+side)+.24*math.sin(y*.48)+.12*math.sin(y*1.7+col))*(.28+.072*col)
      verts.append((side*x,y,z))
      if row and col:
       n=len(verts)-1;quad=(n-15,n-14,n,n-1);faces.append(quad if side>0 else quad[::-1])
    mesh=b.data.meshes.new('bank');mesh.from_pydata(verts,[],faces);mesh.materials.append(bank)
    for poly in mesh.polygons:poly.use_smooth=True
    s.collection.objects.link(b.data.objects.new('bank',mesh))
   box(0,332,1.27,34,10,5,bank).rotation_euler.x=.55
   # Tufts use a shared mesh with individually oriented, tapered blades.
   blades=[mat((v*.47,v,v*.14),.9) for v in [.085,.155,.205,.27,.32]]
   verts=[];faces=[];ids=[]
   for i in range(146000 if res>1000 else 22000):
    y=4.4+103*random.random()**2.65;x=random.uniform(-1,1)*min(12,y*.57)
    z=0
    if i%6==0:
     x=random.choice([-1,1])*random.uniform(12,21);y=random.uniform(18,61)
     col=abs(x)-11.7
     z=-.25+col*.585+(.48*math.sin(y*.14+(1 if x>0 else -1))+.24*math.sin(y*.48)+.12*math.sin(y*1.7+col))*(.28+.072*col)
    if math.sin(x*2.5)+math.sin(y*3.3+x)+math.cos(x*6.2-y*4.2)>2.16:continue
    for j in range(5):
     a=random.uniform(0,6.283);u,v=math.cos(a),math.sin(a)
     p=x+u*.018;q=y+v*.018;k=len(verts)
     verts.extend([(p-.002*v,q+.002*u,z-.003),(p+.002*v,q-.002*u,z-.003),(p+u*.009,q+v*.009,z+random.uniform(.005,.017))])
     faces.append((k,k+1,k+2));ids.append(random.randrange(5))
   mesh=b.data.meshes.new('grass');mesh.from_pydata(verts,[],faces)
   for m in blades:mesh.materials.append(m)
   mesh.polygons.foreach_set('material_index',ids)
   s.collection.objects.link(b.data.objects.new('grass',mesh))
   del verts,faces,ids
   board=[mat((c*1.55,c*1.48,c*1.35),.87,'concrete_wall_004',4) for c in [.16,.21,.19,.135,.18]]
   for y in range(25,301,25):
    for side in [-1,1]:
     box(10.96*side,y,.32,.085,.085,.64,metal)
     box(10.96*side,y,.65,.59,.062,.31,black)
     number(side*10.96,y-.038,.65,str(y),.212,ivory)
   if scene=='reference100':
    for x in [-6,-2,2,6]:box(x,100,.5725,.455,.01,1.145,yellow)
   for y in (100,200,300):
    half=10.2
    mid=5.4
    for j in range(6):
     z=mid+(j-2.5)*.179
     box(0,y,z,half*2+.32,.34,.175,random.choice(board),.004)
     for x in range(-10,11,2):box(x,y-.18,z,.026,.018,.026,metal)
    for x in [-half,half]:
     box(x,y,mid/2,.28,.42,mid,board[1])
     box(x,y,.14,.45,.56,.28,grey)
    for j in range(89):box((j-44)*.23,y,mid-.625,.225,.28,.17,random.choice(board))
  elif scene=='atrium':
   view(1.64,32.15,.589)
   sun.energy=3.4;sun.angle=.09
   s.view_settings.exposure=-.24
   stone=photo.floor(mat,'floor_tiles_02',4.7,(1.04,1.07,1.08),.24)
   trim=mat((.19,.12,.068),.27)
   cream=mat((.76,.67,.51),.44)
   glass=mat((.037,.078,.095),.105)
   glass.node_tree.nodes.get("Principled BSDF").inputs["Metallic"].default_value=.43
   trim.node_tree.nodes.get("Principled BSDF").inputs["Metallic"].default_value=.74
   glow=mat((1,.73,.49),emit=4)
   bays=[mat(c,.18) for c in [(.11,.16,.165),(.19,.12,.09),(.034,.061,.095)]]
   retail=[mat(c,emit=2.2) for c in [(1,.74,.52),(.75,.91,1),(.92,.85,.63)]]
   sky=mat((.57,.83,1),emit=2.6)
   box(0,163,-.12,38,345,.24,stone)
   for x in [-7.7,7.7]:box(x,36,.0006,.056,84,.001,trim)
   for y in range(12,76,22):box(0,y,.0006,22,.019,.001,trim)
   for side in [-1,1]:
    for x in [6.5,6.63,7.23]:box(side*x,36,.002,.085,84,.002,trim)
    for z in [0,4.8,9.6]:
     box(side*14,36,z+2.4,1,84,4.8,cream)
     for y in range(0,76,6):
      box(side*13.42,y,z+2.13,.28,5.58,4.16,glass)
      box(side*13.21,y,z+2.14,.18,5.11,3.63,random.choice(bays))
      if (y//6+side+int(z))%3:
       for j in range(5):
        box(side*12.85,y-2+j,z+.7,.43,.85,1.3,random.choice(bays))
        box(side*12.8,y-2+j,z+1.4,.49,.87,.055,trim)
        box(side*12.79,y-2+j,z+1.65,.23,.37,.45,random.choice([cream,trim,ivory]))
       box(side*12.54,y,z+2,.04,.07,3.8,trim)
      if random.random()<.46:
       for n in range(17):box(side*13.09,y,z+.36+n*.2,.13,5.1,.026,trim)
      else:
       box(side*12.98,y,z+3.45,.23,4.9,.039,random.choice(retail))
       for n in (-1,1):
        box(side*12.91,y+n*.68,z+1.47,.09,.043,2.87,trim)
        box(side*12.84,y+n*.1,z+1.26,.06,.043,.49,ivory)
      for k in (0,1,7,8):box(side*13.08,y+k*.55-2.2,z+2.14,.15,.052,3.58,cream)
      box(side*13,y,z+4.07,.22,random.choice([3.15,4.55,5.05]),.065,glow)
      box(side*10.5,y+3,z+2.4,.96,.82,4.8,stone,.04)
      box(side*10.5,y+3,z+.22,1,.86,.44,trim)
      light((side*11.8,y,z+4.14),(side*13,y,z+1.8),220,2.2)
     if z:
      box(side*11.9,36,z-.38,7.5,84,.68,cream,.025)
      box(side*8.13,36,z-.65,.12,84,.087,glow)
      box(side*8.22,36,z+1,.09,84,.084,metal)
      for i in range(4):box(side*8.22,36,z+.14+i*.214,.038,84,.026,metal)
      for i in range(52):box(side*8.22,i*1.5,z+.48,.069,.066,1.04,metal)
   for j in range(-12,13):
    a=j*.055
    x=17*math.sin(a);z=14+17*(math.cos(a)-.8)
    box(x,35,z,.105,84,.24,ivory).rotation_euler.y=a
    for y in range(0,79,3):box(x,y,z-.2,.951,.145,.26,ivory).rotation_euler.y=a
   backdrop(334,120,16)
   for i in range(-7,8):box(i*1.6,330.7,8,.107,.3,17,metal)
   for z in range(1,18,2):box(0,330.66,z,28,.2,.094,metal)
   for y in [31,60]:
    box(0,y,4.45,18,3,.56,stone,.035)
    for dy in [-1.43,1.43]:
     box(0,y+dy,5.79,18,.06,.071,metal)
     box(0,y+dy,4.26,18,.21,.06,glow)
     for x in range(-8,9):box(x,y+dy,5.26,.045,.048,1.1,metal)
  else:
   view(1.57,32.15,.547);s.view_settings.exposure=.87;sun.angle=.12
   backdrop(350,184,27)
   box(0,163,-.1,44,345,.2,mat((2.15,2.06,1.96),.82,'asphalt_02',7))
   for side in [-1,1]:
    for y in range(4,104,6):
     x=side*4.84
     box(x,y,.004,.32,.59,.008,black)
     for k in range(14):box(x,y-.26+k*.04,.01,.31,.019,.012,metal)
   for y in (8.3,14.9,26.3,43,67,87):
    x=random.choice([-1,1])*random.uniform(2.9,4.4)
    box(x,y,.0006,.87,1.21,.001,mat((1.63,1.57,1.49),.89,'asphalt_02',3))
   def avenue_tree(x,y):
    bark=mat((.89,.85,.75),.87,'bark_brown_02',1.3)
    leaves=[mat((v*.67,v*1.48,v*.25),.84) for v in [.05,.095,.134,.207,.28]]
    verts=[];faces=[];ids=[]
    def branch(a,b,r,end):
     axis=(b-a).normalized();u=axis.orthogonal().normalized();v=axis.cross(u)
     k=len(verts)
     for pt,rad in [(a,r),(b,end)]:
      for j in range(9):
       ang=j*math.tau/9
       verts.append(pt+(math.sin(ang)*u+math.cos(ang)*v)*rad*random.uniform(.91,1.12))
     for j in range(9):
      l=(j+1)%9;faces.append((k+j,k+j+9,k+l+9,k+l));ids.append(0)
    def rand(a):return random.uniform(-a,a)
    def grow(a,d,rad,level):
     b=a+d;branch(a,b,rad,rad*.57)
     if level:
      for j in range(3):
       grow(b,d*.61+Vector((rand(.78),rand(.83),rand(.48))),rad*.54,level-1)
     else:
      for j in range(72 if y<38 else 28):
       p=b+Vector((rand(.88),rand(.81),rand(.48)))
       u=Vector((rand(.17),rand(.18),rand(.077)));v=Vector((-u.y,u.x,rand(.075)))*.52
       k=len(verts);tone=random.randint(1,5)
       # Fold each leaf about a curved midrib and narrow its pointed tip.
       v*=.68;dip=Vector((0,0,-.029))
       verts.extend([p-u,p-u*.38+v*.88+dip,p+u*.32+v*.69+dip,p+u+dip,p+u*.32-v*.69+dip,p-u*.38-v*.88+dip,p])
       for a,c,d in ((0,1,6),(6,1,2),(6,2,3),(6,3,4),(6,4,5),(6,5,0)):
        faces.append((k+a,k+c,k+d));ids.append(tone)
    a=Vector((x,y,0));b=a+Vector((rand(.4),rand(.33),random.uniform(2.43,3.76)))
    branch(a,b,.32,.21)
    for j in range(5):
     t=j*1.257+rand(.2)
     grow(b,Vector((1.8*math.cos(t),1.9*math.sin(t),random.uniform(1,2.7))),.14,3)
    mesh=bpydata.meshes.new('canopy');mesh.from_pydata(verts,[],faces)
    for m in [bark]+leaves:mesh.materials.append(m)
    mesh.polygons.foreach_set('material_index',ids)
    s.collection.objects.link(bpydata.objects.new('tree',mesh))
   bpydata=b.data
   glass=[mat((v,v*1.37,v*1.54),.17) for v in [.027,.045,.086,.116]]
   curb=mat((1.2,1.2,1.18),.73,'concrete_wall_004',1.5)
   wall=mat((2.22,2.21,1.94),.78,'grey_plaster',5)
   for side in [-1,1]:
    box(side*6.53,52,.06,2.72,112,.12,grass)
    box(side*8.9,52,.09,2.25,112,.18,curb)
    for j in range(98):
     if j%8==1:box(side*4.94,j*1.1,.002,.163,1.06,.003,grey)
     box(side*5.14,j*1.1,.086,.19,1.088,.17,curb,.012)
    for j in range(10):
     if j!=(3 if side>0 else 6):avenue_tree(side*random.uniform(5.78,6.52),7+j*10+random.uniform(-2.7,2.7))
    for start in [1,37,73]:
     box(side*13.6,start+15,1.57,1,30,3.14,wall)
     box(side*11.9,start+15,.12,6,30,.24,grey)
     for i in range(11):
      y=start+i*3
      box(side*9.44,y,1.64,.54,.54,3.28,wall,.02)
      box(side*9.44,y,.46,.56,.56,.62,grey)
      if i%3==1:
       box(side*13.02,y,1.2,.16,1.36,2.34,green)
       box(side*12.91,y+.45,1.12,.14,.19,.058,metal)
       box(side*12.85,y,.3,.52,1.44,.12,curb)
      if i%4==0:box(side*8.94,y,6,.125,.125,12,metal)
     for j in range(3):
      z=3.2+3*j
      box(side*11.8,start+15,z+1.5,4.68,30,3,wall)
      box(side*11.7,start+15,z,5.38,30,.24,wall,.02)
      for i in range(10):
       y=start+1.5+3*i
       box(side*9.42,y,z+1.54,.13,2.22,1.66,metal)
       for k in [-1,0,1]:box(side*9.34,y+.698*k,z+1.54,.07,.656,1.53,random.choice(glass))
       box(side*9.28,y,z+2.43,.63,2.42,.106,wall,.015)
       box(side*9.32,y,z+.667,.32,2.31,.096,curb)
       if random.random()<.39:
        box(side*9.15,y,z+.42,.55,1,.58,ivory,.02)
        for k in range(6):box(side*8.86,y,z+.26+k*.066,.035,.78,.03,metal)
 photo.plants(scene,s)
 # Instance side architecture down the hall without duplicating mesh storage.
 if scene not in ('indoor','outdoor','reference100'):
  step=108 if scene=='urban' else 78 if scene=='atrium' else 84
  b.context.view_layer.update()
  module=b.data.collections.new('side architecture')
  for obj in list(s.collection.objects):
   if obj.type!='MESH' or obj.name.startswith('Plane') or obj.location.y>100:continue
   if obj.dimensions.y>170 or (scene=='rainforest' and obj.location.x>6 and 54<obj.location.y<75 and obj.location.z>12):continue
   module.objects.link(obj)
  for index in range(1,4 if step>80 else 5):
   inst=b.data.objects.new('section',None);inst.instance_type='COLLECTION';inst.instance_collection=module
   inst.location.y=index*step;s.collection.objects.link(inst)
 s.render.image_settings.file_format='JPEG';s.render.image_settings.quality=98
 daylight.setup(s,scene,period,box,mat,light)
 s.cycles.samples=6 if res<1000 else 32
 s.cycles.use_adaptive_sampling=True;s.cycles.adaptive_threshold=.023;s.cycles.adaptive_min_samples=8 if res>=1000 else 3
 s.cycles.denoising_use_gpu=True
 s.render.image_settings.quality=94
 s.render.filepath=str(root/'build'/('v12-'+scene+'-'+period+'-'+str(res)+'.jpg'))
 b.ops.render.render(write_still=True);print('RESULT',scene,res)
