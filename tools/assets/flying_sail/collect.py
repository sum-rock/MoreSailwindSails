"""Collect the flying sail grid and evaluated cloth animation from Blender."""

import bpy

from tools.assets.flying_sail.authoring import CHANNELS, OBJECT_NAME
from tools.assets.sail_grid import (
    COLUMNS,
    collect_windcenter,
    collect_mesh,
    require,
    sample_grid,
)


def collect():
    obj = bpy.data.objects.get(OBJECT_NAME)
    require(
        obj is not None and obj.type == "MESH" and len(obj.data.vertices) > 0,
        f"missing sail grid: {OBJECT_NAME}",
    )
    # The rig is raised above the Blender origin. Keep every pose relative
    # to the undeformed head so the mount and animation use the same space.
    height_origin = obj.data.vertices[0].co.z
    data = collect_mesh(object_name=OBJECT_NAME, height_origin=height_origin)
    data.update(
        collect_windcenter(
            span=obj.data.vertices[COLUMNS].co.x, height_origin=height_origin
        )
    )
    poses = sample_grid(
        obj=obj,
        frames={f for _, frames in CHANNELS for f in frames},
        height_origin=height_origin,
    )
    data["Poses"] = list(poses.items())
    return data
