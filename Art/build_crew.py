"""Run in a fresh Blender scene. Pass the project folder as ROOT."""
import bpy, math, os
from mathutils import Vector, Matrix
from math import sin,cos,pi,tau
from pathlib import Path
root=Path(ROOT)
folder=root/'Assets/models/crew'
scene=bpy.context.scene
assert not bpy.data.filepath or Path(bpy.data.filepath)==root/'Art/CorsairCrew.blend'
for obj in list(scene.objects):
    bpy.data.objects.remove(obj,do_unlink=True)
bpy.context.preferences.filepaths.save_version=0
# Horizontal swatches keep each mesh on a single material.
colors='10152D FFF5DD FFAB16 F14B37 1B3565 347DCB 73DFFC FFFFFF F97F50 B42140 FF8C9B 13A876 80DA42 D8FC83 6739AD AD6AF4 EA92FF 362064 863F22 12C9C6 354657 FFE361'.split()
ink,ivory,gold,red,navy,blue,sky,white,orange,ruby,pink,green,lime,mint,purple,lilac,orchid,indigo,leather,aqua,slate,sun=range(len(colors))
atlas=bpy.data.images.new("Crew swatches",width=len(colors)*32,height=32,alpha=False)
row=[]
for val in colors:row+=([int(val[i:i+2],16)/255 for i in (0,2,4)]+[1])*32
atlas.pixels.foreach_set(row*32)
atlas.filepath_raw=str(folder/'crew.png')
atlas.file_format='PNG'
atlas.save()
mat=bpy.data.materials.new('CorsairCrew')
mat.use_nodes=True
tree=mat.node_tree
tex=tree.nodes.new('ShaderNodeTexImage')
tex.image=atlas
tex.location=(-480,200)
bs=tree.nodes.get('Principled BSDF')
bs.inputs['Roughness'].default_value=.49
tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
def part(c,loc,profiles,rot=(0,0,0),n=20):
    from mathutils import Euler
    matrix=Euler(rot).to_matrix()
    first=len(verts)
    for z,rx,ry,*offset in profiles:
        for i in range(n):
            angle=tau*i/n
            v=matrix@Vector((rx*cos(angle)+(offset[0] if offset else 0),ry*sin(angle),z))+Vector(loc)
            verts.append(v)
            uv.append(((c+.46+.12*cos(angle))/len(colors),.5+.125*sin(angle)+.04*z))
    faces.append(tuple(reversed(range(first,first+n))))
    for j in range(len(profiles)-1):
        for i in range(n):
            a=first+j*n+i;b=first+j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    last=len(verts)-n
    faces.append(tuple(range(last,last+n)))
def ball(c,p,r,tilt=0,rx=0,n=16):
    x,y,z=r
    part(c,p,[(z*sin(t),x*cos(t),y*cos(t)) for t in [-1.52,-1.23,-.93,-.62,-.31,0,.31,.62,.93,1.23,1.52]],(rx,tilt,0),n)
def disc(c,p,r,h):
    part(c,p,[(-h,.92*r,.92*r),(-h*.6,r,r),(h*.6,r,r),(h,.92*r,.92*r)])
def eye(x,y,z,r):
    ball(ink,(x,y,z),(r,.62*r,1.22*r))
    ball(white,(x-.23*r,y-.5*r,z+.52*r),(.35*r,)*3,n=10)
def smile(y,z):
    for i in range(7):
        x=(i-3)*.035
        ball(ink,(x,y,z+3*x*x),(.029,.022,.023),n=8)
def captain():
    ball(navy,(0,0,.74),(.63,.51,.69))
    ball(ivory,(0,-.21,.69),(.49,.37,.54))
    for k in (-1,1):
        ball(gold,(k*.31,-.16,.135),(.29,.39,.135))
        ball(navy,(k*.58,0,.76),(.18,.31,.5),-.49*k)
    ball(red,(0,-.045,1.1),(.655,.565,.18))
    ball(red,(.54,-.27,.94),(.17,.13,.31),-.6)
    ball(navy,(0,0,1.53),(.775,.63,.66),n=28)
    for k in (-1,1):
        ball(ivory,(.25*k,-.395,1.51),(.398,.274,.434),.17*k)
        eye(.295*k,-.65,1.55,.106)
        ball(pink,(.458*k,-.609,1.405),(.098,.031,.051))
    ball(gold,(0,-.707,1.385),(.205,.189,.106))
    ball(orange,(0,-.678,1.316),(.15,.168,.061))
    # Gold edged naval bicorne and cockade.
    ball(ink,(0,.02,2.025),(.79,.66,.28))
    for k in (-1,1):
        ball(gold,(.373*k,-.294,2.143),(.62,.25,.264),.32*k)
        ball(ink,(.36*k,-.329,2.124),(.597,.248,.251),.32*k)
    ball(gold,(0,-.537,2.212),(.205,.059,.207))
    ball(ruby,(0,-.588,2.212),(.157,.042,.156))
    ball(sun,(0,-.627,2.212),(.095,.038,.105),n=8)
    ball(red,(.62,.02,2.415),(.115,.073,.359),.61)
def pinch():
    for k in (-1,1):
        for j in range(3):
            ball(ruby,(k*(.47+.092*j),-.34+.34*j,.27),(.144,.17,.35),-.57*k)
        ball(red,(k*.735,0,.71),(.433,.156,.159),-.65*k)
        ball(orange,(k*.95,-.045,.988),(.205,.237,.18))
        ball(red,(k*1.058,-.12,1.232),(.33,.31,.344))
        ball(red,(k*1.231,-.124,1.51),(.15,.216,.329),-.19*k)
        ball(red,(k*.895,-.127,1.452),(.13,.185,.213),.35*k)
        ball(orange,(k*1.139,-.394,1.311),(.109,.033,.082))
    ball(red,(0,0,.848),(.773,.602,.626),n=26)
    ball(orange,(0,-.15,.664),(.619,.51,.4))
    ball(blue,(0,0,1.233),(.69,.544,.185))
    ball(sky,(0,-.025,1.255),(.697,.547,.051))
    for k in (-1,1):
        ball(red,(.32*k,-.161,1.436),(.125,.136,.328),.2*k)
        ball(ivory,(.357*k,-.23,1.672),(.269,.247,.304))
        eye(.351*k,-.445,1.707,.156)
        ball(ruby,(k*.335,-.592,.884),(.107,.04,.055))
    smile(-.654,.802)
    ball(ivory,(0,-.536,1.258),(.112,.051,.108))
def skipper():
    for k in (-1,1):
        ball(gold,(k*.387,-.209,.128),(.351,.48,.127))
        ball(slate,(k*.457,.301,.801),(.202,.265,.561))
    ball(green,(0,0,.663),(.575,.51,.697))
    ball(mint,(0,-.214,.671),(.437,.382,.481))
    for k in (-1,1):
        ball(lime,(k*.563,-.17,.707),(.174,.236,.38),-.21*k)
    ball(gold,(0,0,1.025),(.656,.576,.156))
    ball(lime,(0,0,1.428),(.833,.642,.532),n=26)
    ball(mint,(0,-.305,1.318),(.703,.404,.337))
    for k in (-1,1):
        ball(lime,(k*.358,-.083,1.78),(.396,.383,.413))
        for c,r,y in [(ink,.363,-.402),(gold,.322,-.491),(aqua,.277,-.547),(sky,.246,-.591)]:
            ball(c,(k*.356,y,1.796),(r,.104,r))
        eye(k*.348,-.681,1.813,.115)
        ball(ivory,(k*.356-.125,-.682,1.943),(.046,.025,.06))
    smile(-.708,1.271)
    ball(ink,(0,-.529,1.797),(.12,.081,.079))
    disc(blue,(.797,-.054,1.88),.081,.555)
    disc(orange,(.797,-.054,2.393),.12,.087)
    ball(blue,(.729,-.256,1.397),(.089,.262,.111))
def inky():
    for i in range(8):
        t=tau*i/8+pi/8
        x,y=cos(t),sin(t)
        ball(purple,(.516*x,.516*y,.235),(.302,.299,.234))
        ball(lilac,(.683*x,.683*y,.291),(.249,.238,.218))
        ball(orchid,(.822*x,.822*y,.332),(.092,.092,.096))
    ball(lilac,(0,0,.961),(.743,.655,.731),n=26)
    for k in (-1,1):
        eye(k*.275,-.602,1.013,.115)
        ball(orchid,(k*.462,-.514,.857),(.11,.055,.062))
    ball(purple,(0,-.644,.811),(.16,.131,.148))
    ball(ink,(0,-.753,.813),(.088,.037,.081))
    disc(gold,(0,0,1.451),.903,.056)
    disc(indigo,(0,0,1.497),.948,.065)
    part(indigo,(0,0,1.51),[(0,.699,.677),(.27,.49,.5),(.51,.358,.352,-.048),(.74,.228,.22,-.181),(.89,.124,.12,-.392),(.85,.024,.022,-.641)])
    disc(aqua,(0,0,1.624),.629,.083)
    ball(gold,(-.642,0,2.33),(.119,.119,.119))
    for i in range(5):
        a=tau*i/5
        ball(sun,(.098*sin(a),-.666,1.66+.098*cos(a)),(.062,.04,.133),a,n=10)
    ball(gold,(0,-.698,1.66),(.099,.05,.101))

for i,make in enumerate((captain,pinch,skipper,inky)):
    verts=[];faces=[];uv=[]
    make()
    name=make.__name__
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.materials.append(mat)
    layer=mesh.uv_layers.new(name='Swatches')
    for loop in mesh.loops: layer.data[loop.index].uv=uv[loop.vertex_index]
    for poly in mesh.polygons:poly.use_smooth=True
    mesh.update()
    ob=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=ob
    ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,object_types={'MESH'},bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
    ob.location.x=(i-1.5)*3.2
    print(name,len(mesh.polygons))
bpy.ops.object.camera_add(location=(0,-16,6.6))
cam=bpy.context.object
cam.rotation_euler=(Vector((0,0,1.22))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=13.2
scene.camera=cam
for pos,power,size in [((-4,-5,7),950,6),((4,-3,5),550,5),((0,4,6),1050,5)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    light=bpy.context.object
    light.data.energy=power
    light.data.shape='DISK'
    light.data.size=size
    light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.use_denoising=True
scene.render.resolution_percentage=100
scene.render.resolution_x=1440
scene.render.resolution_y=390
scene.render.film_transparent=True
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGBA'
atlas.pack()
bpy.ops.object.select_all(action='DESELECT')
for ob in scene.objects:
    if ob.type=='MESH':ob.select_set(True)
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_perspective='CAMERA'
        area.spaces.active.shading.color_type='TEXTURE'
        area.spaces.active.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/CorsairCrew.blend'))

