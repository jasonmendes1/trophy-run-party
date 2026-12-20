"""Run from the original CorsairCrew_static.blend to regenerate the animated crew."""
from math import sin,cos,tau,pi,radians
from pathlib import Path
import bpy
from mathutils import Vector

scene=bpy.context.scene
root=Path(bpy.data.filepath).parent.parent
import sys
sys.path.insert(0, str(root/'Art'))
from crew_clearance import pose_limb
out =root/'Assets/models/crew'
(out/'anims').mkdir(exist_ok=True)
scene.render.fps=30
scene.frame_start=1
clips={'idle':90,'walk':18,'roll':33}

def rig_mesh(ob):
    # Every rounded part in build_crew has two polygon caps. Keep each rigid
    # shell intact and articulate the parts at their overlapping joints.
    caps=[f for f in ob.data.polygons if len(f.vertices)>4]
    groups=[(min(a.vertices),max(b.vertices)+1) for a,b in zip(caps[::2],caps[1::2])]
    assert groups[-1][1]==len(ob.data.vertices) and not ob.vertex_groups
    bones={}
    weights=['Body']*len(groups)
    def joint(name,pivot,parent='Body',parts=()):
        bones[name]=(pivot,parent)
        for i in parts: weights[i]=name
    joint('Hips',(0,0,0),None)
    joint('Body',(0,0,.49),'Hips')
    name=ob.name
    if name=='captain':
        joint('Head',(0,0,1.14),'Body',range(8,19))
        joint('Hat',(0,0,1.98),'Head',range(19,27))
        joint('Plume',(.47,0,2.24),'Hat',[27])
        joint('Scarf',(.47,-.25,1.09),'Body',[7])
    elif name=='skipper':
        joint('Head',(0,0,1.06),'Body',range(9,38))
        joint('Snorkel',(.77,-.08,1.42),'Head',[35,36,37])
    for side,k in enumerate((-1,1)):
        suffix='LR'[side]
        if name in ('captain','skipper'):
            joint('Foot'+suffix,(.32*k,0,.23),'Hips',[(2 if name=='captain' else 0)+side*2])
            joint('Arm'+suffix,(.47*k,0,.999),'Body',[(3+side*2 if name=='captain' else 6+side)])
        if name=='pinch':
            b=side*9
            for j in range(3):
                joint('Leg'+suffix+str(j),(k*(.41+.09*j),-.34+.34*j,.49),'Hips',[b+j])
            joint('Arm'+suffix,(.49*k,0,.59),'Body',[b+3,b+4])
            joint('Claw'+suffix,(.97*k,-.05,1),'Arm'+suffix,[b+5,b+6,b+8])
            joint('Pincer'+suffix,(.94*k,-.12,1.27),'Claw'+suffix,[b+7])
            joint('Eye'+suffix,(.29*k,-.12,1.27),'Body',range(22+5*side,26+5*side))
    if name=='inky':
        joint('Head',(0,0,.67),'Body',range(24,33))
        joint('Hat',(0,0,1.45),'Head',range(33,44))
        for i in range(8):
            a=tau*i/8+pi/8
            joint('Tentacle'+str(i),(.36*cos(a),.36*sin(a),.32),'Hips',range(i*3,i*3+3))
    data=bpy.data.armatures.new(name+'_skeleton')
    rig=bpy.data.objects.new('Armature',data)
    scene.collection.objects.link(rig)
    rig.show_in_front=True
    data.display_type='STICK'
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for key,(pivot,parent) in bones.items():
        bone=data.edit_bones.new(key)
        bone.head=pivot
        bone.tail=Vector(pivot)+Vector((0,.19,0))
        if parent: bone.parent=data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    for key in set(weights):
        vg=ob.vertex_groups.new(name=key)
        for (start,end),target in zip(groups,weights):
            if key==target: vg.add(list(range(start,end)),1,'REPLACE')
    assert all(len(v.groups)==1 for v in ob.data.vertices)
    mod=ob.modifiers.new('Crew skeleton','ARMATURE')
    mod.object=rig
    ob.parent=rig
    return rig

def perform(name,rig,clip,t):
    # Bone axes match Blender XYZ, facing -Y. Roll release at 0.42 s.
    def pose(b,x=0,y=0,z=0,dx=0,dy=0,dz=0):
        p=rig.pose.bones[b]
        pose_limb(p, name, x, y, z, dx, dy, dz)
    idle=clip=='idle'
    walk=clip=='walk'
    roll=clip=='roll'
    u=t*tau
    s,c=sin(u),cos(u)
    beat=sin(2*u)
    def pulse(a,b):
        return sin(pi*(t-a)/(b-a))**2 if a<t<b else 0
    wind=pulse(0,.37) if roll else 0
    toss=pulse(.25,.68) if roll else 0
    settle=pulse(.55,1) if roll else 0
    for bone in rig.pose.bones:pose(bone.name)
    if name=='captain':
        if idle:
            pose('Body',z=5*s,dz=.045*(1-c))
            pose('Head',-5*beat,5*s,14*sin(u+.4))
            pose('Hat',y=-4*beat)
        elif walk:
            pose('Body',8,-10*s,8*s,.093*s,0,.088*s*s)
            pose('Head',-7,7*s,-4*s)
            pose('Hat',4*beat,3*c)
        else:
            pose('Body',14*wind-17*toss,12*wind-10*toss,38*wind-36*toss,dz=-.13*wind+.15*toss)
            pose('Head',-22*toss,0,-20*wind+22*toss)
            pose('Hat',-16*toss+10*settle)
        pose('Plume',12*beat,14*s-24*toss)
        pose('Scarf',12*c,14*s+32*toss)
    if name=='skipper':
        if idle:
            pose('Body',4*beat,dz=.064*(1-c))
            pose('Head',-9*pulse(.1,.45),-10*pulse(.55,.95),-14*s)
        elif walk:
            pose('Body',7,-7*s,6*s,dz=.055*s*s)
            pose('Head',-6,5*s,-4*s)
        else:
            pose('Hips',dz=.39*toss)
            pose('Body',26*wind-16*toss+10*settle,dz=-.21*wind-.09*settle)
            pose('Head',-18*toss+6*settle)
        pose('Snorkel',8*beat,6*s+15*settle)
    for side,k in enumerate((-1,1)):
        suffix='LR'[side]
        if name in ('captain','skipper'):
            if idle: pose('Arm'+suffix,6*beat,-k*(10+9*s))
            if walk and name=='captain':
                pose('Foot'+suffix,26*k*s,dy=-.21*k*s,dz=.19*max(0,k*c))
                pose('Arm'+suffix,34*k*s,-k*(26+12*c))
            if walk and name=='skipper':
                pose('Foot'+suffix,22*k*s,dy=-.23*k*s,dz=.16*max(0,k*c))
                pose('Arm'+suffix,32*k*s,-k*(18+8*c))
            if roll:
                strength=(1 if k==1 else .27) if name=='captain' else .89
                pose('Arm'+suffix,(53*wind-152*toss+18*settle)*strength,-k*(24*wind+27*toss))
                pose('Foot'+suffix,-15*toss,dz=.05*toss)
        if name=='pinch':
            if idle:
                pose('Body',y=4*s,dz=.044*(1-c))
                pose('Eye'+suffix,6*beat,11*s)
                pose('Arm'+suffix,y=9*s)
                pose('Pincer'+suffix,y=k*(12-21*max(0,sin(3*u+k))))
            if walk:
                pose('Body',y=7*s,z=8*c,dx=.105*s,dz=.07*s*s)
                pose('Arm'+suffix,13*k*s,9*c)
                pose('Eye'+suffix,y=-8*s)
                for j in range(3):
                    a=u+j*pi*.66+side*pi
                    pose('Leg'+suffix+str(j),x=21*sin(a),dx=.12*sin(a),dz=.15*max(0,cos(a)))
            if roll:
                pose('Body',x=15*wind-20*toss,dz=-.12*wind+.16*toss)
                pose('Arm'+suffix,-22*wind,k*(46*wind-43*toss+14*settle))
                pose('Claw'+suffix,25*toss,-k*29*toss)
                pose('Pincer'+suffix,y=k*(-36*wind+21*toss-20*settle))
                pose('Eye'+suffix,y=k*13*wind)
    if name=='inky':
        if idle:
            pose('Body',z=12*s,dz=.082*(1-c))
            pose('Head',5*s,7*c)
            pose('Hat',y=5*beat)
        if walk:
            pose('Body',-9*c,11*s,14*c,dz=.12*(1-c))
            pose('Head',8*c,-7*s)
            pose('Hat',y=8*c)
        if roll:
            pose('Body',x=18*wind-12*toss,z=-30*wind+42*toss,dz=-.13*wind+.29*toss)
            pose('Head',-16*toss,9*settle)
            pose('Hat',y=-11*toss+10*settle,dz=.25*pulse(.4,.91))
        for i in range(8):
            a=tau*i/8+pi/8
            wave=sin(a*2+u)
            lift=12*(wave+1) if idle else 28*(1+wave) if walk else 58*toss+24*settle*cos(a)
            lift = min(45, lift)
            pose('Tentacle'+str(i),lift*sin(a),-lift*cos(a),wave*(9 if idle else 19),dy=.1*wave if walk else 0)

def export(path,animated):
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,
        object_types={'MESH','ARMATURE'} if not animated else {'ARMATURE'},
        bake_anim=animated,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,bake_anim_simplify_factor=0,
        add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')

for name in ['captain','pinch','skipper','inky']:
    ob=scene.objects[name]
    position=ob.location.copy()
    ob.location=(0,0,0)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    rig=rig_mesh(ob)
    bpy.context.view_layer.update()
    export(out/(name+'.fbx'),False)
    rig.animation_data_create()
    actions=[]
    for clip,count in clips.items():
        scene.frame_end=count+1
        rig.animation_data.action=None
        scene.frame_set(1)
        for i in range(count+1):
            perform(name,rig,clip,i/count)
            for bone in rig.pose.bones:
                for prop in ['location','rotation_euler']:
                    bone.keyframe_insert(data_path=prop,frame=i+1,group=bone.name)
        action=rig.animation_data.action
        action.name=name+'_'+clip
        action.use_fake_user=True
        actions.append(action)
        scene.frame_set(1)
        export(out/'anims'/(action.name+'.fbx'),True)
    rig.animation_data.action=actions[0]
    rig.name=name.title()+' Rig'
    rig.location=position
    scene.frame_set(1)
    print(name,len(rig.pose.bones),[a.name for a in actions])
scene.frame_end=90
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/CorsairCrew.blend'))
