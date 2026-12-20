"""Blender 5, run in background. All parts use the crew enamel atlas.
Coordinates are centimetres, with -Y pointing out of the nose.
"""
import bpy, math
from math import sin,cos,pi,tau
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[1]
assets=root/'Assets'
folder=assets/'models/karts'
ui=assets/'ui/karts'
for d in [folder,ui]: d.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
bpy.context.preferences.filepaths.save_version=0
ink,ivory,gold,red,navy,blue,sky,white,orange,ruby,pink,green,lime,mint,purple,lilac,orchid,indigo,leather,aqua,slate,sun=range(22)
tex=bpy.data.images.load(str(assets/'models/crew/crew.png'))
tex.pack()
mat=bpy.data.materials.new('Regatta enamel')
mat.use_nodes=True
nodes=mat.node_tree.nodes
img=nodes.new('ShaderNodeTexImage')
img.image=tex
bs=nodes.get('Principled BSDF')
bs.inputs['Roughness'].default_value=.32
mat.node_tree.links.new(img.outputs['Color'],bs.inputs['Base Color'])
parts=[]
models={}
def part(c,b=0,smooth=False):
    o=bpy.context.object
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if b:
        m=o.modifiers.new('Rolled rim','BEVEL')
        m.width=b;m.segments=3
        bpy.ops.object.modifier_apply(modifier=m.name)
        o.modifiers.new('Normals','WEIGHTED_NORMAL')
        bpy.ops.object.modifier_apply(modifier='Normals')
    if smooth:bpy.ops.object.shade_smooth()
    o.data.materials.append(mat)
    uv=o.data.uv_layers.active or o.data.uv_layers.new()
    for l in uv.data:l.uv=((c+.5)/22,.5)
    parts.append(o)
    return o
def ball(p,size,c):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,location=p)
    bpy.context.object.scale=size
    return part(c,0,True)
def box(p,size,c,b=1.5,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p,rotation=rot)
    bpy.context.object.scale=size
    return part(c,b)
def pipe(a,b,r,c,bevel=.6,n=16,tip=None):
    a=Vector(a);b=Vector(b);v=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if tip is None else tip,depth=v.length,location=(a+b)/2)
    bpy.context.object.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return part(c,bevel)
def ring(p,r,t,c,axis=(0,0,1)):
    bpy.ops.mesh.primitive_torus_add(major_segments=28,minor_segments=8,major_radius=r,minor_radius=t,location=p)
    bpy.context.object.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler()
    return part(c,0,True)
def export(name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    o=bpy.context.object;o.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    o.scale=(.01,)*3
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    parts.clear()
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
    models[name]=o
    return o
def chassis(i,c,trim):
    box((0,0,16),(55,105,14),ink,5)
    box((0,-1,22),(55,103,15),c,6)
    box((0,0,27),(43,49,10),ink,4)
    box((0,21,35),(42,10,32),leather,4,(-.16,0,0))
    box((0,23,48),(42,10,8),trim,3)
    box((0,-40,29),(53,34,17),c,7,(-.13,0,0))
    box((0,-42,38),(11,28,2.4),trim,.9,(-.13,0,0))
    box((0,-55,16),(78,11,11),ink,4)
    box((0,-59,18),(73,6,6),gold,2.5)
    box((0,52,15),(72,9,10),slate,3)
    box((0,43,29),(51,25,20),c,5)
    box((0,56,30),(38,4,13),ink,2)
    for k in range(-2,3):box((k*6,59,30),(2,2,10),gold,.6)
    pipe((0,-32,25),(0,-18,42),2,slate)
    ring((0,-18,42),8,1.8,ink,(0,1,1))
    for s in (-1,1):
        box((s*29,0,21),(11,33,22),c,4)
        box((s*34,0,20),(3,30,4),trim,1)
        for k in [-1,0,1]:box((s*35,k*8,26),(2,4,7),ink,.5,(.25,0,0))
        ball((s*19,-54,30),(7,5,6),ivory)
        ball((s*19,-57,30),(5,3,4),sun)
        pipe((s*20,42,20),(s*23,62,23),6,slate)
        pipe((s*23,60,23),(s*23,65,24),6.5,gold)
        pipe((s*23,64,24),(s*23,66,24),4,ink)
        box((s*21,55,33),(9,4,6),red,1.8)
        pipe((s*16,37,32),(s*21,49,54),2.6,slate)
        if i==0:
            pipe((s*24,-30,36),(s*35,-46,50),6,ivory,1,12,1)
            box((s*37,49,55),(5,22,12),gold,2)
        elif i==1:
            ball((s*32,-48,32),(10,13,9),red)
            for d in (-1,1):pipe((s*32+d*5,-52,32),(s*32+d*3,-69,39),6,orange,.7,12,1)
            ball((s*33,47,58),(8,7,9),red)
        elif i==2:
            ball((s*15,-42,41),(8,9,9),lime)
            ball((s*15,-48,42),(6,5,6),ivory)
            ball((s*15,-52,42),(3,2,4),ink)
            box((s*33,47,56),(6,24,17),lime,3,(.35,0,0))
        else:
            for j in range(5):
                ball((s*(27+2*j),39+3*j,50+9*sin(j*.8)),(6,5,6),lilac if j%2 else purple)
            ring((s*18,-54,30),7,1.5,orchid,(0,1,0))
    box((0,49,54),(76,17,6),c,2,(-.14,0,0))
    box((0,56,55),(72,3,4),trim,1)
    for j in range(i+1):
        box((6*(j-i/2),48,57.4),(3,11,1.6),white,.5,(-.14,0,0))
    if i==0:
        pipe((0,-51,38),(0,-33,38),2,gold)
        ring((0,-35,39),4,1.3,gold)
        box((0,-48,38),(16,3,3),gold,1)
for i,(n,c,t) in enumerate([('captain',navy,gold),('pinch',ruby,orange),('skipper',green,lime),('inky',indigo,orchid)]):
    chassis(i,c,t);export(n)
pipe((-10,0,0),(10,0,0),17,ink,2.4,32)
for i in range(16):
    a=tau*i/16
    box((0,16.9*cos(a),16.9*sin(a)),(16,2,3),slate,.5,(a,0,0))
for s in (-1,1):
    ring((s*10,0,0),11,1.7,gold,(1,0,0))
    pipe((s*10,0,0),(s*12,0,0),5,ivory,1)
    for i in range(5):
        a=tau*i/5
        pipe((s*10,0,0),(s*10,10*cos(a),10*sin(a)),1.8,sky,.4)
export('wheel')
# A brass-bound floating chest with turquoise compass badges.
box((0,0,0),(49,49,49),blue,7)
for s in (-1,1):
    for d in (-1,1):
        box((s*21,d*21,0),(7,7,47),gold,2)
        box((0,d*21,s*21),(46,7,7),gold,2)
        box((s*21,0,d*21),(7,46,7),gold,2)
for i in range(4):
    a=i*pi/2
    normal=Vector((cos(a),sin(a),0));side=Vector((-sin(a),cos(a),0))
    pipe(normal*24,normal*25,17,navy,.4,24)
    ring(normal*25,17,1.6,sky,normal)
    for x,z,w,h in [(0,10,13,4),(6,6,4,9),(3,2,9,4),(0,-1,4,6),(0,-10,5,5)]:
        box(normal*26+side*x+Vector((0,0,z)),(3,w,h),sun,1,(0,0,a))
export('chest')
# Power-up models also serve as the icon subjects.
pipe((0,26,0),(0,-17,0),13,ivory,1.2,24)
pipe((0,-15,0),(0,-36,0),13,red,.4,24,1)
ring((0,-11,0),13,2,gold,(0,1,0))
for i in range(4):
    a=i*pi/2
    box((16*cos(a),18,16*sin(a)),(14,24,5),red,1,(0,-a,0))
pipe((0,23,0),(0,40,0),9,orange,.5,18,1)
export('rocket')
pipe((0,0,-23),(0,0,20),18,blue,2,24)
for z in (-17,16):ring((0,0,z),18,3,gold)
pipe((0,0,16),(0,0,28),12,navy)
pipe((0,0,26),(0,0,32),10,red)
for i in range(4):
    a=i*pi/2
    box((0,-19,8-i*6),(16-i,4,6),sun,1,(0,-.55 if i%2 else .5,0))
export('turbo')
pipe((0,-3,0),(0,4,0),27,navy,2,8)
pipe((0,-6,0),(0,-3,0),23,aqua,1,8)
ring((0,-6,0),24,3,gold,(0,1,0))
for a in (-.72,.72):box((0,-9,0),(6,5,30),ivory,2,(0,a,0))
ball((0,-12,0),(7,5,7),sky)
export('shield')
pipe((0,0,-20),(0,0,20),19,slate,2,16)
for z in (-18,0,18):ring((0,0,z),19,2,gold)
ball((0,-19,-2),(10,4,12),ink)
ball((-4,-23,1),(3,1,4),sky)
pipe((8,0,19),(8,0,25),5,ruby)
export('oil')
sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.use_denoising=True
sc.render.resolution_x=sc.render.resolution_y=256;sc.render.resolution_percentage=100
sc.render.film_transparent=True;sc.view_settings.view_transform='Standard'
bpy.ops.object.camera_add(location=(2,-4,2.3))
cam=bpy.context.object;sc.camera=cam;cam.data.type='ORTHO'
def point(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for pos,power in [((-3,-4,6),560),((4,-3,2),280),((-1,3,4),680)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    lamp=bpy.context.object;lamp.data.energy=power;lamp.data.size=4
    point(lamp,(0,0,0))
for name in ['chest','turbo','rocket','shield','oil']:
    for n,o in models.items():o.hide_render=n!=name
    m=models[name]
    if name=='rocket':m.rotation_euler=(.58,0,-.48)
    if name in ['turbo','oil']:m.rotation_euler[1]=-.29
    cam.location=(1.5,-4,1.7) if name!='rocket' else (4,-.9,1.7)
    point(cam,(0,0,0));cam.data.ortho_scale=.88 if name in ['chest','rocket'] else .75
    sc.render.filepath=str(ui/(name+'.png'))
    bpy.ops.render.render(write_still=True)
    m.rotation_euler=(0,0,0)
for i,(n,o) in enumerate(models.items()):
    o.hide_render=False;o.location=((i%4-1.5)*1.62,(i//4)*1.92,0)
    if i<4:
        for x in [-.366,.366]:
            for y in [-.35,.35]:
                w=models['wheel'].copy();w.hide_render=False;sc.collection.objects.link(w)
                w.location=o.location+Vector((x,y,.18))
cam.location=(1.65,-9,9);point(cam,(0,1.52,.15));cam.data.ortho_scale=7.6
sc.render.resolution_x=1140;sc.render.resolution_y=810
sc.render.filepath=str(root/'Art/KartGarage.png')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/CorsairKarts.blend'))
bpy.ops.render.render(write_still=True)
