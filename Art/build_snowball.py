# Reuse the board's Blender icon studio and crew palette.
from pathlib import Path
source=Path(__file__).with_name('build_items.py').read_text()
exec(source.split('d8=dice(8)')[0])
exec(source[source.index('bpy.ops.object.camera_add'):source.index('d8.rotation_euler')])
ball((0,0,0),(.93,.93,.93),sky)
ball((-.07,-.06,.08),(.89,.92,.89),white)
for i in range(15):
    a=2.4*i
    x=.78*cos(a)
    z=.78*sin(a)
    ball((x,-.32,z),(.15,.16,.15),white if z>x*.4 else sky)
for x,z in [(-.32,.19),(-.06,.52),(.36,-.16)]:
    ball((x,-.86,z),(.09,.048,.077),ivory)
for x,z in [(.75,.73),(-.88,-.53)]:
    for a in range(3):
        box((x,-.64,z),(.07,.08,.54),aqua,.025).rotation_euler.y=a*pi/3
    ball((x,-.7,z),(.088,)*3,white)
render('snowball',merge('Snowball'))
