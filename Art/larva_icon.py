"""Blender game icon for Fuse Relay."""
import bpy
from pathlib import Path
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=6
sc.cycles.use_denoising=True
sc.render.resolution_x=sc.render.resolution_y=256
sc.render.resolution_percentage=100
sc.render.film_transparent=True
sc.view_settings.view_transform='Standard'
sc.render.image_settings.color_mode='RGBA'
sc.render.filepath=str(Path(__file__).resolve().parents[1]/'Assets/ui/items/larva.png')
def ball(pos,r,c):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=36,ring_count=18,location=pos)
    ob=bpy.context.object
    ob.scale=(r,r,r)
    bpy.ops.object.shade_smooth()
    m=bpy.data.materials.new('Shell')
    m.use_nodes=True
    m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*c,1)
    ob.data.materials.append(m)
green=(.44,.9,.047)
ink=(.042,.016,.081)
for i,(x,z) in enumerate([(-2.44,-.41),(-1.99,-.67),(-1.36,-.92),(-.58,-.87),(.21,-.51),(.77,.03)]):
    ball((x,i*-.06,z),.42+i*.12,green if i%2 else (.7,.94,.06))
ball((1.27,-.67,.66),1.38,green)
for x in [.65,1.88]:
    ball((x,-1.69,1.43),.64,(1,1,1))
    ball((x+.05,-2.2,1.44),.35,ink)
    ball((x-.04,-2.49,1.58),.108,(1,1,1))
    ball((x,-1.72,.1),.23,(1,.19,.05))
ball((1.29,-1.98,.49),.285,ink)
bpy.ops.object.camera_add(location=(0,-18,3))
sc.camera=bpy.context.object
sc.camera.data.type='ORTHO'
sc.camera.data.ortho_scale=6.4
sc.camera.rotation_euler=(Vector((0,0,.24))-sc.camera.location).to_track_quat('-Z','Y').to_euler()
for pos,energy in [((-3,-6,8),840),((6,-5,1),375),((0,4,5),620)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    lamp=bpy.context.object
    lamp.data.energy=energy
    lamp.data.size=5
    lamp.rotation_euler=(-lamp.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.render.render(write_still=True)
