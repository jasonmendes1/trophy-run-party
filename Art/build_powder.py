"""Run in background Blender 5.3. Bake the evaluated animation for the pier mesh player."""
import bpy, json, math, random
from mathutils import Vector
from pathlib import Path
from math import sin,cos,tau,pi

root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.frame_start=1
scene.frame_end=15
scene.render.fps=40
rng=random.Random(23)
parts=[]
palette={}
def part(name,color,keys,angle=0,ring=False):
    if ring:
        bpy.ops.mesh.primitive_torus_add(major_segments=24,minor_segments=4,major_radius=1,minor_radius=.065)
    else:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1)
    ob=bpy.context.object
    ob.name=name
    if color not in palette:
        mat=bpy.data.materials.new(f'{color:06x}')
        mat.diffuse_color=tuple((((color>>n)&255)/255)**2.2 for n in (16,8,0))+(1,)
        palette[color]=mat
    ob.data.materials.append(palette[color])
    ob.rotation_euler.z=angle
    for frame,pos,scale in keys:
        ob.location=pos
        ob.scale=scale
        for field in ('location','scale'):
            ob.keyframe_insert(data_path=field,frame=frame)
    parts.append((ob,color))

def pos(a,r,z): return (r*cos(a),r*sin(a),z)
off=(0,0,0)
part('Pressure wave',0xffe994,[(1,(0,0,5),(12,12,10)),(4,(0,0,6),(44,44,28)),(8,(0,0,7),(51,51,2)),(9,(0,0,7),off)],ring=True)
for j,(color,radius,z) in enumerate([(0xf34012,49,21),(0xff9710,41,34),(0xffec52,32,49),(0xfffee1,22,65)]):
    r=radius
    part('Ignition',color,[(1,(0,0,z*.45),(r*.64,r*.64,12)),(3,(0,0,z),(r,r,r*.75)),(8,(0,0,z+4),(r*.76,r*.76,r*.64)),(14-j,(0,0,z+13),off)],j*.9)
for i in range(7):
    a=tau*i/7
    t=rng.randint(0,2)
    for k,color in enumerate((0xff5014,0xffbb17,0xfff89e)):
        r=20-k*5
        h=24+k*13
        part('Rolling flame',color,[(1,pos(a,6,6),off),(4+t,pos(a,28,h),(r,r,r)),(8+t,pos(a,31,h+9),(r*.85,r*.9,r)),(14-k,pos(a,34,h+21),off)],a)
    part('Smoke curl',0x604456 if i%2 else 0x916064,[(6+t,pos(a,24,11),off),(11+t,pos(a+.15,32,32),(13,14,16)),(15,pos(a+.32,34,53),(3,3,3))],a)
for i in range(15):
    a=tau*(i+rng.random()*.6)/15
    radius=rng.uniform(40,56)
    h=rng.uniform(30,90)
    t=rng.randint(0,3)
    part('Cinder',0xffea65 if i%2 else 0xff7121,[(1+t,pos(a,9,10),off),(4+t,pos(a,radius*.73,h*.8),(17,4,5)),(8+t,pos(a,radius,h),(6,3,4)),(15,pos(a,radius+4,h*.58),off)],a)

frames=[]
for frame in range(1,scene.frame_end+1):
    scene.frame_set(frame)
    pts,faces=[],[]
    for ob,color in parts:
        if min(ob.scale)<.1: continue
        base=len(pts)//3
        for v in ob.data.vertices:
            pts.extend(round(x,2) for x in ob.matrix_world @ v.co)
        for tri in ob.data.loop_triangles:
            faces.extend(base+i for i in tri.vertices)
            faces.append(color)
    frames.append(dict(Points=pts,Faces=faces))
out=root/'Assets/ui/pier'
out.mkdir(parents=True,exist_ok=True)
(out/'blast.json').write_text(json.dumps(frames,separators=(',',':')))
scene.frame_set(5)
bpy.ops.object.camera_add(location=(0,-76,330))
cam=bpy.context.object
cam.rotation_euler=(Vector((0,0,33))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=135
scene.camera=cam
scene.render.engine='BLENDER_WORKBENCH'
scene.display.shading.color_type='MATERIAL'
scene.display.shading.light='FLAT'
scene.view_settings.view_transform='Standard'
scene.render.resolution_x=scene.render.resolution_y=480
scene.render.resolution_percentage=100
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_distance=165
        area.spaces.active.shading.color_type='MATERIAL'
        area.spaces.active.shading.light='FLAT'
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/PowderBlast.blend'),compress=True)
