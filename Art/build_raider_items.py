# Reuse the crew palette, mesh helpers and icon studio from build_items.
from pathlib import Path
source=Path(__file__).with_name('build_items.py').read_text()
exec(source.split('d8=dice(8)')[0])
exec(source[source.index('bpy.ops.object.camera_add'):source.index('d8.rotation_euler')])

def icon(name,tilt):
    o=merge(name)
    o.rotation_euler=(.26,tilt,.12)
    render(name,o)

def fuse(z):
    for i in range(8):
        ball((.045*i,0,z+.18*sin(i*.27)),(.065,)*3,leather)
    for i in range(6):
        a=i*pi/3
        ob=ball((.36+.14*sin(a),0,z+.18+.14*cos(a)),(.052,.06,.134),orange)
        ob.rotation_euler.y=a
    ball((.36,-.05,z+.18),(.135,)*3,sun)

ball((0,0,-.17),(.84,)*3,ink)
ball((-.34,-.67,.22),(.19,.084,.119),sky)
disc((0,0,.62),.22,.19,gold)
fuse(.73)
icon('cannonball',.13)

disc((0,0,-.11),.68,1.52,red)
for z in (-.72,.5):
    disc((0,0,z),.73,.19,navy)
    for i in range(10):
        a=i*tau/10
        ball((.725*cos(a),.725*sin(a),z),(.057,)*3,gold)
for k in [-1,1]:
    box((0,-.69,-.11),(.16,.09,.93),ivory).rotation_euler.y=k*.76
fuse(.66)
icon('powderkeg',-.24)

ball((0,0,-.21),(.79,.61,.77),purple)
disc((0,0,.43),.48,.2,gold)
for i in range(7):
    a=tau*i/7
    ball((.36*sin(a),.36*cos(a),.66),(.22,.22,.25),orchid)
ring((0,-.61,-.19),.29,.078,sun)
box((0,-.63,-.19),(.107,.1,.31),gold)
icon('cutpurse',.18)

ring((0,0,.84),.212,.1,gold)
box((0,0,-.07),(.26,.26,1.58),blue)
box((0,0,.33),(1.2,.26,.23),gold)
for k in [-1,1]:
    box((k*.39,0,-.62),(.96,.28,.24),blue).rotation_euler.y=-k*.48
    box((k*.78,0,-.34),(.38,.31,.38),sun).rotation_euler.y=.78
icon('anchor',-.26)

ring((-.47,0,.79),.21,.105,gold)
box((-.47,0,.11),(.28,.28,1.06),slate)
for i in range(22):
    a=pi+i*pi/21
    ball((.1+.57*cos(a),0,-.35+.57*sin(a)),(.149,)*3,ivory)
box((.67,0,-.28),(.31,.28,.26),gold)
bpy.ops.mesh.primitive_cone_add(radius1=.215,depth=.68,location=(.67,0,.12))
finish(white,.025)
disc((-.47,0,.4),.256,.43,ruby)
icon('hook',.25)
for i,o in enumerate(collection):
    o.hide_render=False
    o.location.x=3*(i-2)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/RaiderItems.blend'))
