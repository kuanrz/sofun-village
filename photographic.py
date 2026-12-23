"""Offline scene dressing. No models or extra textures are loaded by SPECTRE."""
from pathlib import Path
import math, random
import bpy
root=Path(__file__).resolve().parent
maps=root/'build'/'textures'

def floor(mat,tex,meters,tint,roughness):
    m=mat(tint,roughness,tex,meters)
    nodes=m.node_tree.nodes
    wire=m.node_tree.links.new
    # These horizontal slabs are constructed without UVs. The scan's +Z
    # direction is the slab normal, even on the rotated timber boards.
    next(n for n in nodes if n.type=="NORMAL_MAP").space='OBJECT'
    next(n for n in nodes if n.type=="NORMAL_MAP").inputs[0].default_value=.64
    bsdf=nodes.get('Principled BSDF')
    rough=nodes.new('ShaderNodeTexImage')
    rough.image=bpy.data.images.load(str(maps/(tex+'-rough.jpg')),check_existing=True)
    rough.image.colorspace_settings.name='Non-Color'
    uv=next(n for n in nodes if n.type=='VECT_MATH')
    wire(uv.outputs[0],rough.inputs[0])
    if tex=='weathered_brown_planks':
        offset=nodes.new('ShaderNodeVectorMath');offset.operation='ADD'
        wire(uv.outputs[0],offset.inputs[0])
        wire(nodes.new('ShaderNodeObjectInfo').outputs['Random'],offset.inputs[1])
        for image in [n for n in nodes if n.type=='TEX_IMAGE']:
            wire(offset.outputs[0],image.inputs[0])
    remap=nodes.new('ShaderNodeMapRange')
    remap.inputs[3].default_value=max(.075,roughness-.25)
    remap.inputs[4].default_value=min(.96,roughness+.19)
    wire(rough.outputs[0],remap.inputs[0]);wire(remap.outputs[0],bsdf.inputs['Roughness'])
    # Low frequency staining independent of tile repeats.
    cloud=nodes.new('ShaderNodeTexNoise')
    cloud.inputs['Scale'].default_value=.29
    cloud.inputs['Detail'].default_value=6
    wire(nodes.new('ShaderNodeTexCoord').outputs['Object'],cloud.inputs[0])
    stain=nodes.new('ShaderNodeMixRGB')
    stain.inputs[1].default_value=(.41,.44,.43,1)
    stain.inputs[2].default_value=(1.27,1.22,1.16,1)
    wire(cloud.outputs[0],stain.inputs[0])
    multiply=nodes.new('ShaderNodeMixRGB');multiply.blend_type='MULTIPLY';multiply.inputs[0].default_value=1
    base=bsdf.inputs['Base Color']
    wire(base.links[0].from_socket,multiply.inputs[1]);wire(stain.outputs[0],multiply.inputs[2]);wire(multiply.outputs[0],base)
    return m

def background(file,y,width,waterline,period,energy=1):
    # The lower part continues below the ground, preserving the photograph's aspect.
    pic=bpy.data.images.load(str(root/file),check_existing=True)
    height=width*pic.size[1]/pic.size[0]
    bpy.ops.mesh.primitive_plane_add(size=2,location=(0,y,1.58+height*(waterline-.5)),rotation=(math.pi/2,0,0))
    plane=bpy.context.object;plane.scale=(width/2,height/2,1)
    plane.visible_shadow=False
    plane.visible_diffuse=False
    plane.visible_transmission=True
    m=bpy.data.materials.new('photographic horizon');m.use_nodes=True
    nodes=m.node_tree.nodes;wire=m.node_tree.links.new
    tex=nodes.new('ShaderNodeTexImage');tex.image=pic
    color=nodes.new('ShaderNodeMixRGB');color.blend_type='MULTIPLY';color.inputs[0].default_value=1
    color.inputs[2].default_value=(1,.69,.44,1) if period=='morning' else (.35,.53,1,1) if period=='night' and 'bay0' not in file else (1,1,1,1)
    wire(tex.outputs[0],color.inputs[1])
    emit=nodes.new('ShaderNodeEmission')
    emit.inputs[1].default_value=energy*(.065 if period=='night' and 'bay0' not in file else 1)
    wire(color.outputs[0],emit.inputs[0]);wire(emit.outputs[0],nodes.get('Material Output').inputs[0])
    if file.endswith('singapore.jpg') and width==104:
        axis=nodes.new('ShaderNodeSeparateXYZ')
        wire(nodes.new('ShaderNodeTexCoord').outputs['UV'],axis.inputs[0])
        fade=nodes.new('ShaderNodeMapRange')
        fade.inputs[1].default_value=.77
        fade.inputs[2].default_value=.988
        wire(axis.outputs[1],fade.inputs[0])
        mix=nodes.new('ShaderNodeMixShader')
        wire(fade.outputs[0],mix.inputs[0])
        wire(emit.outputs[0],mix.inputs[1])
        wire(nodes.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[2])
        wire(mix.outputs[0],nodes.get('Material Output').inputs[0])
    plane.data.materials.append(m)

def plants(scene,s):
    rng=random.Random(541)
    grass=scene=='outdoor'
    if not grass and scene not in ('urban','courtyard','garden','rainforest','heritage','atrium'):return
    types=['grass_medium_02'] if grass else ['fern_02','calathea_orbifolia_01']
    variants=[]
    for name in types:
        bpy.ops.object.select_all(action='DESELECT')
        bpy.ops.import_scene.gltf(filepath=str(maps/(name+'.gltf')),import_pack_images=False)
        sources=list(bpy.context.selected_objects)
        batch=[]
        for obj in sources:
            if obj.type=='MESH':
                assert obj.dimensions.z>.001
                batch.append((obj.data,obj.dimensions.z))
            bpy.data.objects.remove(obj,do_unlink=True)
        assert batch
        variants.append(batch)
    def sprig(x,y,z,h,kind=0):
        mesh,original=rng.choice(variants[kind])
        obj=bpy.data.objects.new('specimen',mesh)
        obj.location=(x,y,z);obj.scale=(h/original,)*3
        obj.rotation_euler.z=rng.uniform(0,math.tau)
        s.collection.objects.link(obj)
    for side in (-1,1):
        if grass:
            for i in range(1450):
                y=rng.uniform(12,90)
                sprig(side*rng.uniform(10.4,11.75),y,-.007,rng.uniform(.045,.23))
            continue
        if scene in ('heritage','atrium'):
            for y in range(9,76,12):
                if rng.random()<.28:continue
                x=side*(7.95 if scene=='heritage' else 11.9)
                bpy.ops.mesh.primitive_cone_add(vertices=24,radius1=.28,radius2=.42,depth=.69,location=(x,y,.345))
                pot=bpy.context.object
                pot.data.materials.append(bpy.data.materials['surface'])
                for j in range(4):sprig(x+rng.uniform(-.16,.16),y,.65,rng.uniform(.44,1.56),j%2)
            continue
        for i in range(265):
            y=rng.uniform(2,84)
            edge=scene in ('garden','rainforest')
            x=side*rng.uniform(6.06 if edge else 6.43,7.61)
            z=.84 if edge else .67 if scene=='courtyard' else .114
            h=(.72+.28*math.sin(y*.65+side))*rng.uniform(.4,1.63 if edge else 1.09)
            sprig(x,y,z,h,int(math.sin(y*.49+side)>rng.uniform(-.65,.65)))
