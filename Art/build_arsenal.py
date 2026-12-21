from pathlib import Path
source=Path(__file__).with_name('build_items.py').read_text()
exec(source.split('d8=dice(8)')[0])
exec(source[source.index('bpy.ops.object.camera_add'):source.index('d8.rotation_euler')])
out=assets/'models/arsenal'
out.mkdir(exist_ok=True)
def save(name,angle):
    obj=merge(name)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,bake_anim=False,path_mode='STRIP')
    obj.rotation_euler=(.3,angle,.17)
    render(name,obj)
def tube(x,z,r,l,c,y=0):
    disc((x,y,z),r,l,c).rotation_euler.y=pi/2
for scoped in (True,False):
    color=blue if scoped else ruby
    box((-.78,0,-.14),(.62,.31,.36),leather,.09).rotation_euler.y=-.19
    box((-1.06,0,-.19),(.11,.35,.45),gold)
    box((-.29,0,-.27),(.2,.26,.42),color).rotation_euler.y=.32
    ring((-.06,0,-.21),.139,.035,gold)
    box((-.24,0,.01),(.78,.38,.35),color,.07)
    disc((-.24,-.19,.01),.11,.07,gold).rotation_euler.x=pi/2
    for y in ([0] if scoped else [-.143,.143]):
        tube(.6,.05,.106 if scoped else .143,1.22,ink,y)
        for x in [.17,.98,1.17]:
            tube(x,.05,.14 if scoped else .166,.084,gold,y)
    if scoped:
        box((-.25,0,.23),(.3,.16,.22),navy)
        tube(-.21,.41,.122,.87,ink)
        for x in [-.63,.24]: tube(x,.41,.184,.16,gold)
        tube(.33,.41,.145,.05,aqua)
        tube(.52,.05,.139,.47,blue)
    else:
        box((.52,0,-.117),(.55,.53,.21),leather)
        for i in range(5):box((.32+i*.1,0,-.13),(.045,.56,.214),orange)
    save('sniper' if scoped else 'shotgun',-.57)
disc((-.13,0,-.7),.48,.46,navy)
for z in [-.9,-.51]:disc((-.13,0,z),.51,.1,gold)
box((-.13,-.46,-.71),(.46,.13,.25),ivory)
ball((0,0,.17),(.73,.56,.8),ruby)
ball((.08,-.09,.39),(.71,.55,.62),red)
ball((-.53,-.35,.04),(.35,.34,.45),red)
ball((.31,-.59,.66),(.19,.035,.075),ivory)
save('boxingglove',-.42)
for i,o in enumerate(collection):
    o.hide_render=False
    o.location.x=3*(i-1)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/Arsenal.blend'))
