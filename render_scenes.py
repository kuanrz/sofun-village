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
 b.ops.object.light_add(type=kind,location=pos);o=b.context.object;o.data.energy=power;o.data.color=(1,.92,.79);aim(o,target)
 if kind=='AREA':o.data.size=size
 else:o.data.angle=size
def number(x,y,z,label,sz,m):
 b.ops.object.text_add(location=(x,y,z),rotation=(math.pi/2,0,0));t=b.context.object.data;t.body=label;t.size=sz;t.align_x='CENTER';t.align_y='CENTER';t.materials.append(m)
def camera(pos,target,lens):
 b.ops.object.camera_add(location=pos);s.camera=b.context.object;s.camera.data.lens=lens;aim(s.camera,target)
for scene in args[1:]:
 b.ops.wm.read_factory_settings(use_empty=True);s=b.context.scene;random.seed(4)
 s.render.engine='CYCLES';s.cycles.samples=5 if res<1000 else 24;s.cycles.use_denoising=True;s.cycles.max_bounces=4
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
 if scene=='indoor':
  camera((0,0,1.37),(0,38,1.48),24)
  floor=mat((1.65,1.66,1.72),.24,'concrete_wall_004',5)
  box(0,29,-.1,19,70,.2,floor);box(0,29,5.6,19,70,.3,black)
  for y in [4,15,32]:
   box(0,y,.003,18,1.8,.006,green)
   for dy in [-.94,.94]:box(0,y+dy,.004,18,.045,.008,ivory)
  box(0,4.75,.007,18,.052,.005,mat((.62,.04,.022)))
  led=mat((1,.96,.85),emit=10)
  for side in [-1,1]:
   box(side*9.15,29,2.7,.3,70,5.5,white)
   box(side*8.99,29,.11,.025,70,.22,grey)
   for y in range(3,58,5):
    light((side*7.9,y,4.55),(side*8.9,y,1.4),370,1.1)
    box(side*7.9,y,4.68,.55,1.1,.08,led)
   for y in [16,34,51]:
    box(side*8.96,y,1.16,.09,1.35,2.32,metal)
    box(side*8.90,y+.4,1,.09,.23,.04,ivory)
    box(side*8.90,y,2.56,.08,.53,.19,green)
  for y in range(1,60,2):
   box(0,y,4.94,18,.18,1.03,black,.02).rotation_euler.x=.29
  for y in range(3,58,6):
   light((0,y,4.36),(0,y,0),260,3.8)
  box(0,59,2.4,18,.3,5,metal)
  for z in [.3,3.2,3.7]:box(0,58,z,18,1,.34,black)
  for i in range(9):
   x=(i-4)*1.95;number(x,57.48,3.18,str(i+1),.33,ivory)
   box(x,58.68,1.56,1.88,.02,2.36,grey)
  s.view_settings.exposure=-.65
 else:
  s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.44,.55,.73,1)
  b.ops.object.light_add(type='SUN',rotation=(.48,-.44,-.4));sun=b.context.object.data;sun.energy=1.65;sun.angle=.13
  if scene=='outdoor':
   camera((0,0,.72),(0,40,.29),33)
   s.view_settings.exposure=-.22
   grass=mat((1.1,1.46,.78),.85,'grass_ground',4)
   box(0,33,-.165,48,88,.31,grass)
   box(0,1,-.05,42,8,.1,mat((.84,.85,.87),.75,'asphalt_02',4))
   b.ops.mesh.primitive_plane_add(size=2,location=(0,76,12),rotation=(math.pi/2,0,0));o=b.context.object;o.scale=(48,16,1)
   m=mat((0,0,0),emit=.92);t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=b.data.images.load(str(root/'art/trees.png'));m.node_tree.links.new(t.outputs[0],m.node_tree.nodes.get("Principled BSDF").inputs['Emission Color']);o.data.materials.append(m)
   board=[mat((c,c*.91,c*.84),.88,'concrete_wall_004',6) for c in [.095,.12,.14,.108]]
   for side in [-1,1]:
    box(side*17,36,1,11,78,3,grass).rotation_euler.y=-side*.53
   for y in [15,39,57]:
    for j in range(15):
     box(0,y,2.76+j*.19,31,.45,.186,random.choice(board),.005)
    for x in [-12,12]:
     box(x,y,1.6,.52,.65,3.2,board[1])
    for j in range(6):
     x=(j-2.5)*3.45
     number(x,y-.232,3.55,str(j+1),1.56,ivory)
     for z in [3.40,3.78]:box(x,y-.237,z,1.2,.004,.018,black)
    number(0,y-.23,4.64,'I',.94,ivory)
    for j in range(85):box((j-42)*.36,y,2.45,.356,.47,.44,random.choice(board))
   box(0,68,.65,32,1,1.38,grey)
   for y in [10,26,46,63]:
    for i in range(-3,4):
     x=i*3.45;box(x,y,.08,1.5,.7,.16,board[2])
     box(x,y,.175,1.53,.77,.035,grass)
  else:
   camera((0,0,1.55),(1,21,2.2),25)
   box(0,10,-.12,60,36,.24,mat((1,1,1),.82,'asphalt_02',4))
   teal=mat((.21,.58,.58),.8,'grey_plaster')
   glass=[mat((c,c*1.35,c*1.53),.17) for c in [.028,.087,.14,.05]]
   for x in [-6,6]:
    box(x,11,.01,.1,25,.01,ivory)
   for x in range(-21,22,3):
    for j in range(4):
     y=19 if (x//3)%4!=2 else 18
     z=j*3.1
     box(x,y,z+1.5,2.999,3,3.1,white if j else teal)
     box(x,y-1.66,z+2.96,3,.58,.15,ivory,.015)
     box(x-1.36,y-1.58,z+1.5,.09,.13,3.1,grey)
     if j==0 and x%3==0 and x%9==0:
      box(x,y-1.51,1.16,1.48,.05,2.32,metal)
      for i in range(9):box(x,y-1.55,.15+i*.25,1.42,.05,.05,black)
      continue
     box(x,y-1.52,z+1.74,2.18,.14,1.48,metal)
     for i in range(4):
      for k in [0,1]:box(x+(i-1.5)*.53,y-1.599,z+1.73+(k-.5)*.69,.49,.03,.647,random.choice(glass))
     box(x,y-1.65,z+.98,2.34,.34,.1,ivory)
     if random.random()<.28:
      box(x+.57,y-1.74,z+.53,.88,.44,.61,ivory,.03)
      for h in range(9):box(x+.57,y-1.97,z+.32+h*.052,.74,.02,.024,metal)
   box(0,14.7,.07,44,2.6,.14,grey)
   for x in [-9,-5,5,9]:
    box(x,14.4,1.55,.52,.6,3.1,white)
    box(x,14.4,.44,.54,.62,.88,teal)
   box(0,15.45,3.11,33,3.65,.21,grey)
   box(-5,14.06,2.32,.77,.09,.52,green);number(-5,14,2.32,'218',.33,ivory)
 s.render.image_settings.file_format='JPEG';s.render.image_settings.quality=96;s.render.filepath=str(root/('build' if res<1000 else 'assets')/(scene+'.jpg'))
 b.ops.render.render(write_still=True);print('RESULT',scene,res)
