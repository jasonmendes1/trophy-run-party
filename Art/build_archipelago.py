"""Blender 5.3 -b --python Art/build_archipelago.py. World units are centimetres."""
import bpy, math, random, json
from pathlib import Path
from mathutils import Vector as V
from math import sin,cos,pi,tau,exp,atan2
root=Path(__file__).resolve().parents[1]
out=root/'Assets/ui/karts/circuit'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
rng=random.Random(137)
lap=19200
count=600
def resample(ctrl,n):
    dist=[0]
    for i,p in enumerate(ctrl):dist.append(dist[-1]+(ctrl[(i+1)%len(ctrl)]-p).length)
    result=[]
    j=0
    for i in range(n):
        d=dist[-1]*i/n
        while d>=dist[j+1]:j+=1
        result.append(ctrl[j].lerp(ctrl[(j+1)%len(ctrl)],(d-dist[j])/(dist[j+1]-dist[j])))
    return result,dist[-1]
ctrl=[V((x,y,0)) for x,y in [(0,-2100),(3550,-2100),(3550,220), (1100,220),(1100,2650),(-1200,2650),(-2250,900),(-4200,1600),(-4200,-2100),(-2300,-2100),(-1400,-1160),(-550,-2100)]]
raw,total=resample(ctrl,count)
weights=[(j,exp(-.5*(j/21)**2)) for j in range(-78,79)]
smooth=[sum((raw[(i+j)%count]*w for j,w in weights),V())/sum(w for j,w in weights) for i in range(count)]
path,total=resample(smooth,count)
path=[p*(lap/total) for p in path]
def tangent(i):return (path[(i+1)%count]-path[(i-1)%count]).normalized()
# Cross sections are sampled by the host and the game renderer alike.
up=V((0,0,1))
def left(t):return V((-t.y,t.x,0)).normalized()
cuts=[(60,148),(356,448)]
jumps=[(27,15),(275,22),(481,17)]
pads=[(13,-150),(106,-140),(168,135),(222,-135),(259,135),(308,-158),(390,-135),(466,140),(543,-145)]
def height(i):
    a=tau*i/count
    return 232-106*cos(3*a)+68*sin(5*a)+36*sin(7*a)
def rise(i):
    for lip,span in jumps:
        if lip-10<=i<=lip:return 98*((i-lip+10)/10)**1.5
    return 0
def at(i,y=0,z=0):
    i%=count
    return path[i]+left(tangent(i))*y+up*(height(i)+rise(i)+z)
def fork(i):
    return next(((a,b) for a,b in cuts if a<=i<=b),None)
# Each narrow viaduct cuts across a peninsula. Lane 184 follows its spine.
def bridge(i):
    a,b=fork(i)
    t=(i-a)/(b-a)
    p=at(a,184);q=at(b,184)
    chord=(p-q).length
    A=p+tangent(a)*chord*.38
    B=q-tangent(b)*chord*.38
    v=p*(1-t)**3+3*A*t*(1-t)**2+3*B*t*t*(1-t)+q*t**3
    v.z=height(i)+180*sin(pi*t)**2
    return v
def side(i,y=184,z=0):
    a,b=fork(i)
    f=tangent(i) if i in (a,b) else (bridge(i+1)-bridge(i-1)).normalized()
    return bridge(i)+left(f)*(y-184)+up*z
def xyz(p):return [round(x,2) for x in p]
def route(i):
    return xyz(at(i))+xyz(left(tangent(i))*320)+(xyz(side(i))+xyz(side(i,504)-side(i)) if fork(i) else [0]*6)
# Jump distances, boost panels and collectible rows are all in sample units.
data=dict(Rows=[route(i) for i in range(count)],Cuts=cuts,Jumps=jumps,Pads=pads,Boxes=[8,159,208,252,322,456,526,570])
(out/'route.json').write_text(json.dumps(data,separators=(',',':')))
# Blender mesh and baked vertex colour export.
verts=[];faces=[];colors=[]
def poly(points,c):
    k=len(verts)
    verts.extend(points)
    faces.append(tuple(range(k,k+len(points))))
    colors.append(c)
def beam(p,q,w,h,c):
    d=(q-p).normalized()
    l=left(d)*w/2 if abs(d.z)<.999 else V((w/2,0,0))
    u=d.cross(l).normalized()*h/2
    v=[p-l-u,p+l-u,p+l+u,p-l+u]
    r=[a+q-p for a in v]
    for j in range(4):poly([v[j-1],v[j],r[j],r[j-1]],c)
    poly(v[::-1],c);poly(r,c)
def cone(p,r,R,h,c,n=10):
    ring=[V((cos(tau*j/n),sin(tau*j/n),0)) for j in range(n)]
    base=[p+d*r for d in ring];top=[p+d*R+up*h for d in ring]
    for j in range(n):poly([base[j-1],base[j],top[j],top[j-1]],c)
    poly(top,c)
def span(fn,i,r,l,z,c):
    poly([fn(i,r,z),fn(i+1,r,z),fn(i+1,l,z),fn(i,l,z)],c)
cream=0xffefc6;navy=0x172b49;red=0xf04e39;gold=0xffb629;mint=0x32f5ce;wood=0x8e452c
def arrow(f,i,y,w,c):
    for sign in (-1,1):
        poly([f(i,y+sign*w,5),f(i+1,y+sign*w,5),f(i+2,y,5),f(i+1,y,5)][::-sign],c)
def road(f,i,r,l,short=False):
    launch=any(j-10<=i<j for j,n in jumps)
    deck=short or 180<=i<250 or 510<i<565
    surface=(0xbe663b,0xce784b)[i%2] if deck else 0x434658
    if launch:surface=0xff6a24 if i%2 else 0xff8629
    span(f,i,r,l,0,surface)
    for y,sg in [(r,1),(l,-1)]:
        edge=mint if short else cream if i%6<3 else red
        span(f,i,min(y,y+sg*20),max(y,y+sg*20),1,edge)
        span(f,i,min(y+sg*24,y+sg*30),max(y+sg*24,y+sg*30),1,gold if short else cream)
        p=f(i,y);q=f(i+1,y)
        poly([p,q,q-up*48,p-up*48][::sg],wood if deck else navy)
        beam(p+up*11,q+up*11,10,19,edge)
        if i%7==0:
            cone(p-up*(p.z+32),17,14,p.z+68,wood,7)
            cone(p+up*33,16,16,7,gold,7)
    if any(i==j+n-4 for j,n in jumps):
        for y in [-315,315]:
            cone(f(i,y),16,10,208,navy)
            for k in range(3):cone(f(i,y,92+k*38),14,14,22,mint)
            cone(f(i,y,208),24,2,33,gold)
    if launch and i%3==0:
        for y in [-194,0,194]:arrow(f,i,y,72,cream)
    if short and i%9==0:arrow(f,i,184,88,mint)
    if not short and not launch and i%6<3:span(f,i,-128,-121,1,cream)
for i in range(count):
    if any(j<=i<j+n-4 for j,n in jumps):continue
    short=next(((a,b) for a,b in cuts if a<=i<b),None)
    road(at,i,-328,40 if short else 328)
    if short:road(side,i,40,328,True)
    if i in [0,1]:
        for j in range(-8,8):span(at,i,j*38,j*38+38,3,cream if (j+i)%2 else navy)
    for start,y in pads:
        if start-2<=i<=start+2:span(at,i,y-87,y+87,3,0x04c9c4)
        if i in (start-2,start):arrow(at,i,y,70,cream)
    for a,b in cuts:
        if a-14<=i<a:
            span(at,i,45,300,3,0x008e87)
            if (a-i)%3==0:arrow(at,i,175,96,mint)
        if i==a:
            for y in (41,326):cone(at(i,y),13,10,288,navy)
            beam(at(i,41,278),at(i,326,278),25,28,mint)
            for k in range(3):beam(at(i,106+k*74,290),at(i,128+k*74,265),27,16,gold)
    if i%9==0:
        # directional pennants
        delta=tangent(i-6).cross(tangent(i+6)).z
        if abs(delta)>.28:
            sign=1 if delta>0 else -1
            q=at(i,-sign*355,107)
            cone(q-up*115,7,6,115,wood,6)
            d=left(tangent(i))*sign
            beam(q-d*68,q+d*68,14,89,navy)
            for k in [-40,15]:
                for z in [-1,1]:beam(q+d*k+up*(z*31)-tangent(i)*10,q+d*(k+33)-tangent(i)*10,11,14,gold)
def palm(p,h):
    t=p+V((h*.14,0,h))
    beam(p,t,16,19,wood)
    for k in range(8):
        a=tau*k/8
        d=V((cos(a),sin(a),0))
        v=t+d*h*.34+up*(30 if k%2 else 13)
        w=left(d)*h*.105
        tip=t+d*h*.66-up*(h*.22 if k%2 else 8)
        for sign,c in [(1,0x3aa948),(-1,0x82cc43)]:
            poly([t,v+w*sign,tip,v+up*15][::-sign],c)
            poly([t,v+w*sign,tip,v+up*15][::sign],c)
def tower(p,h):
    for k in range(7):
        cone(p+up*h*k/7,122-k*8,114-k*8,h/7,red if k%2 else cream,14)
    cone(p+up*h,112,112,24,navy,14)
    cone(p+up*(h+24),63,63,88,0xffd24d)
    for j in range(8):cone(p+up*(h+24)+V((cos(j*pi/4)*63,sin(j*pi/4)*63,0)),5,5,90,navy,6)
    cone(p+up*(h+112),113,9,83,red)
    cone(p+up*(h+195),7,6,90,wood)
    poly([p+up*(h+280),p+up*(h+213),p+V((140,0,h+242))],mint)
def island(x,y,r,h,light=False):
    p=V((x,y,-60))
    cone(p,r*1.24,r*1.15,66,0x45e1cf)
    cone(p,r*1.05,r*.87,96,0xffcd80)
    if h>45:
        cone(p+up*96,r*.77,r*.64,h,0x854639,9)
        cone(p+up*(96+h),r*.69,r*.68,32,0xd66c39,9)
        cone(p+up*(128+h),r*.68,r*.61,18,0x69c443,9)
    t=p+up*(146+h if h>45 else 96)
    if light:tower(t,610)
    else:
        palm(t,rng.uniform(185,350))
        if r>200:palm(t+V((r*.47,45,0)),155)
# ocean and whitecaps
poly([V((x,y,0)) for x,y in [(-15000,-15000),(15000,-15000),(15000,15000),(-15000,15000)]],0x047faf)
for k in range(1450):
    p=V((rng.uniform(-7500,7500),rng.uniform(-6500,6500),1))
    v=V((rng.uniform(23,160),0,0))
    poly([p,p+v,p+v*.54+V((0,10,0))],rng.choice([0x4ad8e9,0x18b7c8,0x74e9ee]))
for k in range(30):
    a=tau*k/30
    island(6100*cos(a),5100*sin(a),rng.uniform(385,803),rng.uniform(290,1260),k%7==0)
for k in range(0,600,18):
    p=at(k,rng.choice([-1,1])*rng.uniform(715,950))
    if min((p-q).xy.length for q in path)<650:continue
    if min((p-bridge(i)).xy.length for a,b in cuts for i in range(a,b,4))<492:continue
    island(p.x,p.y,rng.uniform(150,264),rng.choice([0,105,187]),k in [0,180,360,540])
island(-480,20,525,230,True)
def sailboat(p,s):
    def v(x,y,z):return p+V((x,y,z))*s
    beam(v(0,-195,26),v(0,195,26),145*s,71*s,wood)
    beam(v(0,-202,60),v(0,202,60),154*s,13*s,gold)
    beam(v(0,0,45),v(0,0,455),14*s,14*s,wood)
    for j in range(2):
        z=120+j*149;w=146-j*26
        beam(v(-w,0,z+120),v(w,0,z+120),10*s,10*s,wood)
        for k in range(6):
            def sail(n,h):return v((n-3)*w/3,36*sin(n*pi/6),z+h)
            face=[sail(k,0),sail(k+1,0),sail(k+1,118),sail(k,118)]
            for f in [face,face[::-1]]:poly(f,red if k%2 else cream)
    for j in [-1,1]:poly([v(0,0,455),v(0,0,395),v(130,0,425)][::j],navy)
for x,y,k in [(420,-570,1.3),(-1790,-440,1.1),(2390,1570,1.6),(-4870,-590,1.3),(1670,-2980,1.4)]:sailboat(V((x,y,0)),k)
# Regatta start gantry and three sets of gate flags
for i in [0,193,338,524]:
    for sgn in [-1,1]:
        p=at(i,sgn*335)
        cone(p,20,14,353,navy)
        cone(p+up*350,26,2,58,gold)
    for j in range(-9,9):
        a=at(i,j*37,300);b=at(i,(j+1)*37,300)
        if i==0:
            for k in range(2):beam(a+up*k*35,b+up*k*35,29,35,cream if (j+k)%2 else navy)
        else:
            beam(a,b,5,5,wood)
            face=[a,b,(a+b)*.5-up*45]
            for f in (face,face[::-1]):poly(f,[gold,red,mint][j%3])
# Skull Rock, viewed from the final boardwalk.
gate=550
origin=at(gate)
forward=tangent(gate)
across=left(forward)
def g(x,y,z):return origin+across*x+forward*y+up*z
def oval(x,y,z,w,d,h,c):
    rings=[]
    for j in range(9):
        a=(j-4)*pi/8
        ring=[g(x+w*cos(a)*cos(k*tau/16),y+d*cos(a)*sin(k*tau/16),z+h*sin(a)) for k in range(16)]
        if rings:
            prev=rings[-1]
            for k in range(16):poly([prev[k-1],prev[k],ring[k],ring[k-1]],c)
        rings.append(ring)
for sign in [-1,1]:
    p=g(sign*503,0,0)
    cone(V((p.x,p.y,0)),231,150,p.z+460,0x714347,9)
    cone(p+up*435,181,160,52,0xb35e43)
    palm(p+up*487,225)
    for k in [-1,1]:
        beam(g(sign*180,-4,552+k*72),g(sign*435,0,547+k*139),41,41,cream)
        oval(sign*435,0,547+k*139,41,36,36,cream)
oval(0,0,590,299,163,232,0xffdb94)
for k in range(-3,4):beam(g(k*52,0,313),g(k*52,0,450),46,115,cream)
for sign in [-1,1]:
    oval(sign*110,-143,576,77,34,81,navy)
    oval(sign*110,-173,580,23,11,32,0xff9d19)
oval(0,-153,467,28,21,32,navy)
oval(0,0,735,306,181,68,red)
oval(0,0,775,254,157,87,red)
oval(-282,0,718,66,55,62,red)
mesh=bpy.data.meshes.new('Regatta')
mesh.from_pydata(verts,[],faces)
mesh.update()
obj=bpy.data.objects.new('Corsair Archipelago',mesh)
bpy.context.scene.collection.objects.link(obj)
palette={}
for p,c in zip(mesh.polygons,colors):
    if c not in palette:
        m=bpy.data.materials.new('%06x'%c)
        m.diffuse_color=tuple((((c>>shift)&255)/255)**2.2 for shift in (16,8,0))+(1,)
        palette[c]=len(mesh.materials)
        mesh.materials.append(m)
    p.material_index=palette[c]
mesh.calc_loop_triangles()
points=[];index={};triangles=[]
for t in mesh.loop_triangles:
    for i in t.vertices:
        key=tuple(xyz(mesh.vertices[i].co))
        if key not in index:index[key]=len(points)//3;points.extend(key)
        triangles.append(index[key])
    triangles.append(colors[t.polygon_index])
(out/'islands.json').write_text(json.dumps(dict(Points=points,Faces=triangles),separators=(',',':')))
for a,b in cuts:
    print('cut ratio',sum((bridge(i+1)-bridge(i)).length for i in range(a,b))/((b-a)*32))
print('BAKE',len(points)//3,len(triangles)//4)
s=bpy.context.scene
s.render.engine='BLENDER_WORKBENCH'
s.display.shading.color_type='MATERIAL'
s.display.shading.light='STUDIO'
s.display.shading.show_cavity=True
s.display.shading.cavity_type='WORLD'
s.display.shading.show_specular_highlight=False
bpy.ops.object.camera_add(location=(0,-4300,11200))
cam=bpy.context.object;s.camera=cam
cam.rotation_euler=(V((-310,200,0))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=9500;cam.data.clip_end=35000
s.render.resolution_x=1200;s.render.resolution_y=820;s.render.resolution_percentage=100
s.view_settings.view_transform='Standard'
s.render.filepath=str(root/'Art/Archipelago.png')
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        a.spaces.active.clip_end=40000
        a.spaces.active.region_3d.view_distance=8400
        a.spaces.active.shading.color_type='MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/Archipelago.blend'))
bpy.ops.render.render(write_still=True)
