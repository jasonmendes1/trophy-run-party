"""Run on TrophyRunParty.blend to render the launch scene and store crops."""
import bpy
from pathlib import Path
from mathutils import Matrix
root=Path(bpy.data.filepath).parent.parent
s=bpy.context.scene
logo,crew,shore=[s.objects[n] for n in ('Trophy Run Party','Crew','Workshop shore')]
def render(path,w,h,width):
    s.camera.location.xy=(0,0)
    s.camera.data.ortho_scale=width
    s.render.resolution_x=w
    s.render.resolution_y=h
    s.render.filepath=str(root/path)
    bpy.ops.render.render(write_still=True)

# Bring the two racers forward and flank them with the rest of the crew.
for ob in crew.children:
    ob.location.y+=.31
    ob.scale*=1.18
    ob.rotation_euler.z+=.08 if ob.name=='captain' else -.06
logo.location.y=2.58
logo.scale=(.81,)*3
logo.rotation_euler.z=-.048
render('Art/TrophyRunParty.jpg',1024,1024,11.38)
render('Art/TrophyRunPartyTall.jpg',800,1000,10.36)
shore.location=(4.22,2.38,0)
crew.location=(4.22,2.38,0)
logo.location=(-4.65,.42,0)
logo.scale=(.91,)*3
logo.rotation_euler.z=.065
render('Art/TrophyRunPartyWide.jpg',1600,900,19.2)
for ob in logo.children_recursive: ob.hide_render=True
render('Assets/ui/menu/regatta.jpg',1920,1080,19.2)
