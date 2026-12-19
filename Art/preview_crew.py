import bpy
from pathlib import Path
s=bpy.context.scene
for rig in [o for o in s.objects if o.type=='ARMATURE']:
    ad=rig.animation_data
    ad.action=None
    track=ad.nla_tracks.new()
    for start,clip,repeat in [(1,'idle',1),(91,'walk',4),(163,'roll',2)]:
        strip=track.strips.new(clip,start,bpy.data.actions[rig.name.split()[0].lower()+'_'+clip])
        strip.repeat=repeat
s.frame_start=1
s.frame_end=228
s.render.resolution_x=1280
s.render.resolution_y=480
s.render.engine='BLENDER_WORKBENCH'
s.display.shading.light='STUDIO'
s.display.shading.color_type='TEXTURE'
s.display.shading.show_cavity=True
s.display.shading.cavity_type='WORLD'
s.display.shading.show_specular_highlight=True
s.display.shading.background_type='WORLD'
s.world.color=(.016,.031,.067)
s.render.film_transparent=False
s.camera.location.z+=.18
s.view_settings.view_transform='Standard'
s.render.image_settings.media_type='VIDEO'
s.render.image_settings.file_format='FFMPEG'
s.render.ffmpeg.format='MPEG4'
s.render.ffmpeg.codec='H264'
s.render.ffmpeg.constant_rate_factor='HIGH'
s.render.filepath=str(Path(bpy.data.filepath).parent/'CrewMotion.mp4')
bpy.ops.render.render(animation=True)
