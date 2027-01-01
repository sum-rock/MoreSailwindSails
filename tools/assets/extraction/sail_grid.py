"""Validate and sample the fisherman sail grids in Blender."""

import math

import bpy
from mathutils import Matrix
from tools.assets.extraction.base_extractor import BaseExtractor
from tools.assets.extraction.mesh import GRID_AXES, grid_point


def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(f"Incompatible sail asset: {message}")


def collect_mesh(
    *,
    obj,
    layer,
    grid,
    height_origin: float = 0,
) -> dict:
    require(bpy.app.background, "run in background Blender")
    require(
        bpy.context.scene.unit_settings.scale_length == 1,
        "author at one metre per Blender unit",
    )
    require(bool(bpy.data.filepath), "open the saved .blend file before baking")
    require(obj.matrix_world == Matrix.Identity(4), "apply object transforms")
    require(
        not obj.data.shape_keys,
        "shape keys are unsupported",
    )
    mesh = obj.data
    columns, rows = grid
    require(
        len(mesh.vertices) == (columns + 1) * (rows + 1)
        and len(mesh.polygons) == columns * rows,
        f"retain the {columns} x {rows} quad grid",
    )
    uv = mesh.uv_layers.get(layer)
    require(uv is not None, f"missing {layer} layer")
    for vertex in mesh.vertices:
        require(all(math.isfinite(n) for n in vertex.co), "non-finite vertex")

    expected_faces = set()
    triangles = []
    for row in range(rows):
        for col in range(columns):
            i = row * (columns + 1) + col
            below = i + columns + 1
            expected_faces.add((i, below, below + 1, i + 1))
            # Same diagonal and winding as the current runtime grid.
            triangles.extend((i, below, i + 1, i + 1, below, below + 1))
    for face in mesh.polygons:
        indices = tuple(face.vertices)
        require(len(indices) == 4, "retain quad faces")
        start = indices.index(min(indices))
        canonical = indices[start:] + indices[:start]
        require(
            canonical in expected_faces,
            "changed connectivity, winding or duplicate face",
        )
        expected_faces.remove(canonical)
    require(not expected_faces, "missing grid face")
    require(
        len(mesh.edges) == 2 * columns * rows + columns + rows, "loose or missing edges"
    )

    vertex_uvs = [None] * len(mesh.vertices)
    for loop in mesh.loops:
        value = uv.data[loop.index].uv
        require(all(math.isfinite(n) for n in value), "non-finite UV")
        previous = vertex_uvs[loop.vertex_index]
        require(
            previous is None or (previous - value).length < 0.0000001,
            "UV seams are unsupported",
        )
        vertex_uvs[loop.vertex_index] = value.copy()

    # Normalize by the stored span so the luff/aft endpoints remain exactly -1/0.
    # Blender (X,Y,Z) -> sail (Z,-Y,X-width). Export no material or native asset.
    span = mesh.vertices[columns].co.x
    require(span > 0, "sail span must be positive")
    vertices = [grid_point(p.co, height_origin, span) for p in mesh.vertices]

    return {
        "Vertices": vertices,
        "UV": [tuple(v) for v in vertex_uvs],
        "Triangles": triangles,
    }


def sample_grid(collector, height_origin=0):
    obj = collector.objects["main"]
    require(
        all(
            m.type in ("HOOK", "CLOTH", "COLLISION") and m.show_viewport
            for m in obj.modifiers
        ),
        "expected enabled Hook/Cloth/Collision modifiers",
    )
    span = obj.data.vertices[collector.definition.cloth["main"].grid[0]].co.x
    result = {}
    # Reset to before the simulation start; force evaluation on every frame.
    collector.scene.frame_set(collector.definition.rest_frame)
    for frame, sample in collector.frames():
        with collector.evaluated_panel(
            "main", bpy.context.evaluated_depsgraph_get()
        ) as (_, mesh):
            if sample:
                points = [grid_point(v.co, height_origin, span) for v in mesh.vertices]
                require(
                    all(math.isfinite(n) for p in points for n in p),
                    f"non-finite frame {frame}",
                )
                result[frame] = points
    return result


def collect_windcenter(*, marker, span, height_origin=0):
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
    conversion = GRID_AXES
    position = conversion @ marker.matrix_world.translation / span
    position.x -= height_origin / span
    position.z -= 1
    rotation = (conversion @ marker.matrix_world.to_3x3()).to_quaternion()
    return {
        "Center": tuple(position),
        "WindRotation": (rotation.x, rotation.y, rotation.z, rotation.w),
    }


def export_canvas(*, definition, uv, path):
    from tools.assets.extraction import canvas

    obj = bpy.data.objects[definition.cloth["main"].object_name]
    canvas.export([obj.data.copy()], uv, path, definition=definition)


class GridExtractor(BaseExtractor):
    def height(self):
        return 0

    def collect_cloth(self):
        obj = self.objects["main"]
        with self.resource("cloth.main", obj.name):
            height = self.height()
            data = collect_mesh(
                obj=obj,
                grid=self.definition.cloth["main"].grid,
                layer=self.definition.cloth["main"].layer,
                height_origin=height,
            )
            marker = self.objects["WindCenter"]
            with self.resource("objects.WindCenter", marker.name):
                data.update(
                    collect_windcenter(
                        marker=marker,
                        span=obj.data.vertices[
                            self.definition.cloth["main"].grid[0]
                        ].co.x,
                        height_origin=height,
                    )
                )
            poses = sample_grid(self, height)
            data["Poses"] = list(poses.items())
            return data
