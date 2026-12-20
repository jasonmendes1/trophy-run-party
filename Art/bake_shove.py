"""Blender -b Art/CrewSports.blend --python Art/bake_shove.py
Sample the striking end of each animated limb for authoritative contact checks.
"""
from pathlib import Path
import bpy
scene=bpy.context.scene
out=['// Generated from CrewSports.blend by Art/bake_shove.py. Local model coordinates.','public sealed partial class RivalGame','{','    static readonly Vector3[][] ShoveTips={']
for name in ['captain','pinch','skipper','inky']:
    ob=scene.objects[name]
    rig=ob.parent
    rig.animation_data.action=bpy.data.actions[name+'_shove']
    out.append('        new Vector3[]{ // '+name)
    for frame in range(5,11):
        scene.frame_set(frame)
        obj=ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        points=[(-v.co.y,v.co.x,v.co.z) for v in obj.data.vertices if v.groups and ob.vertex_groups[v.groups[0].group].name.startswith(('Arm','Claw','Pincer','Tentacle'))]
        row=[]
        for sign in (-1,1):
            tip=max(p for p in points if p[1]*sign>0)
            row.append('new('+','.join(f'{v*100:.2f}f' for v in tip)+'),')
        out.append('            '+' '.join(row))
    out.append('        },')
out+=['    };','}']
(Path(bpy.data.filepath).parent.parent/'Code/ShoveTips.cs').write_text('\n'.join(out)+'\n')
