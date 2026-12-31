"""Collect validated staysail grids and sequential animation samples from Blender."""

import bpy

from tools.assets.sail_grid import (
    COLUMNS,
    require,
    collect_windcenter,
    collect_mesh,
    sample_grid,
)


def samples(*, definition):
    return sample_grid(
        obj=bpy.data.objects[definition.cloth["main"].object_name],
        frames=definition.frames,
    )


def collect(*, definition):
    channels = definition.animation
    data = collect_mesh(
        object_name=definition.cloth["main"].object_name,
    )
    obj = bpy.data.objects[definition.cloth["main"].object_name]
    data.update(collect_windcenter(span=obj.data.vertices[COLUMNS].co.x))
    poses = samples(definition=definition)
    for reef, sheet in (
        (channels["reefIn"].frames[0], channels["sheet"].frames[0]),
        (channels["reefOut"].frames[0], channels["sheet"].frames[-1]),
    ):
        require(
            max(
                abs(a - b)
                for i in (0, 24, 800, 824)
                for a, b in zip(poses[reef][i], poses[sheet][i])
            )
            < 1e-4,
            "deployed reef and sheet attachments disagree",
        )
        poses[reef] = poses[sheet]
    data["Poses"] = [(frame, points) for frame, points in poses.items()]
    return data
