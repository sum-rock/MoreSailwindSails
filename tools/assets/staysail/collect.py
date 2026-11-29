"""Collect validated staysail grids and sequential animation samples from Blender."""

import math

import bpy
from mathutils import Matrix
from tools.assets.staysail.authoring import SHEET_FRAMES, REEF_FRAMES, EASED_FRAMES

from tools.assets.sail_grid import COLUMNS, require, collect_mesh, sample_grid


def collect_windcenter(*, span):
    marker = bpy.data.objects.get("WindCenter")
    require(marker is not None and marker.type == "EMPTY", "missing WindCenter Empty")
    require(
        marker.parent is None
        and marker.animation_data is None
        and not marker.constraints,
        "WindCenter must be unparented, unanimated and unconstrained",
    )
    require(
        all(abs(value - 1) < 1e-6 for value in marker.scale),
        "WindCenter must have unit scale",
    )
    require(
        all(math.isfinite(value) for row in marker.matrix_world for value in row),
        "non-finite WindCenter transform",
    )
    # Native sensor axes: right=across the sail, up=normal, forward=up the luff.
    conversion = Matrix(((0, 0, 1), (0, -1, 0), (1, 0, 0)))
    position = conversion @ marker.matrix_world.translation / span
    position.z -= 1
    rotation = (conversion @ marker.matrix_world.to_3x3()).to_quaternion()
    return {
        "Center": tuple(position),
        "WindRotation": (rotation.x, rotation.y, rotation.z, rotation.w),
    }


def samples(*, cut="A"):
    return sample_grid(
        obj=bpy.data.objects[f"Fishermans Staysail Mk.{cut}"],
        frames=set(SHEET_FRAMES + REEF_FRAMES + EASED_FRAMES),
    )


def collect_cut(*, cut="A"):
    data = collect_mesh(
        object_name=f"Fishermans Staysail Mk.{cut}",
    )
    obj = bpy.data.objects[f"Fishermans Staysail Mk.{cut}"]
    data.update(collect_windcenter(span=obj.data.vertices[COLUMNS].co.x))
    poses = samples(cut=cut)
    for reef, sheet in ((200, 60), (500, 120)):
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
