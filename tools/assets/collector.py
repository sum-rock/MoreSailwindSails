"""Resolve a single scene's declared resources and collect parts in their fitting frames."""

from contextlib import contextmanager
import math

import bpy
from mathutils import Matrix

from tools.assets import mesh


class BaseCollector:
    def __init__(self, *, definition):
        self.definition = definition
        self.scene = bpy.context.scene
        self.objects = {}
        self.collections = {}
        self.series = {}
        self.groups = {}
        self.topology = {}
        self.origins = {}
        self.materials = {n: r for r, n in definition.materials.items()}
        self.materials.update(definition.aliases)
        self.resolve_scene()

    @contextmanager
    def resource(self, role, source):
        try:
            yield
        except (
            ValueError,
            KeyError,
            IndexError,
            TypeError,
            AttributeError,
            RuntimeError,
            StopIteration,
        ) as error:
            raise ValueError(
                f"{self.definition.asset}: {role} ({source}): {error}"
            ) from error

    def lookup(self, role, name, kind=None):
        with self.resource(role, name):
            obj = self.scene.objects.get(name)
            if obj is None or (kind and obj.type != kind):
                raise ValueError(f"expected {kind or 'object'}")
            if (
                not all(math.isfinite(x) for row in obj.matrix_world for x in row)
                or not obj.matrix_world.to_3x3().determinant()
            ):
                raise ValueError("invalid object transform")
            return obj

    def resolve_scene(self):
        d = self.definition
        for role, (name, kind) in d.objects.items():
            self.objects[role] = self.lookup("objects." + role, name, kind)
        for role, name in d.collections.items():
            with self.resource("collections." + role, name):
                self.collections[role] = bpy.data.collections[name]
        for role, series in d.series.items():
            self.series[role] = [self.lookup("series." + role, n) for n in series]
        for role, panel in d.cloth.items():
            key = "cloth." + role
            self.objects[role] = self.lookup(key, panel.object_name, "MESH")
            rest = self.lookup(key + ".rest", panel.rest, "MESH")
            with self.resource(key, panel.rest):
                self.topology[role] = [tuple(p.vertices) for p in rest.data.polygons]
                if not rest.data.vertices:
                    raise ValueError("empty cloth mesh")
                for layer in (
                    panel.layout,
                    panel.layer if panel.uv == "authored" else None,
                ):
                    if layer and layer not in rest.data.uv_layers:
                        raise ValueError(f"missing UV layer {layer}")
                if panel.material:
                    material = d.materials[panel.material]
                    if (
                        not rest.data.materials
                        or not rest.data.materials[0]
                        or rest.data.materials[0].name != material
                    ):
                        raise ValueError(f"expected canvas material {material}")
                    if d.base_node and not any(
                        node.label == d.base_node
                        for node in rest.data.materials[0].node_tree.nodes
                    ):
                        raise ValueError(
                            f"materials.{panel.material}: missing {d.base_node} on {material}"
                        )
            for corner, n in panel.corners.items():
                self.lookup(key + ".corners." + corner, n, "EMPTY")
        if d.rigging.spar:
            self.objects["spar"] = self.lookup("rigging.spar", d.rigging.spar, "MESH")
        for role, route in d.rigging.routes.items():
            obj = self.lookup("rigging.routes." + role, route.object_name, "CURVE")
            with self.resource("rigging.routes." + role, obj.name):
                route.expand(len(obj.data.splines[0].points))
        for role, n in d.rigging.fittings.items():
            self.lookup("rigging.fittings." + role, n, "MESH")
        for role, point in d.attachments.items():
            self.lookup("attachments." + role, point.object_name, point.kind)
        for role, h in d.hardware.items():
            with self.resource("hardware." + role, h):
                self.groups[role] = self.select(h)

    def select(self, h):
        names = list(h.objects)
        if h.collection or h.children or h.prefix:
            if h.collection:
                source = self.collections[h.collection].objects
            elif h.children:
                source = self.objects[h.children].children
            else:
                source = self.scene.objects
            matches = [
                o.name
                for o in source
                if o.type != "EMPTY"
                and (not h.prefix or o.name.startswith(h.prefix))
                and h.contains in o.name
                and o.name not in h.exclude
                and not o.name.startswith(h.exclude_prefix)
            ]
            if not matches:
                raise ValueError("empty group")
            names.extend(sorted(matches) if h.sort else matches)
        names.extend(h.append)
        for n in names:
            if self.lookup("member", n).type not in ("CURVE", "MESH"):
                raise ValueError(f"{n}: expected curve or mesh")
        return names

    def origin(self, role):
        if role == "world":
            return Matrix.Identity(4)
        if role in self.origins:
            return self.origins[role]
        mode = self.definition.origins.get(role)
        if mode == "custom":
            raise ValueError(
                f"{self.definition.asset}: origins.{role} has no computed frame"
            )
        matrix = self.objects[role].matrix_world.copy()
        if mode == "deck":
            matrix.translation.z = 0
        return Matrix.Translation(matrix.translation) if mode else matrix

    def frames(self, *, start=1):
        samples = self.definition.frames
        for frame in range(start, max(samples) + 1):
            self.scene.frame_set(frame)
            yield frame, frame in samples

    def part(self, names, origin, **kwargs):
        return mesh.part(names=names, origin=origin, materials=self.materials, **kwargs)

    def collect_cloth(self):
        result = {}
        for role, p in self.definition.cloth.items():
            with self.resource("cloth." + role, p.rest):
                result[role] = self.part(
                    [p.rest],
                    self.origin(p.origin),
                    cloth=True,
                    panel_uv={p.rest: p.layer} if p.layer else {},
                )
        return result

    def collect_hardware(self, role, names, origin):
        return self.part(names, origin)

    def collect(self):
        d = self.definition
        data = self.collect_cloth()
        for role, h in d.hardware.items():
            names = self.groups[role]
            with self.resource("hardware." + role, names):
                data[role] = self.collect_hardware(role, names, self.origin(h.origin))
        for role, point in d.attachments.items():
            name = point.object_name
            with self.resource("attachments." + role, name):
                data[role] = mesh.local_point(
                    self.origin(point.origin), self.scene.objects[name]
                )
        if d.palette:
            data["Palette"] = []
            for role in d.palette:
                name = d.materials[role]
                with self.resource("materials." + role, name):
                    data["Palette"].append(mesh.finish(role, bpy.data.materials[name]))
        return data

    @contextmanager
    def evaluated_panel(self, role, graph):
        """Evaluate on every solver step, including frames omitted from the output."""
        source = self.objects[role]
        with self.resource("cloth." + role, source.name):
            obj = source.evaluated_get(graph)
            data = obj.to_mesh()
            try:
                if (
                    len(data.vertices) != len(source.data.vertices)
                    or [tuple(p.vertices) for p in data.polygons] != self.topology[role]
                ):
                    raise ValueError(
                        f"topology changed at frame {self.scene.frame_current}"
                    )
                yield obj, data
            finally:
                obj.to_mesh_clear()

    def panel_vertices(self, role, obj, origin, *, count, indices):
        panel = self.definition.cloth[role]
        with self.resource("cloth." + role, obj.name):
            data = obj.data
            if len(data.vertices) != count or (
                [tuple(p.vertices) for p in data.polygons] != self.topology[role]
            ):
                raise ValueError(
                    f"cloth topology changed at frame {self.scene.frame_current}"
                )
            transform = mesh.CONVERSION @ origin.inverted() @ obj.matrix_world
            vertices = [transform @ v.co for v in data.vertices]
            for corner, index in indices.items():
                name = panel.corners[corner]
                if (
                    vertices[index] - mesh.local_point(origin, self.scene.objects[name])
                ).length > 0.01:
                    raise ValueError(
                        f"corner {corner} misses {name} at frame {self.scene.frame_current}"
                    )
            return vertices
