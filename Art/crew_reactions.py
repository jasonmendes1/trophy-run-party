"""Run in Blender on CorsairCrew.blend. Export reaction clips and a separate editable action library."""
import bpy
from math import sin, cos, pi, tau, radians
from pathlib import Path

scene = bpy.context.scene
root = Path(bpy.data.filepath).parent.parent
import sys
sys.path.insert(0, str(root/'Art'))
from crew_clearance import pose_limb
out = root / 'Assets/models/crew/anims'
clips = dict(grab=21, recoil=24, land=15, lift=42, victory=36)
sports = '--sports' in sys.argv
if sports: clips=dict(shove=15, glide=42, drive=30, fall=9)
scene.render.fps = 30
scene.frame_start = 1

def perform(rig, name, clip, t):
    def pose(key, x=0, y=0, z=0, dx=0, dy=0, dz=0):
        b = rig.pose.bones.get(key)
        if b:
            pose_limb(b, name, x, y, z, dx, dy, dz)

    def peak(a,b,c):
        if not a<t<c: return 0
        u = (t-a)/(b-a) if t<b else (c-t)/(c-b)
        return u*u*(3-2*u)

    for bone in rig.pose.bones: pose(bone.name)
    reach = flinch = raise_arms = twist = bounce = dip = shake = 0
    if clip=='shove':
        dip = peak(0,.18,.46)+.45*peak(.58,.8,1)
        flinch = .52*peak(0,.17,.34)
        reach = 1.12*peak(.16,.39,.94)
        bounce = .18*peak(.22,.44,.7)
    if clip=='fall':
        knock=peak(0,.37,1)**.55
        dip=.35*peak(.58,.8,1)
        flinch=.74*knock
        twist=.26*sin(t*tau)
    if clip=='glide':
        dip=.62+.18*sin(t*tau)
        twist=.32*cos(t*tau)
        bounce=.14*(1+sin(t*tau))
    if clip=='drive':
        dip=.84+.08*cos(t*tau*2)
        twist=.13*sin(t*tau)
        reach=.76
    if clip=='grab':
        reach = peak(0,.24,.63)
        raise_arms = peak(.23,.53,1)
        twist = -reach + .65*raise_arms
        dip = .55*reach + .3*peak(.56,.76,1)
    if clip=='recoil':
        flinch = peak(0,.17,.56)
        shake = sin(6*pi*t)*peak(.12,.42,1)
        dip = peak(.26,.51,.89)
        twist = flinch + shake
    if clip=='land':
        dip = peak(0,.19,.61)
        bounce = .32*peak(.21,.56,1)
    if clip=='lift':
        dip = peak(0,.14,.34) + .4*peak(.38,.51,.72)
        raise_arms = peak(.1,.32,.99)**.36
        bounce = .45*peak(.15,.32,.51)
    if clip=='victory':
        dip = peak(0,.09,.22)+peak(.42,.55,.72)+peak(.88,.95,1)*.52
        bounce = peak(.13,.33,.54)+.72*peak(.58,.78,.96)
        twist = sin(t*tau)
        raise_arms = .72 + .26*sin(t*tau*2-.95)
    wave = sin(t*tau*2)*raise_arms
    pose('Hips',dz=.28*bounce+.12*flinch)
    pose('Body', 18*reach-23*flinch+13*dip-9*raise_arms, 10*twist, 16*twist,
         dx=.07*twist, dy=-.12*reach+.09*flinch, dz=-.14*dip+.06*raise_arms)
    pose('Head', -12*reach-14*raise_arms+15*dip-16*flinch, -6*twist, -10*twist+18*shake)
    pose('Hat',10*dip-13*flinch,9*wave-14*shake,dz=.19*flinch+.055*bounce)
    pose('Scarf',25*reach,25*wave+34*flinch)
    pose('Plume',22*wave-29*flinch,21*twist)
    pose('Snorkel',14*dip,18*wave+24*shake)
    if clip=='fall':
        pose('Hips',x=-76*knock,dy=.23*knock,dz=.43*knock)
        pose('Body',x=6*knock)
        pose('Head',x=13*knock,z=9*twist)
    for k,side in [(-1,'L'),(1,'R')]:
        pose('Foot'+side, -24*bounce+16*k*twist,dy=.08*k*twist,dz=.07*bounce)
        if name=='pinch':
            pose('Arm'+side, 38*reach-25*flinch,k*(25*dip-45*raise_arms+15*wave),-k*34*reach)
            pose('Claw'+side, 22*reach,k*(12*wave-19*raise_arms))
            pose('Pincer'+side,y=k*(21*reach-29*raise_arms+24*wave+22*flinch))
            pose('Eye'+side,12*dip,k*(19*flinch-8*reach)+12*shake)
            for j in range(3):
                pose('Leg'+side+str(j),x=18*k*wave,dx=.065*k*dip,dz=.09*bounce)
        else:
            pose('Arm'+side,-86*reach-147*raise_arms-58*flinch+17*k*wave,
                 -k*(14+28*dip+44*flinch+19*raise_arms),-k*26*reach)
        if clip=='glide':
            pose('Arm'+side, -8+9*k*twist,-k*(82+6*sin(t*tau)),0,dx=.12*k)
            pose('Foot'+side, -33,dy=.26,dz=.07*k*twist)
        if clip=='shove':
            pose('Arm'+side, (43 if name=='pinch' else -82)*reach+22*flinch,
                 k*(-17-16*dip),-k*14*reach,dx=-k*(.19 if name=='pinch' else .42)*reach,dy=-.32*reach)
    for i in range(8):
        a=tau*i/8+pi/8
        lift = (52*raise_arms+36*flinch+25*bounce)*(1+.31*sin(2*a+2*tau*t))+75*reach*max(0,-sin(a))
        if clip=='glide': lift=24+14*sin(t*tau+a)
        lift = min(45, lift)
        pose('Tentacle'+str(i), lift*sin(a), -lift*cos(a), 21*twist+11*wave,dy=(-.41 if clip=='shove' else -.15)*reach)

for name in ['captain','skipper','inky','pinch']:
    rig = scene.objects[name].parent
    original = rig.name
    position = rig.location.copy()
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
            perform(rig,name,clip,i/count)
            for bone in rig.pose.bones:
                for prop in ['location','rotation_euler']:
                    bone.keyframe_insert(data_path=prop,frame=i+1,group=bone.name)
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
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(root/('Art/CrewSports.blend' if sports else 'Art/CrewReactions.blend')))
