"""Bake a spritsail cut, rigid hardware and local attachment points without saving Blender."""

import math
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[3]))

from tools.assets.validation import wind_centers
from tools.assets.collector import BaseCollector
from tools.assets.mesh import (
    CONVERSION,
    unity,
    sensor,
    local_point,
    add_corner,
    assembled,
)

MATERIALS = ("Cloth", "Metal", "DarkWood", "Black")


def require(condition, message):
    if not condition:
        raise ValueError(f"Incompatible spritsail asset: {message}")


def finite(values):
    return all(math.isfinite(value) for value in values)


def object_named(name, kind, *, cloth=False, struck=False, animated=()):
    obj = bpy.data.objects.get(name)
    require(obj is not None and obj.type == kind, f"{name}: missing {kind} object")
    ancestor = obj
    while ancestor is not None:
        require(
            not ancestor.constraints
            and (
                not ancestor.animation_data
                or (ancestor == obj and cloth)
                or ancestor.name in animated
            ),
            f"{name}: constraints or animation outside declared moving parts are unsupported",
        )
        ancestor = ancestor.parent
    require(
        all(finite(row) for row in obj.matrix_world)
        and obj.matrix_world.to_3x3().determinant() > 1e-10,
        f"{name}: transform must be finite, invertible and unreflected",
    )
    if kind == "MESH":
        require(not obj.data.shape_keys, f"{name}: shape keys are unsupported")
        require(
            all(finite(v.co) for v in obj.data.vertices),
            f"{name}: non-finite source vertex",
        )
        require(
            all(
                (
                    cloth
                    and m.type in ("HOOK", "CLOTH", "COLLISION")
                    or not cloth
                    and (
                        m.type in ("SOLIDIFY", "DECIMATE")
                        or (struck and m.type == "SMOOTH")
                    )
                )
                and m.show_viewport
                and m.show_render
                for m in obj.modifiers
            ),
            f"{name}: expected enabled cloth Hook/Cloth/Collision, hardware Solidify/Decimate or struck Smooth",
        )
    return obj


def cloth_grid(obj, layer):
    """Validate a flat bilinear quad grid without depending on vertex order or resolution."""
    mesh = obj.data
    require(len(mesh.vertices) >= 4, "Sail: empty cloth")
    bm = bmesh.new()
    try:
        bm.from_mesh(mesh)
        require(
            all(v.link_faces for v in bm.verts)
            and all(
                e.is_boundary or (e.is_manifold and e.is_contiguous) for e in bm.edges
            )
            and all(len(f.verts) == 4 and f.calc_area() > 1e-10 for f in bm.faces),
            "Sail: expected consistently wound quads without loose geometry",
        )
    finally:
        bm.free()
    points = [v.co.copy() for v in mesh.vertices]
    require(
        max(p.x for p in points) - min(p.x for p in points) < 1e-5,
        "Sail: cloth must be flat in local Y/Z",
    )
    # Follow quad rows from the foot so tapered outer edges need no vertical columns.
    neighbors = {i: set() for i in range(len(points))}
    for edge in mesh.edges:
        a, b = edge.vertices
        neighbors[a].add(b)
        neighbors[b].add(a)
    corners = [i for i, adjacent in neighbors.items() if len(adjacent) == 2]
    require(len(corners) == 4, "Sail: expected four grid corners")
    tack, throat = sorted(
        sorted(corners, key=lambda i: points[i].y)[-2:], key=lambda i: points[i].z
    )
    clew, peak = sorted(
        [i for i in corners if i not in (tack, throat)], key=lambda i: points[i].z
    )
    foot = [clew]
    while foot[-1] != tack:
        candidates = neighbors[foot[-1]] - set(foot)
        low = points[clew]
        direction = points[tack] - low
        candidates = [
            i for i in candidates if (points[i] - low).cross(direction).length < 1e-4
        ]
        require(len(candidates) == 1, "Sail: missing straight foot boundary")
        foot.append(candidates[0])
    grid = [foot]
    used = set()
    while grid[-1][0] != peak:
        row = grid[-1]
        following = [None] * len(row)
        for c in range(len(row) - 1):
            matches = [
                f
                for f in mesh.polygons
                if f.index not in used
                and row[c] in f.vertices
                and row[c + 1] in f.vertices
            ]
            require(len(matches) == 1, "Sail: incomplete quad rows")
            face = matches[0]
            used.add(face.index)
            for offset in (0, 1):
                current = row[c + offset]
                other = [
                    i for i in face.vertices if i not in row and i in neighbors[current]
                ]
                require(len(other) == 1, "Sail: invalid quad connectivity")
                following[c + offset] = other[0]
        require(all(i is not None for i in following), "Sail: incomplete row")
        grid.append(following)
        require(len(grid) <= len(points), "Sail: cyclic grid")
    columns = [list(column) for column in zip(*grid)]
    rows = len(grid)
    width = points[tack].y - points[clew].y
    require(width > 1e-5, "Sail: zero width")
    fractions = [
        (points[i] - points[clew]).length / (points[peak] - points[clew]).length
        for i in columns[0]
    ]
    for ids in columns:
        u = (points[ids[0]].y - points[clew].y) / width
        low = points[clew].lerp(points[tack], u)
        high = points[peak].lerp(points[throat], u)
        require(high.z - low.z > 1e-5, "Sail: collapsed or inverted column")
        for i, fraction in zip(ids, fractions):
            require(
                (points[i] - low.lerp(high, fraction)).length < 2e-5,
                "Sail: irregular grid or non-linear outline",
            )
    expected = {
        frozenset(
            (columns[c][r], columns[c + 1][r], columns[c + 1][r + 1], columns[c][r + 1])
        )
        for c in range(len(columns) - 1)
        for r in range(rows - 1)
    }
    for face in mesh.polygons:
        key = frozenset(face.vertices)
        require(key in expected, "Sail: changed grid connectivity or duplicate face")
        expected.remove(key)
    require(not expected, "Sail: missing quad")
    uv = mesh.uv_layers.get(layer)
    require(uv is not None, f"{obj.name}: missing {layer}")
    values = [None] * len(points)
    for loop in mesh.loops:
        value = uv.data[loop.index].uv.copy()
        require(
            finite(value) and all(-1e-6 <= n <= 1 + 1e-6 for n in value),
            "Sail: UV outside texture square or non-finite",
        )
        old = values[loop.vertex_index]
        require(old is None or (old - value).length < 1e-6, "Sail: UV seam")
        values[loop.vertex_index] = value
    # One similarity transform covers the whole plane, allowing UV rotation/reflection.
    dy = points[peak].y - points[clew].y
    dz = points[peak].z - points[clew].z
    foot_dz = points[tack].z - points[clew].z
    basis_z = (
        (values[peak] - values[clew]) * width - (values[tack] - values[clew]) * dy
    ) / (dz * width - foot_dz * dy)
    basis_y = (values[tack] - values[clew] - basis_z * foot_dz) / width
    require(
        basis_y.length > 1e-8
        and abs(basis_y.length - basis_z.length) < basis_y.length * 1e-4
        and abs(basis_y.dot(basis_z)) < basis_y.length * basis_z.length * 1e-4,
        "Sail: UV proportions are distorted",
    )
    for point, value in zip(points, values):
        expected_uv = (
            values[clew]
            + basis_y * (point.y - points[clew].y)
            + basis_z * (point.z - points[clew].z)
        )
        require((value - expected_uv).length < 2e-6, "Sail: non-proportional planar UV")
    return {"Tack": tack, "Throat": throat, "Peak": peak, "Clew": clew}


def extract_part(name, sources, *, collector, struck_cloth=None, layer=None):
    """Evaluate sources and combine them around the first source's unchanged origin."""
    cloth = name in ("Sail", "Topsail")
    objects = [
        object_named(
            source,
            "MESH",
            cloth=cloth,
            struck=struck_cloth is not None,
            animated=collector.animated,
        )
        for source in sources
    ]
    root = objects[0]
    vertices = (
        [tuple(CONVERSION.to_3x3() @ v.co) for v in root.data.vertices] if cloth else []
    )
    normals = [None] * len(vertices)
    uvs = [None] * len(vertices)
    by_material = {}
    indices = {}
    depsgraph = bpy.context.evaluated_depsgraph_get()
    for obj in objects:
        relative = (
            CONVERSION
            if obj == root
            else CONVERSION @ root.matrix_world.inverted() @ obj.matrix_world
        )
        normal_matrix = relative.to_3x3().inverted().transposed()
        evaluated = obj.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh(preserve_all_data_layers=True, depsgraph=depsgraph)
        try:
            require(len(mesh.polygons) > 0, f"{obj.name}: empty mesh")
            topology = bmesh.new()
            try:
                topology.from_mesh(mesh)
                require(
                    all(v.link_faces for v in topology.verts),
                    f"{obj.name}: loose vertex",
                )
                if not cloth and obj.name != struck_cloth:
                    require(
                        all(e.is_manifold and e.is_contiguous for e in topology.edges),
                        f"{obj.name}: hardware must be closed with consistent winding",
                    )
                    # Joined hardware can contain disconnected closed components.
                    pending = set(topology.faces)
                    while pending:
                        stack = [next(iter(pending))]
                        component = set()
                        while stack:
                            face = stack.pop()
                            if face not in pending:
                                continue
                            pending.remove(face)
                            component.add(face)
                            stack.extend(
                                f
                                for e in face.edges
                                for f in e.link_faces
                                if f in pending
                            )
                        volume = sum(
                            f.verts[0].co.dot(f.verts[i].co.cross(f.verts[i + 1].co))
                            / 6
                            for f in component
                            for i in range(1, len(f.verts) - 1)
                        )
                        require(
                            volume > 1e-12,
                            f"{obj.name}: inward or zero-volume hardware component",
                        )
            finally:
                topology.free()
            layer = mesh.uv_layers.get(layer) if cloth else mesh.uv_layers.active
            require(layer is not None, f"{obj.name}: missing UV map")
            mesh.calc_loop_triangles()
            for triangle in mesh.loop_triangles:
                if cloth:
                    material = "Cloth"
                else:
                    slot = triangle.material_index
                    require(
                        slot < len(obj.material_slots)
                        and obj.material_slots[slot].material is not None,
                        f"{obj.name}: missing material assignment",
                    )
                    source = obj.material_slots[slot].material.name
                    material = collector.materials.get(source)
                    require(
                        material in MATERIALS,
                        f"{obj.name}: unsupported material {source}",
                    )
                triangles = by_material.setdefault(material, [])
                for li in reversed(triangle.loops):
                    vi = mesh.loops[li].vertex_index
                    point = relative @ mesh.vertices[vi].co
                    normal = (
                        normal_matrix @ mesh.corner_normals[li].vector
                    ).normalized()
                    uv = layer.data[li].uv
                    require(
                        finite(point)
                        and finite(normal)
                        and normal.length > 0.99
                        and finite(uv),
                        f"{obj.name}: invalid evaluated vertex/normal/UV",
                    )
                    if cloth:
                        index = vi
                        normals[index], uvs[index] = tuple(normal), tuple(uv)
                    else:
                        index = add_corner(
                            indices, vertices, normals, uvs, point, normal, uv
                        )
                    triangles.append(index)
                a, b, c = [Vector(vertices[i]) for i in triangles[-3:]]
                cross = (b - a).cross(c - a)
                require(
                    cross.length > 1e-10, f"{obj.name}: degenerate evaluated triangle"
                )
                # Folded smooth surfaces can have corner normals beyond a triangle's
                # hemisphere. Topology and nondegeneracy are checked independently.
                require(
                    name == "Struck"
                    or all(cross.dot(Vector(normals[i])) > 0 for i in triangles[-3:]),
                    f"{obj.name}: normals disagree with winding",
                )
        finally:
            evaluated.to_mesh_clear()
    groups = {m: by_material[m] for m in MATERIALS if m in by_material}
    return assembled(root.matrix_world, vertices, normals, uvs, groups)


def windcenter(name, *, sail):
    """Export an unanimated marker relative to the sail's authored rest frame."""
    marker = object_named(name, "EMPTY")
    require(marker.parent is None, f"{name}: windcenter must be unparented")
    require(
        all(abs(value - 1) < 1e-6 for value in marker.matrix_world.to_scale()),
        f"{name}: windcenter must have unit scale",
    )
    position = local_point(sail.matrix_world, marker)
    relative_rotation = (
        sail.matrix_world.to_quaternion().inverted()
        @ marker.matrix_world.to_quaternion()
    )
    return {"Position": tuple(position), "Rotation": sensor(relative_rotation)}


class SpritsailCollector(BaseCollector):
    @property
    def animated(self):
        return {p.object_name for p in self.definition.cloth.values()} | {
            self.definition.rigging.spar,
            self.definition.attachments["SheetLineAttachment"].object_name,
            self.objects["sprit"].name,
        }

    def collect_hardware(self, role, names, origin):
        if self.scene.objects[names[0]].matrix_world != origin:
            raise ValueError("the first part must define the fitting origin")
        return extract_part(role, names, collector=self)

    def collect_cloth(self):
        data = {}
        for role in ("main", "topsail"):
            if role not in self.definition.cloth:
                continue
            panel = self.definition.cloth[role]
            with self.resource("cloth." + role, panel.object_name):
                obj = object_named(
                    panel.object_name, "MESH", cloth=True, animated=self.animated
                )
                if panel.uv == "generated" and (
                    role == "topsail" or panel.layer not in obj.data.uv_layers
                ):
                    generate_uv(obj, panel.layer)
                if role == "main":
                    data.update(cloth_grid(obj, panel.layer))
                    data["Sail"] = extract_part(
                        "Sail", (obj.name,), collector=self, layer=panel.layer
                    )
                else:
                    append_topsail(
                        data,
                        extract_part(
                            "Topsail", (obj.name,), collector=self, layer=panel.layer
                        ),
                    )
        return data

    def collect(self):
        from tools.assets.loose_foot_spritsail import canvas, rigging

        d = self.definition
        require(
            bpy.app.background and bool(bpy.data.filepath),
            "open the asset in background Blender",
        )
        if bpy.context.object and bpy.context.object.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
        require(
            self.scene.unit_settings.scale_length == 1,
            "author at one metre per Blender unit",
        )
        self.scene.frame_set(self.definition.rest_frame)
        bpy.context.view_layer.update()
        sail = self.objects["main"]
        for role, point in d.attachments.items():
            name = point.object_name
            with self.resource("attachments." + role, name):
                object_named(name, "EMPTY", animated=self.animated)
        data = super().collect()
        for role in wind_centers(d):
            name = self.objects[role].name
            with self.resource("objects." + role, name):
                data[role] = windcenter(name, sail=sail)
        collar = extract_part("Collar", (self.objects["collar"].name,), collector=self)
        points = [collar["RestTransform"] @ Vector(v) for v in collar["Vertices"]]
        data["CollarInnerRadius"] = min(math.hypot(p.x, p.z) for p in points)
        require(
            math.isfinite(data["CollarInnerRadius"]) and data["CollarInnerRadius"] > 0,
            "missing measurable collar radius",
        )
        data["SheetVertex"] = data["Clew"]
        with self.resource(
            "attachments.SheetLineAttachment",
            d.attachments["SheetLineAttachment"].object_name,
        ):
            require(
                (
                    Vector(data["Sail"]["Vertices"][data["Clew"]])
                    - Vector(data["SheetLineAttachment"])
                ).length
                < 1e-5,
                "must coincide with the clew vertex",
            )
        if d.rigging.spar:
            data["Spar"] = extract_part("Spar", (d.rigging.spar,), collector=self)
        with self.resource("animation.reef", sail.name):
            data["ReefPoses"] = reef_poses(sail, collector=self)
        self.scene.frame_set(self.definition.rest_frame)
        data["CanvasUV"] = canvas.deployed(d)
        with self.resource("rigging", list(d.collections.values())):
            rigging.collect(data, collector=self)
        return data


def generate_uv(top, name):
    layer = top.data.uv_layers.get(name) or top.data.uv_layers.new(name=name)
    points = [v.co for v in top.data.vertices]
    low_y, low_z = min(p.y for p in points), min(p.z for p in points)
    extent = max(max(p.y for p in points) - low_y, max(p.z for p in points) - low_z)
    require(extent > 0, "Topsail: empty UV extent")
    for loop in top.data.loops:
        p = points[loop.vertex_index]
        layer.data[loop.index].uv = ((p.y - low_y) / extent, (p.z - low_z) / extent)


def append_topsail(data, part):
    relative = data["Sail"]["RestTransform"].inverted() @ part["RestTransform"]
    mesh = data["Sail"]
    start = len(mesh["Vertices"])
    data["TopsailVertexStart"] = start
    data["TopsailTriangleStart"] = len(mesh["SubmeshTriangles"][0])
    mesh["Vertices"].extend(tuple(relative @ Vector(v)) for v in part["Vertices"])
    mesh["Normals"].extend(
        tuple((relative.to_3x3().inverted().transposed() @ Vector(v)).normalized())
        for v in part["Normals"]
    )
    mesh["UV"].extend(part["UV"])
    require(part["Materials"] == ["Cloth"], "Topsail: expected cloth")
    mesh["SubmeshTriangles"][0].extend(i + start for i in part["SubmeshTriangles"][0])
    for field, operation in (("BoundsMin", min), ("BoundsMax", max)):
        mesh[field] = tuple(operation(v[a] for v in mesh["Vertices"]) for a in range(3))


def reef_poses(sail, *, collector):
    """Evaluate both cloth simulations together in one forward pass, without rewinding."""
    definition = collector.definition
    reef_frames = definition.animation["reef"].frames
    panel = definition.cloth.get("topsail")
    topsail_hide_frame = panel.hide_frame if panel else None
    spar = definition.rigging.spar
    inverse = sail.matrix_world.inverted()
    sprit = collector.objects["sprit"]
    rest = unity(sprit.matrix_world)
    rest_rotation = rest.to_quaternion()
    pivot = sprit.matrix_world.translation.copy()
    scale = sprit.matrix_world.to_scale()
    top = collector.objects.get("topsail")
    poses = {}
    for frame, sample in collector.frames(start=0):
        if top:
            require(
                topsail_hide_frame is None
                or top.hide_render == (frame >= topsail_hide_frame),
                f"Topsail: expected removal at frame {topsail_hide_frame}",
            )
            if top.hide_viewport:
                top.hide_viewport = False
        depsgraph = bpy.context.evaluated_depsgraph_get()
        points = []
        for role in ("main", "topsail") if top else ("main",):
            with collector.evaluated_panel(role, depsgraph) as (evaluated, mesh):
                if sample or role == "main":
                    transform = CONVERSION @ inverse @ evaluated.matrix_world
                    vertices = [tuple(transform @ v.co) for v in mesh.vertices]
                    require(
                        all(finite(p) for p in vertices),
                        f"non-finite pose at frame {frame}",
                    )
                    points.extend(vertices)
        matrix = sprit.evaluated_get(depsgraph).matrix_world
        require(
            all(finite(row) for row in matrix)
            and (matrix.translation - pivot).length < 1e-5
            and (matrix.to_scale() - scale).length < 1e-5,
            f"{sprit.name}: animation must rotate about a fixed hinge at frame {frame}",
        )
        if sample:
            rotation = unity(matrix).to_quaternion() @ rest_rotation.inverted()
            if spar:
                spar_matrix = (
                    collector.objects["spar"].evaluated_get(depsgraph).matrix_world
                )
                require(
                    all(finite(row) for row in spar_matrix)
                    and spar_matrix.to_3x3().determinant() > 1e-10,
                    f"Spar: invalid transform at frame {frame}",
                )
            poses[frame] = (
                points,
                (rotation.x, rotation.y, rotation.z, rotation.w),
                unity(spar_matrix) if spar else None,
            )
    return [poses[frame] if spar else poses[frame][:2] for frame in reef_frames]


def collect(*, definition):
    return SpritsailCollector(definition=definition).collect()
