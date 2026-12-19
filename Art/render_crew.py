import bpy
from pathlib import Path
root=Path(bpy.data.filepath).parent.parent
s=bpy.context.scene
def render(path):
    s.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)
render(root/'Art/CorsairCrew.png')
s.render.resolution_x=s.render.resolution_y=256
s.camera.data.ortho_scale=3.12
for name in ['captain','pinch','skipper','inky']:
    s.camera.location.x=s.objects[name].location.x
    render(root/'Assets/ui/crew'/(name+'.png'))
