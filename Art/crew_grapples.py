"""Blender -b Art/CorsairCrew.blend -P Art/crew_grapples.py"""
from math import sin, cos, radians, tau, pi
from pathlib import Path
import bpy
from mathutils import Vector, Quaternion, Euler

scene=bpy.context.scene
root=Path(bpy.data.filepath).parent.parent
out=root/'Assets/models/crew/anims'
clips={'reach':7, 'reach_ready':24, 'grapple':24, 'struggle':20, 'break_free':13}
scene.render.fps=30
scene.frame_start=1

def smooth(x):
    x=max(0,min(1,x))
    return x*x*(3-2*x)

def pose(rig,name,clip,t):
    def bone(key,x=0,y=0,z=0,offset=(0,0,0),stretch=(1,1,1),rotation=None):
        b=rig.pose.bones.get(key)
        if b is None: return
        b.rotation_mode='QUATERNION'
        b.rotation_quaternion=rotation if rotation is not None else Euler(tuple(map(radians,(x,y,z)))).to_quaternion()
        b.location=offset
        b.scale=stretch
    for b in rig.pose.bones: bone(b.name)
    u=t*tau
    wave=sin(u)
    beat=sin(2*u)
    grip=clip=='grapple'
    fight=clip=='struggle'
    escape=clip=='break_free'
    reaching=clip in ('reach','reach_ready','grapple')
    sweep=smooth((t-.08)/.76) if clip=='reach' else float(reaching)
    cock=sin(pi*min(t/.43,1))**2 if clip=='reach' else 0
    open_arms=(1-smooth((t-.53)/.47)) if clip=='reach' else 0
    pop=sin(pi*min(t/.7,1)) if escape else 0
    squash=sin(pi*max(0,(t-.52)/.48))**2 if escape else 0
    effort=1 if fight else (1-smooth(t/.46)) if escape else 0
    tug=.5-.5*cos(u) if grip else 0
    breath=.5-.5*cos(2*u)
    tilt=wave*(10*effort+3*sweep)
    pitch=12*sweep-14*tug-10*cock+effort*(10+11*beat)-21*pop+14*squash
    twist=effort*24*wave+4*beat*sweep+13*pop
    down=.085*sweep+.065*tug+.12*cock+.14*squash
    bone('Hips',offset=(.045*wave*effort,0,.2*pop))
    bone('Body',pitch,tilt,twist,(0,-.09*sweep,-down+.06*breath*(effort+.55*sweep)))
    bone('Head',-pitch*.76-9*effort*cos(u),-tilt*.54,-twist*.7+12*effort*beat)
    bone('Hat',9*beat*effort+8*pop,tilt*.8,offset=(0,0,.09*effort*breath+.12*pop))
    bone('Snorkel',18*beat*effort,tilt*1.5)
    bone('Scarf',22*beat,24*wave)
    bone('Plume',18*wave,12*beat+23*pop)
    for k,side in [(-1,'L'),(1,'R')]:
        kick=max(0,k*wave)
        step=effort*kick
        bone('Foot'+side,37*k*wave*effort-20*pop-10*k*sweep,0,k*14*sweep,
             (k*(.085*sweep+.045*effort),k*(.145*sweep+.19*wave*effort),.21*step+.07*pop))
        if name in ('captain','skipper'):
            # Both flippers pivot out around the belly, then cup the opponent.
            forward=Vector((.12*k,-1,.16+.22*tug+.065*k*wave))
            rest=Vector((k*.10,-.17 if name=='skipper' else 0,-.62))
            aim=rest.rotation_difference(forward)
            rot=Quaternion().slerp(aim,sweep)
            if not reaching:
                rot=Euler((radians(-effort*(62+64*k*wave)-88*pop),radians(-k*(effort*(45+22*beat)+62*pop)),0),'YXZ').to_quaternion()
            bone('Arm'+side,offset=(k*(.06*sweep+.16*open_arms*sweep+.08*effort),-.12*sweep+.09*cock,.025*k*wave*sweep),
                 stretch=(1,1,1+.63*sweep+.09*tug),rotation=rot)
        elif name=='pinch':
            bone('Arm'+side,42*sweep+effort*(15+42*k*wave)-23*pop,
                 k*(-8*sweep-25*pop+19*beat*effort),-k*48*sweep,
                 (k*(.12*open_arms*sweep+.035),-.17*sweep,.13*sweep+.09*step))
            bone('Claw'+side,14*sweep-22*effort*beat, k*(8*wave*effort-18*sweep),-k*11*sweep)
            bone('Pincer'+side,y=k*((-32 if grip else 19)*sweep+13*effort*beat+5*wave*sweep))
            bone('Eye'+side,-pitch*.75,12*k*effort*beat)
            for j in range(3):
                cycle=sin(2*u+j*2.09+k*pi*.5)
                bone('Leg'+side+str(j),x=26*cycle*effort,offset=(k*.075*sweep,.09*effort*cycle,.11*max(0,cycle)*effort))
    if name=='inky':
        for i in range(8):
            a=tau*i/8+pi/8
            ripple=sin(u*2+i*pi*.5)
            if reaching and i in (5,6):
                k=-1 if i==5 else 1
                bone('Tentacle'+str(i),-51*sweep+4*ripple*sweep,0,k*(4+9*open_arms)*sweep,
                     (k*.12*sweep,-.21*sweep,.08*sweep), (1,1+1.05*sweep+.1*tug,1))
            else:
                lift=effort*(41+36*ripple)+pop*64+sweep*(9+7*ripple)
                bone('Tentacle'+str(i),lift*sin(a),-lift*cos(a),effort*22*ripple,
                     (0,.05*ripple*effort,.05*max(0,ripple)*effort))

for name in ['captain','skipper','inky','pinch']:
    rig=scene.objects[name].parent
    original=rig.name
    position=rig.location.copy()
    rig.name='Armature'
    rig.location=(0,0,0)
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    bpy.context.view_layer.objects.active=rig
    for clip,count in clips.items():
        scene.frame_end=count+1
        rig.animation_data.action=None
        scene.frame_set(1)
        for i in range(count+1):
            pose(rig,name,clip,i/count)
            for b in rig.pose.bones:
                for prop in ['location','rotation_quaternion','scale']:
                    b.keyframe_insert(data_path=prop,frame=i+1,group=b.name)
        action=rig.animation_data.action
        action.name=name+'_'+clip
        action.use_fake_user=True
        scene.frame_set(1)
        bpy.ops.export_scene.fbx(filepath=str(out/(action.name+'.fbx')),use_selection=True,
            object_types={'ARMATURE'},bake_anim=True,bake_anim_use_all_bones=True,
            bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_simplify_factor=0,
            add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
    rig.name=original
    rig.location=position
    rig.animation_data.action=bpy.data.actions[name+'_grapple']
scene.frame_end=25
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/CrewGrapples.blend'))
