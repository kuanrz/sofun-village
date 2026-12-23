"""Check compiled room projections against Blender's world-to-camera transform."""
from pathlib import Path
import bpy
import csv
import math
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

root = Path(__file__).resolve().parent
scene = bpy.context.scene
scene.render.resolution_x, scene.render.resolution_y = 3840, 2160
scene.render.resolution_percentage = 100
bpy.ops.object.camera_add(rotation=(math.pi/2,0,0))
cam = bpy.context.object
cam.data.sensor_width = 36
cam.data.sensor_fit = 'HORIZONTAL'
cam.data.clip_end = 600
heights = {8:1.45, 9:1.58, 10:1.57, 17:1.64}
half = [8.4,8,4.6,5.8,5,5.1,4.2,5,5,6.8,5]
horizons = [.493,.5,.547,.589,.6,.49,.55,.54,.59,.57,.51]
worst = 0
rows = list(csv.reader((root/'build'/'camera.csv').open()))
assert len(rows)==11*4*3
for row in rows:
    scene_id,depth,eye,dx,dy,left,top,width,height,x0,y0,sw,sh=map(float,row)
    idx=([8,9,10]+list(range(17,25))).index(scene_id)
    cam.location=(0,0,heights.get(scene_id,1.58))
    cam.data.lens=36 if scene_id==9 else 32.15
    cam.data.shift_y=(horizons[idx]-.5)*9/16
    bpy.context.view_layer.update()
    def project(x,z):
        p=world_to_camera_view(scene,cam,Vector((x,depth,z)))
        return x0+p.x*sw, y0+(1-p.y)*sh
    centre=-.75*half[idx]
    x,y=project(centre-.2275,1.145)
    u,v=project(centre+.2275,0)
    cx,cy=project(0,cam.location.z)
    worst=max(worst,abs(x-left),abs(y-top),abs(u-left-width),abs(v-top-height),
              abs(cx-(.5+dx/4)*3840),abs(cy-(.5-dy/2.25)*2160))
assert worst < .015, worst
print('RESULT',len(rows),'projected cases, maximum deviation',round(worst,5),'px')
