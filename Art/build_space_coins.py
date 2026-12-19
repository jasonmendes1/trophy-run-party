"""Orthographic enamel board markers. Render with Blender 5."""
from pathlib import Path
import bpy
from math import sin,cos,tau
root=Path(__file__).resolve().parents[1]
s=bpy.context.scene
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.object.camera_add(location=(0,0,10))
cam=bpy.context.object
cam.data.type='ORTHO'
cam.data.ortho_scale=2.04
s.camera=cam
s.render.engine='CYCLES'
s.cycles.samples=6
s.cycles.use_denoising=False
s.render.resolution_x=s.render.resolution_y=384
s.render.resolution_percentage=100
s.render.film_transparent=True
s.render.image_settings.color_mode='RGBA'
s.view_settings.view_transform='Standard'
def rgb(h):
    return [((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4)]+[1]
materials={}
def enamel(colors):
    if colors in materials:return materials[colors]
    m=bpy.data.materials.new(colors)
    m.use_nodes=True
    nodes=m.node_tree.nodes
    link=m.node_tree.links.new
    emit=nodes.new('ShaderNodeEmission')
    link(emit.outputs[0],nodes.get('Material Output').inputs[0])
    if ' ' in colors:
        a,b=colors.split()
        axis=nodes.new('ShaderNodeSeparateXYZ')
        link(nodes.new('ShaderNodeTexCoord').outputs['Generated'],axis.inputs[0])
        ramp=nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color=rgb(a)
        ramp.color_ramp.elements[1].color=rgb(b)
        link(axis.outputs['Y'],ramp.inputs[0])
        link(ramp.outputs[0],emit.inputs[0])
    else:emit.inputs[0].default_value=rgb(colors)
    materials[colors]=m
    return m
def shape(points,z,color):
    mesh=bpy.data.meshes.new('Enamel')
    mesh.from_pydata([(x,y,0) for x,y in points],[],[list(range(len(points)))])
    ob=bpy.data.objects.new(color,mesh)
    s.collection.objects.link(ob)
    ob.location.z=z
    mesh.materials.append(enamel(color))
    parts.append(ob)
def circle(x,y,r,z,c):
    shape([(x+r*cos(i*tau/128),y+r*sin(i*tau/128)) for i in range(128)],z,c)
def bar(x,y,w,h,z,c):
    r=.065
    shape([(x+dx*(w/2-r)+r*cos((i+j/10)*tau/4),y+dy*(h/2-r)+r*sin((i+j/10)*tau/4))
        for i,(dx,dy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]) for j in range(11)],z,c)
def coin(x,y,z):
    for i,(r,col) in enumerate([(.303,'813709'),(.273,'FF9900 FFFF83'),(.219,'FFDF35 C76600'),(.186,'FF9700 FFD827')]):
        circle(x,y,r,z+i*.01,col)
    shape([(x+sin(i*tau/8)*(.163 if i%2==0 else .058),y+cos(i*tau/8)*(.18 if i%2==0 else .067)) for i in range(8)],z+.05,'FFFDD2')
for index in range(4):
    parts=[]
    plus=index%2==0
    double=index>=2
    name=('gain' if plus else 'loss')+('6' if double else '3')
    edge,face,shine,shadow=('0840BC','0753E9 12C3FF','5BE8FF','073AAB') if plus else ('BE103C','ED1039 FF5449','FFAB7C','BB1032')
    circle(0,0,1,0,edge)
    circle(0,.026,.964,.01,shine)
    circle(0,.002,.94,.02,face)
    for y,z,col in [(.005,.04,shadow),(.088,.08,'FFFFFF')]:
        bar(-.077,y,1.14,.309,z,col)
        if plus:bar(-.077,y,.309,1.14,z+.01,col)
    if double:coin(.225,-.575,.15)
    coin(.506,-.406,.24)
    s.render.filepath=str(root/'Assets/ui/spaces'/(name+'.png'))
    bpy.ops.render.render(write_still=True)
    for part in parts:
        part.hide_render=True
        part.location.x+=(index-1.5)*2.3
for ob in s.objects:ob.hide_render=False
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/CoveCoins.blend'))
