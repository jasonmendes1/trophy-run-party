"""Blender 5.3 • Trophy Run Party title, Steam cover and lobby art."""
import bpy, math, random, os
from pathlib import Path
from math import pi,tau,sin,cos
from mathutils import Vector,Matrix
root=Path(__file__).resolve().parents[1]
folder=root/'Assets/ui/menu'
folder.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
bpy.context.preferences.filepaths.save_version=0
s.render.engine='CYCLES'
s.cycles.samples=6
s.cycles.use_denoising=True
s.cycles.max_bounces=3
s.render.film_transparent=True
s.render.resolution_percentage=100
s.view_settings.view_transform='Standard'
s.world=bpy.data.worlds.new("Sky")
s.world.color=(.42,.51,.68)
bpy.ops.object.camera_add(location=(0,0,45))
cam=s.camera=bpy.context.object
cam.data.type='ORTHO'
for pos,w,size in [((-6,8,11),1700,7),((7,3,7),610,5),((0,-7,4),240,6)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object
    o.data.energy=w;o.data.size=size
    o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
def render(path,width,height,scale,x=0,y=0):
    cam.location.xy=(x,y)
    cam.data.ortho_scale=scale
    s.render.resolution_x=width;s.render.resolution_y=height
    s.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)
mats={}
def rgb(c):return [((int(c[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4)]+[1]
def mat(c):
    if c in mats:return mats[c]
    m=bpy.data.materials.new(c)
    m.use_nodes=True
    nodes=m.node_tree.nodes;link=m.node_tree.links.new
    if c.startswith('!'):
        node=nodes.new('ShaderNodeEmission')
        link(node.outputs[0],nodes.get('Material Output').inputs[0])
        c2=c[1:]
    else:
        node=nodes.get('Principled BSDF')
        node.inputs['Roughness'].default_value=.31
        node.inputs['Specular IOR Level'].default_value=.21
        c2=c
    cols=c2.split()
    if len(cols)>1:
        axis=nodes.new('ShaderNodeSeparateXYZ')
        link(nodes.new('ShaderNodeTexCoord').outputs['Generated'],axis.inputs[0])
        ramp=nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color=rgb(cols[0])
        ramp.color_ramp.elements[1].color=rgb(cols[-1])
        if len(cols)==3:ramp.color_ramp.elements.new(.55).color=rgb(cols[1])
        link(axis.outputs['Y'],ramp.inputs[0]);link(ramp.outputs[0],node.inputs[0])
    else:node.inputs[0].default_value=rgb(c2)
    mats[c]=m
    return m
def group(name):
    o=bpy.data.objects.new(name,None)
    s.collection.objects.link(o)
    return o
def put(o,c):
    o.parent=parent
    o.data.materials.append(mat(c))
    return o
def poly(pts,z,c,b=0):
    mesh=bpy.data.meshes.new('Face')
    mesh.from_pydata([(x,y,0) for x,y in pts],[],[list(range(len(pts)))])
    o=bpy.data.objects.new('Inlay',mesh)
    s.collection.objects.link(o)
    o.location.z=z
    if b:
        m=o.modifiers.new('Depth','SOLIDIFY');m.thickness=b*3;m.offset=0
        m=o.modifiers.new('Round','BEVEL');m.width=b;m.segments=4
    return put(o,c)
def oval(x,y,z,rx,ry,c):
    return poly([(x+rx*cos(i*tau/56),y+ry*sin(i*tau/56)) for i in range(56)],z,c)
def star(x,y,z,r,c,n=5,twist=0,ratio=.51,b=0):
    return poly([(x+sin(twist+i*pi/n)*r*(ratio if i%2 else 1),y+cos(twist+i*pi/n)*r*(ratio if i%2 else 1)) for i in range(n*2)],z,c,b)
def show(g,on):
    for o in g.children_recursive:o.hide_render=not on
ink='!071639'
gold='F57706 FFC119 FFF589'
snow='3CCBFF DDFFFF FFFFFF'
parent=logo=group('Trophy Run Party')
font=bpy.data.fonts.load('C:/Windows/Fonts/ariblk.ttf')
font.pack()
def word(name,y,w,h,top,side,curve):
    for i,letter in enumerate(name):
        u=(i+.5)/len(name)-.5
        x=u*w
        yy=y-curve*u*u
        for z,dy,edge,c in [(.05,-.22,.064,ink),(.24,-.115,.052,ink),(.43,-.105,.018,side),(.58,0,.013,top)]:
            data=bpy.data.curves.new(letter,'FONT')
            data.body=letter;data.font=font;data.align_x='CENTER';data.align_y='CENTER'
            data.shear=.11;data.resolution_u=10
            o=bpy.data.objects.new(letter,data)
            s.collection.objects.link(o);put(o,c)
            bpy.context.view_layer.update()
            sx=w/len(name)*.93/o.dimensions.x;sy=h/o.dimensions.y
            mid=(Vector(o.bound_box[0])+Vector(o.bound_box[6]))/2
            o.scale=(sx,sy,1)
            o.location=(x-mid.x*sx,yy+dy-mid.y*sy,z)
            o.rotation_euler.z=-u*.18
            data.extrude=.081;data.bevel_depth=edge;data.bevel_resolution=4
# Swept, layered pennants behind the title.
for side in [-1,1]:
    def mirrored(a):return [(x*side,y) for x,y in a]
    poly(mirrored([(2,-.12),(5.15,-.2),(4.36,-1.02),(4.86,-1.81),(2,-1.65)]),-.83,ink)
    poly(mirrored([(2,-.23),(4.88,-.32),(4.16,-1.01),(4.6,-1.64),(2,-1.48)]),-.72,'A00936 FF3444',.03)
    for i in range(2):
        x=3.92-i*.23
        poly(mirrored([(x,-.55),(x+.135,-.55),(x-.13,-1.33),(x-.26,-1.33)]),-.56,'!FFCF38')
shield=[(-4.84,1.70),(-1,1.94),(0,2.1),(4.96,1.72),(4.45,-.23),(3.48,-.48),(3.59,-2.58),(0,-2.28),(-3.78,-2.59),(-3.82,-.5),(-4.75,-.26)]
for scale,z,c in [(1.025,-.46,ink),(.997,-.37,'!FFC039'),(.973,-.28,'!102658')]:
    poly([(x*scale,y*scale) for x,y in shield],z,c)
for side in [-1,1]:
    for j in range(3):
        x=side*(1.12+j*.63)
        poly([(x-.22,1.79),(x+side*(.14+j*.12),2.52-j*.22),(x+.28,1.72)],-.58,'!FFB119')
with bpy.data.libraries.load(str(root/'Art/KrakenCup.blend')) as (src,dst):
    dst.objects=['Kraken Cup']
cup=dst.objects[0]
s.collection.objects.link(cup)
cup.parent=logo
cup.rotation_euler=(-1.47,0,0)
cup.scale=(1.03,)*3
cup.location=(0,2.25,-1.23)
word('TROPHY',.96,8.94,1.62,gold,'!C75104',1.25)
word('RUN',-.80,5.35,1.48,snow,'!0072D8',.8)
# A separate vermilion streamer carries the last word.
for scale,z,c in [(1.045,.81,ink),(1.01,.88,'!FFBE23'),(.976,.93,'!BD0939 FF364E')]:
    poly([(scale*x,-2.36+scale*y) for x,y in [(-3.55,.61),(0,.68),(3.55,.61),(3.26,-.61),(0,-.55),(-3.26,-.61)]],z,c)
for side in [-1,1]:star(2.94*side,-2.36,1.04,.27,'!FFEE73',5,.1)
word('PARTY',-2.27,5.06,.81,'!FFF2A6 FFFFFF','!892344',.18)
for ob in logo.children:
    if ob.type=='FONT' and ob.location.y < -1.99:ob.location.z+=1.02
for x,y,r in [(-4.24,1.47,.37),(3.49,-.41,.29),(-2.25,-1.26,.19),(.81,2.96,.21)]:
    star(x,y,.94,r,'!FFFFFF',4,.13,.29)
logo.rotation_euler.z=.043
render(folder/'title.png',1280,720,11.95,0,.09)
show(logo,False)
# Layered ocean and sunburst, all artwork built from curves and mesh silhouettes.
random.seed(37)
R=random.uniform
parent=coast=group('Corsair Cove')
def rect(x,y,w,h,z,c):
    return poly([(x-w,y-h),(x+w,y-h),(x+w,y+h),(x-w,y+h)],z,c)
rect(0,0,20,7,-16,'!FFD773 79EAFF 0076FF')
for i in range(32):
    a=tau*i/32
    poly([(0,0),(16*cos(a),16*sin(a)),(16*cos(a+.077),16*sin(a+.077))],-15.8,'!FFF6A7 D2FEFF 4DBDFF')
for i in range(32):
    x=R(-11,11);y=R(.35,2.38)
    for j in range(4):
        r=R(.34,1.23)
        oval(x+.75*j,y,-15+i*.002,r,r*.49,'!FFF7DB')
for k in [-1,1]:
    for j in range(7):
        x=k*R(2.8,11)
        h=R(.61,1.67)
        oval(x,.05,-14,1.28,h,'!228AA4 5DD9CF')
        oval(x-.18,.05,-13.94,1,h*.91,'!1684A5 43BFBC')
rect(0,-3.38,20,3.55,-13,'!063A88 008BD0 29DED4')
rect(0,.15,18,.047,-12.99,'!D2FFF6')
for i in range(144):
    x=R(-11,11);y=R(-6,.07)
    oval(x,y,-12.92,R(.1,.76),R(.014,.047),'!27CAD8' if y>-3 else '!107FB7')
for i in range(34):
    x=R(-10,10);y=R(-4,0)
    star(x,y,-12,.09*R(.6,1.55),'!FEFFEA',4,0,.25)
def palm(x,y,k,h,z):
    # Bent, tapered trunk with alternating bark bands.
    for i in range(9):
        t=i/9
        xx=x+k*h*.21*t*t
        yy=y+h*t
        oval(xx,yy,z+i*.01,h*(.05-.021*t),.091*h,'!874538 BF6832')
    cx=x+k*h*.21;cy=y+h
    for i in range(9):
        a=i*tau/9
        dx=cos(a)*h*.48;dy=sin(a)*h*.24
        coords=[]
        for j in range(13):
            t=j/12
            coords.append((cx+dx*t,cy+dy*t+h*(.56*t*(1-t)-.12*t*t)))
        def edge(j):
            t=j/12
            return coords[j][0]+h*.05*t*sin(a),coords[j][1]-h*.121*sin(t*pi)**.65*(.34 if j in (5,9) else 1)
        poly(coords+[edge(j) for j in reversed(range(1,12))],z+.15+i*.01,'!035B55 18BC62' if i%2 else '!128444 96DC41')
    for j in range(3):oval(cx+h*.044*(j-1),cy-.19-abs(1-j)*.07,z+.34,h*.052,h*.05,'!622338 BF6330')
def island(x,y,w,z):
    for i,(r,h,off,c) in enumerate([(1.12,.23,-.27,'!13B8D5'),(1.055,.23,-.2,'!99FFEB'),(1,.24,-.08,'!BA5C29 FFAA33'),(.99,.215,.11,'!FFAF38 FFF2A2')]):
        oval(x,y+off,z+i*.05,w*r,w*h,c)
    for i in range(33):
        a=R(0,tau);r=R(.74,.97)
        oval(x+w*r*cos(a),y+.11+w*r*.20*sin(a),z+.29,R(.03,.092),.03,'!E99A39')
island(-8.1,-.48,3.02,-11)
palm(-8.3,-.48,1,4.35,-10)
palm(-7.3,-.5,1,2.77,-9)
island(8.7,-.54,3.12,-11)
palm(9.42,-.33,-1,4.66,-10)
palm(8,-.4,-1,2.64,-9)
for i in range(24):
    x=R(-9.2,9.2);y=R(2.45,5.1)
    star(x,y,-8,R(.045,.15),'!FFFFFF',4,.1,.26)
parent=stage=group('Lobby island')
island(0,-2.35,3.41,-6)
oval(0,-2.24,-5.5,1.71,.32,'!CD7937')
show(coast,False)
render(folder/'island.png',896,256,7.9,0,-2.46)
show(stage,False)
show(coast,True)
s.render.image_settings.file_format='JPEG'
s.render.image_settings.quality=94
render(folder/'cove.jpg',1920,1080,19.2)
show(stage,False)
# Workshop arrangement
parent=beach=group('Workshop shore')
island(0,-4.58,5.35,-5)
# Curving boardwalk with the exact tile art used in the scene.
def badge(path,x,y,z,w,h,angle=0):
    bpy.ops.mesh.primitive_plane_add(size=2,location=(x,y,z))
    ob=bpy.context.object
    ob.parent=parent
    ob.scale=(w/2,h/2,1);ob.rotation_euler.z=angle
    m=bpy.data.materials.new(path)
    m.use_nodes=True
    nd=m.node_tree.nodes;link=m.node_tree.links.new
    tex=nd.new('ShaderNodeTexImage')
    tex.image=bpy.data.images.load(str(root/'Assets/ui'/path))
    tex.image.pack()
    bs=nd.new('ShaderNodeEmission')
    link(tex.outputs[0],bs.inputs[0])
    mix=nd.new('ShaderNodeMixShader')
    link(tex.outputs['Alpha'],mix.inputs[0])
    link(nd.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1])
    link(bs.outputs[0],mix.inputs[2])
    link(mix.outputs[0],nd.get('Material Output').inputs[0])
    ob.data.materials.append(m)
def route(t):
    return t,-1.23-.05*t+.53*sin(t*1.04+.08)
for i in range(72):
    x,y=route(-6+i/6)
    d=.55*cos(x*1.04+.08)-.05
    def board(a,b):
        return x+a-b*d*.4,y+b+a*d
    poly([board(-.08,-.2),board(.08,-.2),board(.08,.2),board(-.08,.2)],-4.1,'!984220 F9AA48')
for i,name in enumerate(['gain3','gift','loss3','event','gain3','duel','gain3','star','loss3','gift','gain3','event']):
    x,y=route((i-5.5)*1.06)
    oval(x,y-.05,-3.96,.437,.339,'!11204A')
    oval(x,y,-3.93,.435,.331,'!FFFBE6')
    tint={'gift':'05DCFD','duel':'9C43D5','event':'3FEB75','star':'21C8B7'}.get(name)
    if tint:oval(x,y,-3.91,.39,.29,'!'+tint)
    badge('items/kraken.png' if name=='star' else 'spaces/'+name+'.png',x,y,-3.86,.68 if tint else .81,.53 if tint else .615)
badge('items/roll.png',-4.68,.56,1.5,1.81,1.81,-.33)
badge('items/doubledice.png',4.58,.64,1.5,1.76,1.76,.25)

with bpy.data.libraries.load(str(root/'Art/CorsairCrew_static.blend')) as (src,dst):
    dst.objects=['captain','pinch','skipper','inky']
crew=group('Crew')
for ob in dst.objects:
    s.collection.objects.link(ob)
    ob.parent=crew

def pose(ob,x,y,scale,yaw,roll):
    ob.rotation_euler=(Matrix.Rotation(roll,3,'Z')@Matrix.Rotation(-1.38,3,'X')@Matrix.Rotation(yaw,3,'Z')).to_euler()
    ob.location=(x,y,1.8)
    ob.scale=(scale,)*3
lineup={'captain':(-1.23,-4.87,1.42,.23,.09),'pinch':(1.37,-4.91,1.24,-.22,-.13),'skipper':(-3.64,-4.51,1.08,.38,.29),'inky':(3.85,-4.63,1.04,-.35,-.28)}
for ob in crew.children:
    pose(ob,*lineup[ob.name])
    oval(ob.location.x,-4.58,-4,1.17,.23,'!BC6229')
show(logo,True)
logo.location.y=2.54
logo.scale=(.86,)*3
s.render.image_settings.file_format='JPEG'
s.render.image_settings.quality=95
render(root/'Art/TrophyRunParty.jpg',1024,1024,11.38)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/TrophyRunParty.blend'))
show(logo,False);show(coast,False);show(beach,False)
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGBA'
for ob in crew.children:
    show(crew,False)
    ob.hide_render=False
    pose(ob,0,0,1,-.19 if ob.name=='pinch' else -.32,0)
    bpy.context.view_layer.update()
    coords=[ob.matrix_world@v.co for v in ob.data.vertices]
    lo,hi=[Vector([f(p[i] for p in coords) for i in range(3)]) for f in (min,max)]
    render(folder/(ob.name+'.png'),640,640,max(hi.x-lo.x,hi.y-lo.y)*1.06,(hi.x+lo.x)/2,(hi.y+lo.y)/2)

