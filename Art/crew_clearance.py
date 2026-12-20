"""Pose the arms in shoulder space before swinging them up."""
from math import radians
from mathutils import Euler

def pose_limb(bone, character, x, y, z, dx, dy, dz):
    if bone.name in ('ArmL', 'ArmR'):
        side = 1 if bone.name.endswith('R') else -1
        if character == 'pinch':
            # Raised claws already project upwards from the socket.
            y = side * max(-6, side*y)
            z = max(-16, min(16, z))
        else:
            spread = max(15 + min(28, abs(x)*.24), -side*y)
            y = -side * min(54, spread)
            z = max(-8, min(8, z))
        dx += .035 * side
    bone.rotation_mode = 'XYZ'
    angles = tuple(map(radians, (x, y, z)))
    if bone.name in ('ArmL', 'ArmR'):
        bone.rotation_euler = Euler(angles, 'YXZ').to_matrix().to_euler('XYZ')
    else:
        bone.rotation_euler = angles
    bone.location = (dx, dy, dz)
