"""Run in Blender background mode to build the Corsair Cove board stickers."""
from pathlib import Path
source=Path(__file__).with_name('build_items.py').read_text()
exec(source.split('d8=dice(8)')[0])
exec(source[source.index('bpy.ops.object.camera_add'):source.index('collection=[]')])
folder=assets/'ui/spaces'
folder.mkdir(exist_ok=True)
bpy.context.preferences.filepaths.save_version=0
s.render.resolution_x=s.render.resolution_y=256
s.cycles.samples=10
cam.location=(0,-8,1.3)
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
s.view_settings.view_transform='Standard'
for ob in s.objects:
    if ob.type=='LIGHT': ob.data.energy*=.62

# Ink silhouette around the complete render, including cutouts.
g=bpy.data.node_groups.new('Sticker edge','CompositorNodeTree')
s.compositing_node_group=g
g.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
def node(name,x,y):
    n=g.nodes.new(name)
    n.location=(x,y)
    return n
layer=node('CompositorNodeRLayers',0,0)
grow=node('CompositorNodeDilateErode',300,-180)
grow.inputs['Size'].default_value=7
mask=node('CompositorNodeSetAlpha',550,-180)
mask.inputs['Image'].default_value=(.004,.008,.035,1)
over=node('CompositorNodeAlphaOver',820,0)
out=node('NodeGroupOutput',1100,0)
link=g.links.new
link(layer.outputs['Alpha'],grow.inputs[0])
link(grow.outputs[0],mask.inputs['Alpha'])
link(mask.outputs[0],over.inputs['Background'])
link(layer.outputs['Image'],over.inputs['Foreground'])
link(over.outputs[0],out.inputs[0])

icons=[]
def icon(name,tilt=0,yaw=0):
    ob=merge(name)
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    ob.rotation_euler=(.08,tilt,yaw)
    bpy.context.view_layer.update()
    coords=[ob.matrix_world@v.co for v in ob.data.vertices]
    projected=[cam.matrix_world.inverted()@v for v in coords]
    lo,hi=[V([f(p[i] for p in projected) for i in range(3)]) for f in (min,max)]
    mid=(hi+lo)/2
    ob.location-=cam.matrix_world.to_3x3()@V((mid.x,mid.y,0))
    scale=2.36/max(hi.x-lo.x,hi.y-lo.y)
    ob.scale*=scale
    ob.location*=scale
    s.render.filepath=str(folder/(name+'.png'))
    bpy.ops.render.render(write_still=True)
    ob.hide_render=True
    icons.append(ob)

def plate(points,color,y=0,depth=.24,b=.045):
    n=len(points)
    verts=[(x,y+d,z) for d in (-depth/2,depth/2) for x,z in points]
    faces=[list(range(n)),list(reversed(range(n,2*n)))]
    faces.extend((i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n))
    mesh=bpy.data.meshes.new('Badge')
    mesh.from_pydata(verts,[],faces)
    ob=bpy.data.objects.new('Enamel',mesh)
    s.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    finish(color,b)

def letters(body,size,col,y=0):
    bpy.ops.object.text_add(location=(0,y,0),rotation=(pi/2,0,0))
    font=bpy.context.object.data
    font.body=body
    font.align_x='CENTER'
    font.align_y='CENTER'
    font.size=size
    font.extrude=.12
    font.bevel_depth=.047
    font.font=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf')
    finish(col)

# Gift parcel
box((0,0,-.2),(1.6,1.1,1.28),red,.13)
box((0,0,.36),(1.79,1.23,.37),ruby,.08)
box((0,0,-.15),(.39,1.27,1.48),sun,.05)
for k in [-1,1]:
    o=ring((.32*k,0,.77),.269,.107,gold)
    o.scale.x=1.28
    o.rotation_euler.y=-k*.48
ball((0,-.2,.65),(.25,)*3,sun)
icon('gift',-.12,.26)

letters('?',3.1,navy,.12)
letters('?',3.03,white,-.12)
icon('event',.12,.13)

for i in range(4):
    a=i*pi/2
    for k in (-1,1):
        t=a+k*.24
        o=ball((.6*sin(t),0,.6*cos(t)),(.24,.22,.44),green)
        o.rotation_euler.y=t
ball((0,-.25,0),(.227,)*3,sun)
icon('lucky',.72)

ball((0,0,.18),(.95,.56,.81),ivory)
box((0,0,-.51),(1.08,.64,.56),ivory,.13)
for k in (-1,1):
    ball((k*.365,-.48,.13),(.278,.15,.29),ink)
    box((k*.19,-.33,-.72),(.09,.08,.23),navy,.03)
plate([(-.15,-.4),(0,-.16),(.15,-.4)],ink,-.46,.13,.025)
icon('curse',-.12)

for k,col in [(1,sky),(-1,sun)]:
    plate([(x*k,z*k) for x,z in [(-.98,.15),(.22,.15),(.22,-.06),(1.03,.47),(.22,1),(.22,.76),(-.98,.76)]],col)
icon('swap',-.24)

def star(r):
    return [(sin(i*pi/5)*r*(.52 if i%2 else 1),cos(i*pi/5)*r*(.52 if i%2 else 1)) for i in range(10)]
plate(star(1.15),orange)
plate(star(.99),sun,-.145,.2)
icon('star',-.1,.12)

plate([(-.28,1.22),(.64,1.22),(.18,.36),(.81,.36),(-.48,-1.25),(-.17,-.28),(-.77,-.28)],red,.3)
letters('VS',1.53,navy,0)
letters('VS',1.51,white,-.19)
icon('battle',-.16)

box((0,0,-.32),(1.94,1.11,.88),leather,.12)
box((0,0,.46),(1.94,1.09,.73),ruby,.22)
for k in [-1,1]:
    box((.72*k,0,0),(.23,1.16,1.54),gold,.09)
box((0,0,.08),(2,1.21,.2),sun)
box((0,-.66,0),(.6,.21,.6),gold,.09)
ball((0,-.78,.04),(.13,.06,.145),ink)
box((0,-.78,-.1),(.11,.08,.21),ink)
icon('bank',-.09,.25)

for k in [-1,1]:
    start=len(pieces)
    plate([(-.17,-.54),(-.17,.92),(0,1.27),(.17,.92),(.17,-.54)],white)
    box((0,0,-.85),(.213,.22,.76),ruby)
    box((0,0,-.54),(.92,.33,.2),sun)
    ball((0,0,-1.18),(.18,)*3,gold)
    for o in pieces[start:]:
        rot=Matrix.Rotation(k*.76,4,'Y')
        o.location=rot@o.location+V((0,k*.2,0))
        o.rotation_euler.y=k*.76
icon('duel')

for k in [-1,1]:
    o=ball((.32*k,0,0),(.583,.34,1.017),red)
    o.rotation_euler.y=k*.69
ball((-.478,-.313,.433),(.157,.07,.131),pink)
box((.57,-.41,-.47),(.78,.21,.26),sun)
box((.57,-.41,-.47),(.26,.21,.78),sun)
icon('ally',-.06)

ball((0,0,0),(.91,.17,.91),indigo)
ring((0,0,0),.92,.13,sky)
for i in range(43):
    a=i*.215
    r=.026+.016*i
    ball((r*cos(a),-.2,r*sin(a)),(.062+.001*i,)*3,white if i<22 else orchid)
icon('warp',.22,.25)

box((-.83,0,0),(.17,.19,2.1),navy)
ball((-.83,0,1.03),(.17,)*3,sun)
for i in range(4):
    for j in range(3):
        box((-.56+.43*i,0,.79-.43*j),(.435,.21,.435),white if (i+j)%2 else ink,.025)
icon('start',.19)

box((0,0,-.18),(1.45,.52,1.51),slate,.13)
ball((0,0,.47),(.726,.26,.61),slate)
box((0,0,-.87),(1.88,.75,.35),navy,.09)
box((0,-.27,.1),(.22,.13,1.07),ivory)
box((0,-.27,.29),(.81,.13,.21),ivory)
icon('grave',.12)
for i,o in enumerate(icons):
    o.hide_render=False
    o.location+=V(((i%5-2)*3,0,(1-i//5)*3))
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/CoveSpaces.blend'))

