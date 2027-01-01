"""Evaluate authored panel and rigid motions in a single Blender timeline pass."""

import math
from tools.assets.extraction.mesh import CONVERSION, local_point, sensor, unity


def wind_pose(marker, origin=None):
    matrix = marker.matrix_world
    position = CONVERSION @ matrix.translation
    rotation = matrix.to_quaternion()
    if origin is not None:
        position = local_point(origin, marker)
        rotation = origin.to_quaternion().inverted() @ rotation
    return dict(Position=tuple(position), Rotation=sensor(rotation))


class Animation:
    """Capture rest frames before moving the scene and sample active components together."""

    def __init__(self, collector):
        self.collector = collector
        d = collector.definition
        self.transforms = {
            role: CONVERSION @ collector.origin(panel.animation_origin).inverted()
            for role, panel in d.cloth.items()
        }
        self.rest = {
            role: collector.objects[m.source].matrix_world.copy()
            for role, m in d.motions.items()
            if m.mode == "hinge"
        }
        self.stages = {
            s.name: s.frames for channel in d.animation.values() for s in channel.stages
        }
        self.panels = {}

    def panel(self, role, graph, *, sample):
        with self.collector.evaluated_panel(role, graph) as (obj, mesh):
            if sample:
                transform = self.transforms[role] @ obj.matrix_world
                points = [tuple(transform @ v.co) for v in mesh.vertices]
                if not all(math.isfinite(x) for p in points for x in p):
                    raise ValueError(
                        f"non-finite pose at frame {self.collector.scene.frame_current}"
                    )
                self.panels[role] = points

    def points(self, roles):
        return [p for role in roles for p in self.panels[role]]

    def motions(self, graph, frame, *, sample):
        result = {}
        for role, m in self.collector.definition.motions.items():
            if m.stage and frame not in self.stages[m.stage]:
                continue
            if not sample and m.mode != "hinge":
                continue
            obj = self.collector.objects[m.source]
            matrix = obj.evaluated_get(graph).matrix_world
            if (
                not all(math.isfinite(x) for row in matrix for x in row)
                or matrix.to_3x3().determinant() <= 1e-10
            ):
                raise ValueError(f"{obj.name}: invalid transform at frame {frame}")
            if m.mode == "hinge":
                rest = self.rest[role]
                if (matrix.translation - rest.translation).length >= 1e-5 or (
                    matrix.to_scale() - rest.to_scale()
                ).length >= 1e-5:
                    raise ValueError(
                        f"{obj.name}: animation must rotate about a fixed hinge at frame {frame}"
                    )
                delta = (
                    unity(matrix).to_quaternion()
                    @ unity(rest).to_quaternion().inverted()
                )
                result[role] = (delta.x, delta.y, delta.z, delta.w)
            else:
                result[role] = unity(matrix)
        return result
