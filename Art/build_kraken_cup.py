"""Run with blender -b --factory-startup -P Art/build_kraken_cup.py."""
from pathlib import Path
from math import sin, cos, pi, tau
import bpy
from mathutils import Vector

root=Path(__file__).resolve().parents[1]
assets=root/'Assets'
scene=bpy.context.scene
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
material=bpy.data.materials.new('Kraken enamel')
material.use_nodes=True
nodes=material.node_tree.nodes
image=nodes.new('ShaderNodeTexImage')
image.image=bpy.data.images.load(str(assets/'models/crew/crew.png'))
image.image.pack()
bs=nodes.get('Principled BSDF')
bs.inputs['Roughness'].default_value=.28
bs.inputs['Metallic'].default_value=.24
material.node_tree.links.new(image.outputs['Color'],bs.inputs['Base Color'])
ink,gold,navy,white,orange,aqua,sun=0,2,4,7,8,19,21
parts=[]
def finish(color,bevel=0):
    ob=bpy.context.object
    if ob.type!='MESH': bpy.ops.object.convert(target='MESH')
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        b=ob.modifiers.new('Round edges','BEVEL')
        b.width=bevel
        b.segments=2
        bpy.ops.object.modifier_apply(modifier=b.name)
    ob.data.materials.append(material)
    uv=ob.data.uv_layers.active or ob.data.uv_layers.new()
    for loop in uv.data:
        loop.uv=((color+.5)/22,.5)
    parts.append(ob)
    return ob

def bead(p,r,c):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,location=p)
    bpy.context.object.scale=r
    bpy.ops.object.shade_smooth()
    return finish(c)

def band(z,r1,r2,h,c):
    bpy.ops.mesh.primitive_cone_add(vertices=40,radius1=r1,radius2=r2,depth=h,location=(0,0,z))
    finish(c,.018)

def curl(points,r,c):
    data=bpy.data.curves.new('Carving','CURVE')
    data.dimensions='3D'
    data.resolution_u=5
    data.bevel_depth=r
    data.bevel_resolution=2
    data.use_fill_caps=True
    line=data.splines.new('BEZIER')
    line.bezier_points.add(len(points)-1)
    for pt,xyz in zip(line.bezier_points,points):
        pt.co=xyz
        pt.handle_left_type=pt.handle_right_type='AUTO'
    ob=bpy.data.objects.new('Tentacle',data)
    scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=ob
    ob.select_set(True)
    finish(c)

# Plinth, turquoise seal, fluted stem.
band(-.98,.62,.62,.085,gold)
band(-.85,.61,.54,.215,ink)
band(-.72,.56,.52,.085,sun)
band(-.57,.45,.19,.24,gold)
band(-.37,.17,.22,.21,orange)
band(-.32,.27,.27,.085,sun)
bead((0,-.583,-.85),(.173,.061,.14),gold)
bead((0,-.635,-.85),(.105,.046,.09),aqua)
for k in [-1,1]:
    # The handles spiral back on themselves like hooked tentacles.
    curl([(k*x,.02,z) for x,z in [(.29,-.10),(.72,.04),(1.02,.37),(1.05,.72),(.89,.82),(.78,.68),(.88,.55)]],.094,gold)
    bead((k*.88,.02,.55),(.106,)*3,sun)
    for x,z in [(.78,.08),(.93,.22),(1.035,.40)]:
        bead((k*x,-.063,z),(.042,.027,.042),aqua)
# Hollow bowl and rolled lip.
band(-.16,.22,.485,.23,gold)
band(.085,.485,.60,.27,gold)
band(.48,.60,.72,.53,gold)
band(.753,.735,.735,.068,navy)
band(.838,.78,.78,.127,sun)
band(.904,.677,.677,.012,orange)
band(.914,.595,.595,.015,ink)
for i in range(18):
    a=tau*i/18
    bead((.72*sin(a),.72*cos(a),.65),(.038,)*3,sun)
# Mask on both faces so it reads during the spin.
for side in [-1,1]:
    bead((0,.655*side,.36),(.303,.123,.285),navy)
    for k in [-1,1]:
        bead((k*.124,.767*side,.363),(.062,.029,.084),aqua)
        bead((k*.124,.792*side,.396),(.024,.012,.026),white)
        curl([(k*x,y*side,z) for x,y,z in [(.18,.70,.25),(.34,.61,.155),(.438,.526,.236)]],.046,navy)
        curl([(k*x,y*side,z) for x,y,z in [(.084,.71,.21),(.123,.631,.025),(.237,.562,.03)]],.046,navy)
bpy.ops.object.select_all(action='DESELECT')
for ob in parts: ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
bpy.ops.object.join()
cup=bpy.context.object
cup.name='Kraken Cup'
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.export_scene.fbx(filepath=str(assets/'models/trophies/kraken.fbx'),use_selection=True,bake_anim=False,path_mode='STRIP')
bpy.ops.object.camera_add(location=(0,-8,1.35))
cam=bpy.context.object
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=2.41
scene.camera=cam
for pos,w in [((-3,-4,5),600),((4,-3,1),290),((2,2,4),720)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    light=bpy.context.object
    light.data.energy=w
    light.data.size=4
    light.rotation_euler=(-light.location).to_track_quat('-Z','Y').to_euler()
scene.render.engine='CYCLES'
scene.cycles.samples=12
scene.render.film_transparent=True
scene.render.resolution_x=scene.render.resolution_y=384
scene.render.resolution_percentage=100
scene.render.image_settings.color_mode='RGBA'
scene.render.filepath=str(assets/'ui/items/kraken.png')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/KrakenCup.blend'))
bpy.ops.render.render(write_still=True)
