"""Offline lighting rigs, in metres. No per-frame shaders required on the projector."""
import bpy as b
from mathutils import Vector
import math

def setup(s,scene,period,box,mat,light):
 night=period=='night'
 dawn=period=='morning'
 hall=scene=='indoor'
 openair=scene in ('outdoor','waterfront','urban','courtyard')
 # Cool skylight and low directional sun are independent of practical lights.
 if not hall:
  world=s.world.node_tree
  bg=world.nodes.get('Background')
  if not bg.inputs[0].is_linked:
   from pathlib import Path
   env=world.nodes.new('ShaderNodeTexEnvironment')
   env.image=b.data.images.load(str(Path(__file__).parent/'build/belfast_open_field.jpg'))
   world.links.new(env.outputs[0],bg.inputs[0])
   bg.inputs[1].default_value=2.1
  tint=world.nodes.new('ShaderNodeMixRGB')
  tint.blend_type='MULTIPLY';tint.inputs[0].default_value=1
  tint.inputs[2].default_value=(.013,.033,.091,1) if night else ((.52,.45,.48,1) if dawn else (.88,.96,1,1))
  world.links.new(bg.inputs[0].links[0].from_socket,tint.inputs[1])
  world.links.new(tint.outputs[0],bg.inputs[0])
 for obj in list(s.objects):
  if obj.type!='LIGHT':continue
  lamp=obj.data
  if lamp.type=='SUN':
   direction=(.64,.74,-.25) if dawn else (-.76,.34,-.56) if night else (-.78,.49,-.94)
   obj.rotation_euler=Vector(direction).to_track_quat('-Z','Y').to_euler()
   lamp.color=(.31,.52,1) if night else (1,.51,.21) if dawn else (1,.94,.82)
   lamp.energy=.13 if night else 5.4 if dawn else 3.25
   lamp.angle=.034 if dawn else .06
  elif hall:
   side=abs(obj.location.x)>1
   lamp.energy*=((.27 if side else .042) if night else .58 if dawn else .8)
   lamp.color=((.34,.59,1) if side else (1,.64,.32)) if night else (1,.78,.55) if dawn else (.88,.94,1)
  else:
   lamp.energy*=.45 if night else .72 if dawn else .37
   lamp.color=(1,.58,.27)
 for m in list(b.data.materials):
  if not m.use_nodes:continue
  n=m.node_tree.nodes;p=n.get('Principled BSDF')
  if not p:continue
  strength=p.inputs['Emission Strength']
  if p.inputs['Emission Color'].is_linked:
   strength.default_value=.036 if night else .55 if dawn else .88
  elif abs(strength.default_value-2.6)<.01:
   strength.default_value=.032 if night else 1 if dawn else 2.35
  elif scene=='atrium' and strength.default_value>=2:
   strength.default_value*=.89 if night else .32 if dawn else .105
  elif strength.default_value>2:
   strength.default_value*=.8 if night else .64 if dawn else .29
  # Spatially varying roughness breaks up the uniform plastic highlights.
  rough=p.inputs['Roughness']
  if not rough.is_linked and .2<rough.default_value<.8:
   t=n.new('ShaderNodeTexNoise');t.inputs['Scale'].default_value=3.5;t.inputs['Detail'].default_value=4
   v=n.new('ShaderNodeTexCoord')
   remap=n.new('ShaderNodeMapRange')
   remap.inputs[3].default_value=max(.06,rough.default_value-.2)
   remap.inputs[4].default_value=rough.default_value+.2
   link=m.node_tree.links.new;link(v.outputs['Object'],t.inputs[0]);link(t.outputs[0],remap.inputs[0]);link(remap.outputs[0],rough)
 # Practical light sources are tied to architecture. Keep the central floor clear.
 led=mat((1,.61,.29),emit=8 if night else 3 if dawn else .1)
 steel=mat((.045,.054,.06),.29)
 if scene=='outdoor':
  for sign in (-1,1):
   for y in (18,54,94,146,196,248,296):
    x=sign*11.1
    box(x,y,3.5,.135,.135,7,steel)
    for k in (-1,1):
     box(x,y+k*.32,7,.42,.6,.19,steel)
     box(x,y+k*.32,6.89,.38,.54,.035,led)
    if night:light((x,y,6.82),(0,y+5,0),2400,2.5)
 elif scene in ('urban','civic','heritage','courtyard','waterfront','garden','rainforest'):
  x,z,step={'urban':(5.94,4.6,14),'civic':(7.29,5,12),'heritage':(6.05,3.42,6),
            'courtyard':(5.61,1.1,7),'waterfront':(5.56,1.12,9)}.get(scene,(5.68,.82,9))
  for side in (-1,1):
   if scene in ('rainforest','garden') and night:
    for y in range(9,81,11):
     light((side*5.86,y,1.08),(side*7.8,y,3.4),95,1.5).data.color=(.85,1,.69)
   for y in range(7 if scene=='waterfront' else 6,100,step):
    if scene=='urban':
     box(side*x,y,z/2,.11,.11,z,steel)
     box(side*(x-.44),y,z,1.01,.25,.13,steel)
     box(side*(x-.55),y,z-.08,.68,.21,.03,led)
    if scene in ('civic','heritage'):
     box(side*x,y,z,.26,.31,.55,led)
     for dz in (-.31,.31):box(side*x,y,z+dz,.38,.38,.08,steel)
    if night or dawn:
     fixture=light((side*(x-.55),y,z-.12),(side*(x-2),y,0),(330 if z>2 else 32)*(1 if night else .35),1.15)
     fixture.data.color=(1,.54,.23)
 # Occupied rooms, not a single emissive facade. Separate seed preserves daytime geometry.
 if night and scene in ('waterfront','courtyard','urban'):
  import random
  rng=random.Random(872)
  panes=[mat(rgb, .31, emit=power) for rgb,power in [
   ((1,.66,.32),.62),((1,.76,.53),.31),((.55,.76,1),.39),((.81,.91,1),.87),((1,.52,.18),1.14)]]
  if scene=='waterfront':
   for tower in list(s.objects):
    if tower.type!='MESH' or tower.location.y<389:continue
    w,d,h=tower.dimensions
    if abs(d-17)>.01 or h<10:continue
    x,y,_=tower.location
    for floor in range(2,int(h)-2,3):
     occupied=rng.choice((.09,.22,.38,.49,.76))
     pane=rng.choice(panes)
     for col in range(8):
      if rng.random()<occupied:
       box(x+(col-3.5)*w/9,y-8.695,floor+1.48,w/9-.34,.04,rng.uniform(1.05,1.72),pane)
   for y in range(7,88,9):
    box(4.77,y,4.855,.78,.28,.05,led)
    light((4.77,y,4.78),(2.1,y+1,0),118,1.3).data.color=(.72,.83,1)
  elif scene=='urban':
   rooms={}
   for pane in s.objects:
    if pane.type!='MESH' or abs(abs(pane.location.x)-9.34)>.005:continue
    key=(round(pane.location.x),int(pane.location.y/3),round(pane.location.z))
    if key not in rooms:rooms[key]=rng.choice(panes) if rng.random()<.36 else None
    if rooms[key] and abs(pane.dimensions.z-1.53)<.01:pane.data.materials[0]=rooms[key]
  else:
   for y,z in [(27,12),(68,7)]:
    for i in range(4):
     for j in range(-11,11):
      if rng.random()<.32:box((j+.5)*1.26,y-3.33,z+1.53+i*3,1.07,.04,2.26,rng.choice(panes))
   for pane in s.objects:
    if pane.type!='MESH' or abs(pane.location.x)<9:continue
    if abs(pane.dimensions.z-2.85)<.005 and rng.random()<.3:pane.data.materials[0]=rng.choice(panes)
 # Distance-dependent aerial perspective, using actual camera-space depth.
 if not hall:
  s.view_layers[0].use_pass_mist=True
  mist=s.world.mist_settings;mist.start=4;mist.depth=490 if openair else 920;mist.falloff='LINEAR'
  tree=b.data.node_groups.new('Atmosphere','CompositorNodeTree');s.compositing_node_group=tree
  tree.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
  render=tree.nodes.new('CompositorNodeRLayers');out=tree.nodes.new('NodeGroupOutput')
  mix=tree.nodes.new('ShaderNodeMix');mix.data_type='RGBA'
  mix.inputs[7].default_value=(.018,.033,.071,1) if night else (.87,.59,.36,1) if dawn else (.65,.76,.84,1)
  factor=tree.nodes.new('ShaderNodeMath');factor.operation='MULTIPLY'
  factor.inputs[1].default_value=.27 if dawn else .24 if night else .105
  link=tree.links.new;link(render.outputs['Mist'],factor.inputs[0]);link(factor.outputs[0],mix.inputs[0])
  link(render.outputs['Image'],mix.inputs[6]);link(mix.outputs[2],out.inputs[0])
