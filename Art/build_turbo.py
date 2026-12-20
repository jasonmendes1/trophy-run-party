"""Run Blender -b --python Art/build_turbo.py. Bake the HUD pass and animated exhaust geometry."""
import bpy, math, random, json
from pathlib import Path
from math import sin,cos,tau
from mathutils import Vector
root=Path(__file__).resolve().parents[1]
out=root/'Assets/ui/karts/turbo'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
s=bpy.context.scene
s.frame_start=1
s.frame_end=18
s.render.fps=30
s.render.engine='CYCLES'
s.cycles.samples=2
s.cycles.use_denoising=False
s.render.resolution_x=1280
s.render.resolution_y=720
s.render.resolution_percentage=100
s.render.film_transparent=True
s.render.image_settings.color_mode='RGBA'
s.view_settings.view_transform='Standard'
bpy.ops.object.camera_add(location=(0,0,10))
cam=bpy.context.object
cam.data.type='ORTHO'
cam.data.ortho_scale=2
s.camera=cam
rng=random.Random(632)
def material(name,rgb):
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*rgb,1)
    m.use_nodes=True
    nodes=m.node_tree.nodes
    emit=nodes.new('ShaderNodeEmission')
    emit.inputs[0].default_value=(*rgb,1)
    m.node_tree.links.new(emit.outputs[0],nodes.get('Material Output').inputs[0])
    return m
palette=[material('Ice',(.88,1,1)),material('Ion',(.07,.84,1)),material('Indigo',(.12,.33,1)),material('Sun',(1,.66,.08))]
def mesh(name,verts,faces,mat):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    data.materials.append(palette[mat])
    obj=bpy.data.objects.new(name,data)
    s.collection.objects.link(obj)
    return obj
# Rails of tapered ink strokes fan out from an open vanishing point.
for i in range(84):
    a=tau*(i+rng.random())/84
    d=Vector((cos(a),sin(a)*.5625,0))
    d/=max(abs(d.x),abs(d.y)/.5625)
    w=rng.uniform(.001,.005) if i%7 else .009
    length=rng.uniform(.22,.58)
    offset=rng.random()
    strokes=[(0,0,0)]
    if i%6==0:strokes.append((.07,.017,1))
    for k,(dx,dy,c) in enumerate(strokes):
        o=mesh('Slipstream %02d'%i,[(0,0,0),(length*.83,-w,0),(length,0,0),(length*.72,w,0)],[(0,1,2,3)],(0 if k else rng.choice([0,0,0,1,1,2,3])))
        o.rotation_euler.z=math.atan2(d.y,d.x)
        for f in range(1,20):
            age=(offset+(f-1)/18*(2+i%2))%1
            r=.53+.69*age**1.5+dx
            o.location=d*r+Vector((-d.y*dy,d.x*dy,.001*(2*i+k)))
            o.scale=(.45+age, (.28 if k else 1)*sin(age*math.pi),1)
            o.keyframe_insert('location',frame=f)
            o.keyframe_insert('scale',frame=f)
# Closed, faceted flame tongues and detached sparks. Bake evaluated vertices
# in engine units; the renderer reuses the same topology for every frame.
plumes=[]
for i in range(15):
    a=tau*i/7
    spark=i>=8
    color=0 if i==0 else [1,2,1,3,1,2,1][(i-1)%7]
    verts=[(0,0,0)]+[(.27,cos(j*tau/6),sin(j*tau/6)) for j in range(6)]+[(1,0,0)]
    faces=[]
    for j in range(6):
        b=1+j;c=1+(j+1)%6
        faces.extend([(0,c,b),(7,b,c)])
    o=mesh('Jet %02d'%i,verts,faces,color)
    o.hide_render=True
    plumes.append(o)
    for f in range(1,20):
        phase=(f-1)/18
        t=tau*phase
        life=(i*.39+phase*2)%1
        radius=0 if i==0 else (9+14*life if spark else 5)
        o.location=(25+life*60 if spark else 0,radius*cos(a),radius*sin(a))
        o.rotation_euler=(t, -.19*sin(a) if i else .035*cos(3*t),.19*cos(a) if i else .04*sin(t*4))
        width=1.6*sin(math.pi*life) if spark else (7 if i==0 else 3.8)+.75*sin(t*3+i)
        o.scale=((18*sin(math.pi*life) if spark else (66 if i==0 else 39)+12*sin(t*4+i*2)),width,width)
        for key in ['location','rotation_euler','scale']:o.keyframe_insert(key,frame=f)
frames=[]
for f in range(1,19):
    s.frame_set(f)
    frames.append([round(x,3) for o in plumes for v in o.data.vertices for x in o.matrix_world@v.co])
tris=[x for i,o in enumerate(plumes) for p in o.data.polygons for x in [*(8*i+j for j in p.vertices),[0xffffff,0x24eeff,0x365aff,0xffbb27][palette.index(o.data.materials[0])]]]
(out/'jet.json').write_text(json.dumps(dict(Frames=frames,Triangles=tris),separators=(',',':')))
s.frame_set(1)
s.render.filepath=str(out/'rush_')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/Turbo.blend'))
bpy.ops.render.render(animation=True)
