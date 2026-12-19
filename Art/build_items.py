import bpy,math,os
from pathlib import Path
from mathutils import Vector,Matrix
from math import pi,cos,sin,tau
root=Path(__file__).resolve().parents[1]
assets=root/'Assets'
s=bpy.context.scene
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
V=Vector
ink,ivory,gold,red,navy,blue,sky,white,orange,ruby,pink,green,lime,mint,purple,lilac,orchid,indigo,leather,aqua,slate,sun=range(22)
tex=bpy.data.images.load(str(assets/'models/crew/crew.png'))
tex.pack()
mat=bpy.data.materials.new('DiceEnamel')
mat.use_nodes=True
nodes=mat.node_tree.nodes
image=nodes.new('ShaderNodeTexImage')
image.image=tex
bs=nodes.get('Principled BSDF')
bs.inputs['Roughness'].default_value=.31
mat.node_tree.links.new(image.outputs['Color'],bs.inputs['Base Color'])
pieces=[]
def finish(color,bevel=0,smooth=False):
    o=bpy.context.object
    if o.type!='MESH':bpy.ops.object.convert(target='MESH')
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        b=o.modifiers.new('Soft rim','BEVEL')
        b.width=bevel;b.segments=3
        bpy.ops.object.modifier_apply(modifier=b.name)
    if smooth:bpy.ops.object.shade_smooth()
    o.data.materials.clear()
    o.data.materials.append(mat)
    layer=o.data.uv_layers.active or o.data.uv_layers.new()
    for loop in o.data.loops:
        v=o.data.vertices[loop.vertex_index].co
        layer.data[loop.index].uv=((color+.5+.044*v.x)/22,.5+.05*v.z)
    pieces.append(o)
    return o
def ball(p,r,c):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14,location=p)
    bpy.context.object.scale=r
    return finish(c,0,True)
def box(p,d,c,b=.05):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    bpy.context.object.dimensions=d
    return finish(c,b)
def ring(p,r,w,c):
    bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=w,location=p,rotation=(pi/2,0,0))
    return finish(c,0,True)
def disc(p,r,h,c):
    bpy.ops.mesh.primitive_cylinder_add(vertices=40,radius=r,depth=h,location=p)
    return finish(c,.04)
def merge(name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in pieces:o.select_set(True)
    bpy.context.view_layer.objects.active=pieces[0]
    bpy.ops.object.join()
    ob=bpy.context.object
    ob.name=name
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    pieces.clear()
    return ob
Z=V((0,0,1))
def face(n,i,count):
    n=V(n).normalized()
    up=Z if abs(n.z)<.99 else V((0,1,0))
    right=up.cross(n).normalized()
    up=n.cross(right)
    distance=1 if count==6 else 1/math.sqrt(3)
    p=n*(distance+.003)
    if count==6:coords=[(-.78,-.78),(.78,-.78),(.78,.78),(-.78,.78)]
    else:
        verts=[V((n.x*math.sqrt(3),0,0)),V((0,n.y*math.sqrt(3),0)),V((0,0,n.z*math.sqrt(3)))]
        coords=[(v.dot(right)*.85,v.dot(up)*.85) for v in verts]
        coords.sort(key=lambda q:math.atan2(q[1],q[0]))
    def panel(scale,d,col):
        me=bpy.data.meshes.new("Enamel")
        me.from_pydata([p+scale*(right*x+up*y)+n*d for x,y in coords],[],[list(range(len(coords)))])
        obj=bpy.data.objects.new("Face",me)
        s.collection.objects.link(obj)
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True);bpy.context.view_layer.objects.active=obj
        finish(col)
    panel(1,0,ink)
    panel(.94,.006,(blue if i%2 else navy) if count==8 else (red if i%2 else ruby))
    bpy.ops.object.text_add(location=p+n*.016-up*(.07 if count==8 else 0))
    t=bpy.context.object
    t.rotation_euler=Matrix((right,up,n)).transposed().to_euler()
    t.data.body=str(i)
    t.data.align_x='CENTER';t.data.align_y='CENTER'
    t.data.size=.76 if count==8 else 1.55
    t.data.extrude=.01;t.data.bevel_depth=.012
    t.data.resolution_u=4
    finish(white)
def dice(count):
    if count==6:
        box((0,0,0),(2,2,2),gold,.17)
        normals=[(0,-1,0),(1,0,0),(0,0,1),(0,0,-1),(-1,0,0),(0,1,0)]
    else:
        me=bpy.data.meshes.new('Octahedron')
        points=[(1,0,0),(0,1,0),(-1,0,0),(0,-1,0),(0,0,1),(0,0,-1)]
        me.from_pydata(points,[],[(i,(i+1)%4,4) for i in range(4)]+[((i+1)%4,i,5) for i in range(4)])
        ob=bpy.data.objects.new("Octahedron",me)
        s.collection.objects.link(ob)
        bpy.ops.object.select_all(action='DESELECT')
        ob.select_set(True);bpy.context.view_layer.objects.active=ob
        finish(gold,.045)
        normals=[(1,-1,1),(1,1,1),(-1,1,1),(-1,-1,1),(1,1,-1),(1,-1,-1),(-1,-1,-1),(-1,1,-1)]
    for i,n in enumerate(normals):face(n,i+1,count)
    ob=merge('d'+str(count))
    bpy.ops.export_scene.fbx(filepath=str(assets/'models/dice'/(ob.name+'.fbx')),use_selection=True,bake_anim=False,path_mode='STRIP')
    return ob
d8=dice(8)
d6=dice(6)
bpy.ops.object.camera_add(location=(0,-8,3))
cam=bpy.context.object
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=2.7
s.camera=cam
for pos,w in [((-3,-4,5),550),((4,-3,1),260),((2,2,4),600)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    light=bpy.context.object
    light.data.energy=w;light.data.size=4
    light.rotation_euler=(-light.location).to_track_quat('-Z','Y').to_euler()
s.render.engine='CYCLES'
s.cycles.samples=6
s.render.film_transparent=True
s.render.resolution_x=s.render.resolution_y=224
s.render.resolution_percentage=100
s.render.image_settings.color_mode='RGBA'
collection=[]
def render(name,*obs):
    for ob in s.objects:
        if ob.type=='MESH':ob.hide_render=ob not in obs
    s.render.filepath=str(assets/'ui/items'/(name+'.png'))
    bpy.ops.render.render(write_still=True)
    collection.extend(obs)
d8.rotation_euler=(.3,0,-.7)
render('roll',d8)
d6.scale=(.54,)*3;d6.location=(-.46,0,.4);d6.rotation_euler=(.16,-.24,.39)
other=d6.copy();s.collection.objects.link(other)
other.location=(.46,-.4,-.31);other.rotation_euler=(.03,.22,-.45)
render('doubledice',d6,other)
# Horseshoe magnet, silver terminals, polished gold stripe
for i in range(25):
    a=pi+i*pi/24
    ball((.68*cos(a),0,.68*sin(a)),(.27,)*3,red)
for k in [-1,1]:
    box((.68*k,0,.27),(.54,.54,.67),red,.095)
    box((.68*k,0,.59),(.55,.55,.13),gold)
    box((.68*k,0,.82),(.54,.54,.38),ivory,.075)
o=merge("magnet");o.rotation_euler.y=.37
render('magnet',o)
# Gold cuff and jewel
box((0,0,-.69),(1.24,.78,.45),navy,.15)
box((0,0,-.53),(1.31,.86,.16),gold)
ball((0,0,-.09),(.666,.399,.68),ivory)
for i in range(4):
    ball(((i-1.5)*.321,0,.603-abs(i-1.3)*.10),(.19,.25,.49),ivory)
o=ball((-.637,-.17,.085),(.241,.267,.518),ivory);o.rotation_euler.y=-.67
ball((0,-.428,-.648),(.214,.1,.211),gold)
ball((0,-.49,-.648),(.157,.1,.158),aqua)
o=merge("swapglove");o.rotation_euler=(.13,.205,-.25)
render('swapglove',o)
disc((0,0,-.35),1,.38,ink);disc((0,0,-.089),.98,.18,red)
disc((0,0,.05),.86,.19,slate);disc((0,0,.24),.536,.23,ruby)
ball((0,0,.333),(.49,.49,.28),red)
for i in range(8):
    a=tau*i/8
    ball((cos(a)*.716,sin(a)*.716,.154),(.095,)*3,sun)
o=merge("landmine");o.rotation_euler=(.19,-.15,0)
render('landmine',o)
ball((0,0,0),(.807,.157,.95),indigo)
ring((0,0,0),.878,.16,purple)
ring((0,-.124,0),.807,.064,sky)
for i in range(55):
    a=i*.242;r=.057+.011*i
    ball((cos(a)*r,-.2,sin(a)*r),(.047+.0007*i,)*3,orchid if i<32 else lilac)
for i in range(5):
    a=tau*i/5
    ball((cos(a)*.9,-.15,sin(a)*.9),(.115,)*3,gold)
o=merge("warpportal");o.rotation_euler=(.3,0,.36)
render('warpportal',o)
ball((0,0,0),(.94,.202,.94),gold);ring((0,-.145,0),.799,.083,sun)
box((0,-.21,0),(.465,.11,.874),sun,.045)
o=merge('coin');o.rotation_euler=(.26,0,.24)
render('coin',o)
for k in [-1,1]:
    o=ball((.32*k,0,0),(.583,.34,1.017),red);o.rotation_euler.y=k*.69
ball((-.478,-.313,.433),(.157,.07,.131),pink)
render('heart',merge('heart'))
for k in [-1,1]:ring((.6*k,0,.338),.374,.099,gold)
disc((0,0,-.806),.615,.255,ink)
disc((0,0,-.615),.497,.141,gold)
disc((0,0,-.388),.167,.458,gold)
ball((0,0,.333),(.704,.705,.766),gold)
disc((0,0,.859),.729,.166,sun)
disc((0,0,.95),.626,.043,orange)
render('trophy',merge('trophy'))
for i,o in enumerate(collection):
    o.hide_render=False
    o.location.x+=3*(i%4-1.5);o.location.z+=3*(1-i//4)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/CoveItems.blend'))

