"""Original exhibition environments. Called by render_uhd.py inside Blender."""
import bpy
from math import sin,cos,pi
from mathutils import Vector
import random

def build(scene,s,view,box,mat,grain,light,backdrop,res):
 R=random.uniform
 choose=random.choice
 s.cycles.samples=5 if res<1000 else 24
 s.cycles.use_denoising=True
 s.cycles.denoising_use_gpu=True
 s.cycles.max_bounces=6
 s.world.use_nodes=True
 world=s.world.node_tree
 bg=world.nodes.get('Background')
 from pathlib import Path
 sky=world.nodes.new("ShaderNodeTexEnvironment")
 sky.image=bpy.data.images.load(str(Path(__file__).parent/"build/belfast_open_field.jpg"))
 mapping=world.nodes.new('ShaderNodeMapping')
 mapping.inputs['Rotation'].default_value=(.24,0,2.91)
 world.links.new(world.nodes.new('ShaderNodeTexCoord').outputs['Generated'],mapping.inputs[0])
 world.links.new(mapping.outputs[0],sky.inputs[0])
 world.links.new(sky.outputs[0],bg.inputs[0])
 bg.inputs[1].default_value=2.35
 bpy.ops.object.light_add(type='SUN',rotation=(.52,-.63,.12))
 sun=bpy.context.object.data;sun.energy=2.3;sun.angle=.065;sun.color=(1,.92,.78)
 s.view_settings.exposure=.2 if scene=="civic" else -.24
 horizon={'waterfront':.49,'coastal':.51,'civic':.57,'heritage':.55,'courtyard':.59,'garden':.54,'rainforest':.6}[scene]
 view(1.58,32.15,horizon)
 stone=mat((1.25,1.19,1.06),.36,'concrete_wall_004',5)
 pale=mat((2.47,2.4,2.25),.6,'grey_plaster',5)
 coal=mat((.034,.041,.044),.35)
 zinc=mat((.25,.28,.29),.24)
 brass=mat((.49,.29,.11),.24)
 wood=mat((.78,.39,.16),.48,'grey_plaster',2)
 # Timber fibres run along planks, with independent board tones and dull weathered streaks.
 def timber(tint):
  m=mat(tint,.54)
  n=m.node_tree.nodes;link=m.node_tree.links.new
  scale=n.new('ShaderNodeVectorMath');scale.operation='MULTIPLY';scale.inputs[1].default_value=(49,1.8,39)
  link(n.new('ShaderNodeTexCoord').outputs['Object'],scale.inputs[0])
  noise=n.new('ShaderNodeTexNoise');noise.inputs['Detail'].default_value=5
  link(scale.outputs[0],noise.inputs[0])
  ramp=n.new('ShaderNodeValToRGB')
  for el,pos,mul in zip(ramp.color_ramp.elements,(.24,.72),(.36,1.34)):
   el.position=pos;el.color=tuple(v*mul for v in tint)+(1,)
  link(noise.outputs[0],ramp.inputs[0]);link(ramp.outputs[0],n.get('Principled BSDF').inputs['Base Color'])
  grain(m,18,.09)
  return m
 warm=mat((1,.48,.16),emit=5)
 leaf=mat((.53,1.1,.37),.9,'leafy_grass',4)
 for metal,metallic in ((brass,.78),(zinc,.69),(coal,.25)):
  metal.node_tree.nodes.get("Principled BSDF").inputs["Metallic"].default_value=metallic
 grain(stone,39,.12)
 grain(wood,26,.095)
 sides=(-1,1)
 def beam(a,b,width,material,depth=0):
  a,b=Vector(a),Vector(b);v=b-a
  obj=box(*((a+b)*.5),width,depth or width,v.length,material)
  obj.rotation_euler=v.to_track_quat('Z','Y').to_euler()
 def deck(radius,finish,step=2):
  box(0,163,-.12,radius*2,345,.24,finish)
  # Flush drains at the paving edge, recessed grates and small fasteners.
  edge={"heritage":5.54,"courtyard":5.24,"civic":6.46,"garden":5.52,"rainforest":5.41,"waterfront":5.32,"coastal":5.48}[scene]
  for side in (-1,1):
   x=side*edge
   box(x,40,.001,.105,88,.002,zinc)
   for y in range(3,83,4):
    box(x,y,.003,.132,.474,.004,coal)
    for j in range(12):box(x,y-.212+j*.038,.006,.119,.012,.004,zinc)
  for i in range(1,int(84/step)):box(0,i*step,.0005,radius*2,.009,.001,coal)
  for i in range(1,int(radius/step)+1):
   for side in sides:box(side*i*step,38,.0005,.009,90,.001,coal)
 def railing(x,y1,y2):
  for z in [.18,.44,.69,.93,1.13]:box(x,(y1+y2)/2,z,.082 if z>1 else .024,y2-y1,.062 if z>1 else .025,zinc)
  for i in range(y1,y2,2):
   box(x,i,.57,.078,.095,1.14,coal,.004)
   box(x,i,.042,.21,.21,.084,zinc,.008)
   for a in (-.074,.074):
    for c in (-.074,.074):box(x+a,i+c,.091,.027,.027,.014,coal)
   for z in [.18,.44,.69,.93]:box(x,i,z,.098,.117,.059,zinc,.005)
 def sea():
  water=mat((.018,.128,.149),.14)
  grain(water,1.6,1.65)
  box(0,340,-1.55,2100,1800,.16,water)
 def city():
  windows=[mat((v*.68,v*.91,v*1.16),.18) for v in [.08,.13,.2,.29,.38]]
  for i in range(38):
   x=i*16-288;y=R(389,500);h=R(23,103)*(.55+.55*abs(sin(i*.16)))
   w=R(11,21);m=choose(windows)
   box(x,y,h/2,w,17,h,m)
   box(x,y,h+1,w*.66,11,2,choose(windows))
   edge=choose([zinc,coal,stone])
   for z in range(2,int(h),3):box(x,y-8.57,z,w,.19,.19,edge)
   for k in range(9):box(x+(k-4)*w/9,y-8.54,h/2,.14,.16,h,edge)
   for j in range(2,int(h)-2,3):
    if R(0,1)<.32:box(x,y-8.63,j+.26,w,.32,.48,edge)
    for col in random.sample(range(8),3):
     box(x+(col-3.5)*w/9,y-8.64,j+1.42,w/9-.14,.08,2.38,choose(windows))
   for j in range(4):
    d=R(.55,3.3);box(x+R(-.32,.32)*w,y-3,h+2+d/2,1.52,2,d,zinc)
   if i%4==1:
    for side in sides:box(x+side*w*.48,y-8.67,h*.49,.36,.56,h*.98,pale)
   if i%3==0:box(x,y,h+4,.21,.21,8,zinc)
 if scene=='waterfront':
  sea();city()
  for i in range(74):
   x=i*7-258;y=R(356,380);h=R(3,12)
   box(x,y,h/2-1,8,12,h+2,choose([zinc,stone,pale]))
   for j in range(1,int(h),2):box(x,y-6.1,j,7.3,.24,1.09,coal)
  box(0,345,-.5,600,3,3,stone)
  deck(6,stone,1.45)
  for side in sides:
   railing(side*5.84,-2,86)
   for y in range(7,84,9):
    x=side*5.56
    box(x,y,.58,.21,.21,1.16,coal,.03)
    box(x,y,1.02,.22,.22,.12,warm)
    if side==1:
     beam((x,y,0),(x+.44,y,4.8),.117,zinc)
     beam((x+.44,y,4.8),(x-.88,y,4.92),.1,coal,.38)
   for x in [4.68,4.8,5.26]:box(side*x,40,.003,.042,90,.004,brass)
  for i in range(8):
   x=R(-120,120);y=R(350,380)
   box(x,y,-.86,9,3,1.4,coal);box(x,y,.35,5,2.4,1.1,pale)
 elif scene=='coastal':
  s.view_settings.exposure=.42;sea();deck(6.2,wood,3)
  boards=[timber((v,v*.59,v*.34)) for v in (.24,.31,.28,.35,.39,.42)]
  for i in range(-32,33):
   for y in range(0,86,6):
    cy=y+(i%3)*2
    box(i*.19,cy,.004,.185,5.992,.008,choose(boards),.002)
    if y<28:
     for dx in (-.054,.054):box(i*.19+dx,cy+2.95,.009,.012,.012,.003,zinc)
  for i in range(45):
   x=R(-310,310);h=R(1,9);box(x,445,h/2,22,17,h,stone)
  for side in sides:
   railing(side*6,-2,84)
   for y in range(3,86,7):
    x=side*5.58
    box(x,y,2.1,.34,.34,4.2,wood,.012)
    box(x,y,.29,.44,.44,.58,stone)
    for z in (.68,2.99,3.84):
     box(x,y,z,.36,.36,.088,zinc)
     box(x-side*.19,y,z,.043,.05,.045,coal)
    beam((x,y,2.95),(side*4.05,y,4.25),.17,wood)
    beam((x,y,4.09),(0,y,6.38),.23,wood)
    box(x/2,y,5.465,6.1,7.02,.17,wood).rotation_euler.y=side*.389
    for i in range(7):box(side*i*.84,y,6.34-i*.345,.095,7,.122,coal)
    box(0,y,4.15,11.4,.195,.21,wood)
    light((0,y,3.86),(0,y,0),175,2.2);box(0,y,3.9,1.15,.23,.09,warm)
  for i in range(27):
   x=R(-245,245);y=R(345,510)
   box(x,y,-.35,27,4,2.4,coal);box(x-9,y,2,4,3,3,pale)
   box(x-9,y-1.59,2.4,3.9,.1,.61,coal)
   box(x-9,y,4.69,.17,.16,2.76,pale)
   for dx in (2,9):
    beam((x+dx,y,1),(x+dx-3,y,5),.26,zinc)
    beam((x+dx-3,y,5),(x+dx+1,y,4),.17,zinc)
   for j in range(4):box(x+j*4-4,y,1.64,3.89,3,1.8,choose([wood,zinc,stone]))
 elif scene=='civic':
  light((0,6,8),(0,9,0),1150,6);deck(17,stone,2.7);backdrop(340,99,14)
  for side in sides:
   box(side*13,36,6,1,87,12,pale)
   for y in range(1,82,6):
    x=side*7.9
    for z in (1.21,2.78,4.35,5.92,7.49):box(x,y,z,.89,.89,.023,zinc)
    for z in (.08,.38):box(x,y,z,1.236,1.236,.032,stone)
    if y%12==1:
     box(x-side*.49,y,2.82,.16,.36,.82,coal,.016)
     box(x-side*.58,y,2.82,.04,.25,.56,warm)
    box(x-side*.69,y,8.13,.065,5.97,.07,zinc)
    for z,r,h in [(.27,1.22,.54),(.6,1,.18),(4.24,.84,7.16),(7.86,1.06,.24),(8.12,1.34,.29)]:
     box(x,y,z,r,r,h,pale,.03)
    for i in range(-3,4):box(x-side*.413,y+i*.106,4.28,.042,.046,6.83,stone,.015)
    box(side*12.41,y,3.42,.23,3.92,6.84,coal)
    for i in range(-3,4):box(side*12.25,y+i*.52,3.4,.17,.06,6.8,brass)
    box(0,y,9.83,16,.18,.31,brass)
    beam((x,y,8.6),(0,y+3,9.94),.14,brass)
    beam((x,y,8.6),(0,y-3,9.94),.14,brass)
    box(side*7.9,y,8.59,1.7,6,.73,pale)
    box(side*10.6,y,8.89,5,6,.41,stone)
   for x in [5,5.22,5.91]:box(side*x,37,.003,.066,90,.005,coal)
  for j in range(-23,24):box(j*.33,37,10,.087,90,.19,brass)

 elif scene=='heritage':
  deck(13,stone,.86);backdrop(340,166,25)
  paints=[mat(c,.75,'grey_plaster',3) for c in [(1.45,.79,.55),(.66,1.28,1.25),(1.59,1.3,.67),(.76,.93,1.35)]]
  red=mat((.57,.019,.008),.29);jade=mat((.02,.132,.108),.38)
  for side in sides:
   for y in range(0,86,6):
    x=side*6.4;paint=choose(paints);trim=choose([jade,coal,wood])
    box(side*10,y,5,1,6,10,paint)
    box(x+side*.31,y+.34,2,.083,.084,4,zinc)
    for z in (.58,2.8,3.43):box(x+side*.31,y+.34,z,.112,.101,.046,coal)
    box(side*5.06,y,3.77,.13,6,.12,zinc)
    beam((x,y,2.96),(side*5.37,y,3.77),.087,trim)
    box(x,y,2,.49,.49,4,pale,.03)
    box(x,y,.49,.57,.57,.98,trim,.02)
    for z,w,h in [(1,.63,.08),(3.6,.68,.32),(4,.81,.54),(7.7,.94,.25),(8,1.14,.18)]:
     box(x,y,z,w,6 if z>=4 else w,h,pale,.015)
    box(x,y,5.98,.59,6,3.68,paint)
    box(side*7.72,y,4.01,3.63,6,.31,pale)
    box(side*5.67,y,3.92,1.23,6,.12,wood).rotation_euler.y=-side*.32
    for j in range(32):box(side*5.67,y-3+j*.19,3.99,1.31,.09,.109,wood,.026).rotation_euler.y=-side*.32
    box(side*9.43,y,1.67,.24,4.7,3.34,trim)
    for j in range(13):box(side*9.26,y+(j-6)*.34,1.67,.08,.044,3.34,wood)
    for j in [-1,0,1]:
     t=y+j*1.66
     box(side*6.05,t,5.93,.18,1.43,2.87,pale)
     box(side*5.94,t,5.91,.11,1.19,2.59,trim)
     angle=R(.16,1.08)
     for k in range(16):box(side*5.86,t,5.01+k*.125,.083,1.11,.081,trim).rotation_euler.y=angle
     box(side*5.81,t,5.93,.09,.06,2.54,trim)
    for t in ([y] if (y//6+side)%3==0 else [y-1.48,y+1.48]):
     box(side*5.32,t,3.63,.92,.067,.07,wood)
     for z in (2.84,3.04,3.23):box(side*5.32,t,z,.492,.492,.018,brass,.008)
     box(side*5.32,t,3.23,.033,.033,1.48,brass)
     box(side*5.32,t,3.05,.48,.48,.58,red,.21)
     for z in [2.76,3.34]:box(side*5.32,t,z,.22,.22,.06,brass)
    box(side*5.72,y,.074,1.99,6,.15,pale)
    for i in range(10):
     tile=box(side*4.13,y-3+i*.6,.003,.37,.37,.003,trim);tile.rotation_euler.z=.785
     box(side*4.13,y-3+i*.6,.005,.19,.19,.003,pale)
   for x in [3.78,4.48]:box(side*x,39,.003,.048,93,.003,coal)
 elif scene=='courtyard':
  s.view_settings.exposure=.37;deck(18,stone,2);backdrop(340,158,24)
  blue=mat((.071,.138,.164),.16)
  for side in sides:
   for y in range(0,84,14):
    x=side*(12+R(-1,1))
    for i in range(12):
     z=i*3.1;dx=x+(i//4%2)*side*3
     box(dx+side*2,y,z+1.5,4.4,13.92,3.1,blue)
     box(dx+side*.92,y,z,5.36,14,.44,pale)
     for j in range(8):
      t=y-6.125+j*1.75
      box(dx-side*.25,t,z+1.52,.17,.11,3,pale if j%3==0 else coal)
      if random.random()<.42:box(dx-side*.31,t+.68,z+1.49,.08,1.23,2.85,choose([stone,zinc,pale]))
     for h in [.44,.73,1.1]:box(dx-side*1.63,y,z+h,.065,14,.066,coal)
     for j in range(15):box(dx-side*1.61,y+j-7,z+.58,.045,.045,1.08,coal)
     if i%4==0:box(dx-side*1.64,y,z+.32,.56,14,.86,pale)
   for y in range(2,82,6):
    box(side*7.28,y,.34,2.35,5.94,.68,pale,.025)
    box(side*5.61,y,.55,.16,.16,1.1,coal)
    box(side*5.61,y,1.01,.17,.17,.11,warm)
  for y,z in [(27,12),(68,7)]:
   for i in range(4):
    box(0,y,z+i*3,29,8,.39,pale)
    if i==0:
     for x in range(-12,13,3):box(x,y,z-.26,.18,8,.22,stone)
     for t in (-3.4,-2.9,2.7):box(0,y+t,z-.31,26,.097,.123,zinc)
    for j in range(-11,11):
     if R(0,1)<.64:
      drop=R(.34,1.87)
      box((j+.5)*1.26,y-3.37,z+2.8+i*3-drop*.5,1.1,.06,drop,choose([stone,zinc,pale]))
    box(0,y,z+1.54+i*3,29,6.6,3,blue)
    for j in range(-11,12):box(j*1.26,y-3.45,z+1.54+i*3,.16,.48,3,pale)
    box(0,y-3.9,z+.53+i*3,29,.26,.87,pale)

 elif scene in ('garden','rainforest'):
  falls=scene=='rainforest'
  deck(21,mat((1.47,1.41,1.28),.23,'grey_plaster',6),1.28 if falls else 2.2)
  backdrop(340,213,34)
  arch=zinc if falls else pale
  for side in sides:
   for k in range(3):
    box(side*(7.8+4*k),40,.44+k*1.27,4.01,91,.88+2.54*k,wood if falls else pale)
    box(side*(5.8+4*k),40,.79+k*2.54,.13,91,.091,warm)
   for i in range(24):
    def arc(t,y):
     a=t*pi/48
     return (side*17*cos(a),y,3+sin(a)*(22 if falls else 12))
    x,y,z=arc(i,39)
    box(x,y,z,.089,94,.105,arch)
    for j in range(-1,87,4):
     if falls and j>=53 and j<75 and i<16 and side==1:continue
     beam(arc(i,j),arc(i+1,j),.21 if j%12==3 else .097,arch)
     if falls:beam(arc(i,j),arc(i+1,j+4),.064,arch)
  if falls:
   waterfallStart=len(s.collection.objects)
   water=mat((.062,.37,.38),.17);grain(water,3,.72)
   box(0,65,.32,13,12,.64,water)
   box(0,59,.26,13,.24,.52,zinc)
   for i in range(72):
    def ring(t,r,z):return (r*sin(t*pi/36),65+r*cos(t*pi/36),z)
    for r,z in [(8.3,24.6),(7.3,23.6),(6.3,22.6),(4.7,21.1)]:
     beam(ring(i,r,z),ring(i+1,r,z),.21,zinc)
     beam(ring(i,8.3,24.6),ring(i,4.7,21.1),.09,zinc)
   mist=[mat((v*.75,v*.91,v),.29,emit=.15) for v in [.24,.49,.72,1,1.5]]
   for i in range(530):
    a=R(0,pi*2);speed=R(.62,1.03);m=choose(mist)
    for j in range(5):
     def spray(n):
      r=4.7*speed*(1-.33*(n/5)**.54)
      return (r*cos(a),65+r*sin(a),21.24-n*4.14)
     beam(spray(j),spray(j+1),R(.009,.069),m)
   for i in range(650):
    a=R(0,2*pi);r=R(2.1,4.3);h=R(.68,1.82)
    beam((r*cos(a),65+r*sin(a),h),((r+.045)*cos(a),65+(r+.045)*sin(a),h-.12),.021,choose(mist))
   light((0,58,18),(0,65,9),3300,7)
   for ob in list(s.collection.objects)[waterfallStart:]:ob.location.x+=11.9
 if scene in ('garden','rainforest','courtyard'):
  verts=[];faces=[];ids=[]
  colors=[(.019,.061,.008),(.043,.14,.018),(.093,.22,.024),(.24,.39,.047),(.034,.15,.066),(.68,.041,.144),(.93,.37,.041),(.75,.49,.75)]
  for side in sides:
   for k in range(1 if scene=='courtyard' else 3):
    for plant in range(135 if k==0 else 90):
     y=R(1,85);x=side*(R(6.45,7.8)+k*4);z=.67 if scene=='courtyard' else .85+k*2.54
     height=R(.45,1.57)*(1+1.54*k)
     if scene=='garden' and k==0:height*=.6+.32*sin(y*.47)
     if k==0 and plant%11==0:
      beam((x,y,z),(x,y,z+3.7),.17,wood);z+=3.69;height=2.9
     tint=random.randrange(4)
     for i in range(24):
      a=R(0,2*pi);l=height*R(.42,1.24);w=l*R(.045,.151);lift=R(.11,.94)
      tone=choose([tint,tint+1,1])
      if scene=='garden' and i<6 and k==0 and height<2:
       tone=5+plant//9%3;lift=1.21;w*=1.32;l*=.82
      for j in range(7):
       t=j/6;r=l*t*(1.21-lift*.6);half=w*sin(t*pi)**.76
       if tone>=5:half*=.38+t
       for h in [-1,0,1]:verts.append((x+cos(a)*r+h*half*sin(a),y+sin(a)*r-h*half*cos(a),z+l*(lift*t+.41*sin(t*pi))-.21*half*abs(h)))
       if j:
        n=len(verts)-6
        for b in [n,n+1]:faces.append((b,b+1,b+4,b+3));ids.append(tone)
  mesh=bpy.data.meshes.new('foliage');mesh.from_pydata(verts,[],faces)
  for color in colors:
   m=mat(color,.45);n=m.node_tree.nodes;link=m.node_tree.links.new
   leaf=n.get('Principled BSDF');mix=n.new('ShaderNodeMixShader');mix.inputs[0].default_value=.21
   trans=n.new('ShaderNodeBsdfTranslucent');trans.inputs[0].default_value=tuple(v*1.6 for v in color)+(1,)
   link(leaf.outputs[0],mix.inputs[1]);link(trans.outputs[0],mix.inputs[2]);link(mix.outputs[0],n.get('Material Output').inputs[0])
   mesh.materials.append(m)
  for poly in mesh.polygons:poly.use_smooth=True
  mesh.polygons.foreach_set('material_index',ids)
  s.collection.objects.link(bpy.data.objects.new('planting',mesh))
