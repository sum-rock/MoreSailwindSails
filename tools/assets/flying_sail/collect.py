"""Collect the flying sail grid and evaluated cloth animation from Blender."""

import bpy

from tools.assets.sail_grid import (
    COLUMNS,
    collect_windcenter,
    collect_mesh,
    require,
    sample_grid,
)


def collect(*, definition):
    main = definition.cloth["main"]
    obj = bpy.data.objects.get(main.object_name)
    require(
        obj is not None and obj.type == "MESH" and len(obj.data.vertices) > 0,
        f"missing sail grid: {main.object_name}",
    )
    # The rig is raised above the Blender origin. Keep every pose relative
    # to the undeformed head so the mount and animation use the same space.
    height_origin = obj.data.vertices[0].co.z
    data = collect_mesh(object_name=main.object_name, height_origin=height_origin)
    data.update(
        collect_windcenter(
            span=obj.data.vertices[COLUMNS].co.x, height_origin=height_origin
        )
    )
    poses = sample_grid(
        obj=obj,
        frames=definition.frames,
        height_origin=height_origin,
    )
    data["Poses"] = list(poses.items())
    return data
