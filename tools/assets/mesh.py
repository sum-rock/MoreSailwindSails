"""Combine evaluated meshes and bevelled curves in an authored fitting frame."""

from dataclasses import dataclass
from collections.abc import Callable
import math
import bpy
from mathutils import Matrix, Vector

CONVERSION = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


GRID_AXES = Matrix(((0, 0, 1), (0, -1, 0), (1, 0, 0)))


def grid_point(p, height, span):
    x, y, z = GRID_AXES @ p
    return ((x - height) / span, y / span, z / span - 1)


def unity(matrix):
    return CONVERSION @ matrix @ CONVERSION


def local_point(origin, obj):
    return CONVERSION @ (origin.inverted() @ obj.matrix_world.translation)


def sensor(rotation):
    q = (
        CONVERSION.to_3x3() @ rotation.to_matrix() @ Matrix.Diagonal((1, -1, 1))
    ).to_quaternion()
    return (q.x, q.y, q.z, q.w)


def add_corner(indices, vertices, normals, uv, point, direction, tex):
    """Keep hard edges and UV seams distinct when joining evaluated hardware."""
    key = tuple(point), tuple(direction), tuple(tex)
    if key not in indices:
        indices[key] = len(vertices)
        vertices.append(key[0])
        normals.append(key[1])
        uv.append(key[2])
    return indices[key]


def assembled(origin, vertices, normals, uv, groups):
    if not vertices:
        raise ValueError("Empty mesh")
    return dict(
        RestTransform=unity(origin),
        Vertices=vertices,
        Normals=normals,
        UV=uv,
        Materials=list(groups),
        SubmeshTriangles=list(groups.values()),
        BoundsMin=list(map(min, zip(*vertices))),
        BoundsMax=list(map(max, zip(*vertices))),
    )


@dataclass(frozen=True)
class MeshChecks:
    """Additional checks for parts authored in the first source's local frame."""

    topology: Callable
    materials: tuple[str, ...]
    check_winding: bool


def validate_triangle(name, indices, vertices, normals, *, check_winding):
    a, b, c = (Vector(vertices[i]) for i in indices)
    cross = (b - a).cross(c - a)
    if cross.length <= 1e-10:
        raise ValueError(f"{name}: degenerate evaluated triangle")
    # Smooth normals on a folded roll may cross the triangle's hemisphere.
    if check_winding and any(cross.dot(Vector(normals[i])) <= 0 for i in indices):
        raise ValueError(f"{name}: normals disagree with winding")


def add_panel(vertices, normals, uv, mesh, transform, layer, *, source):
    """Preserve solver indices and allow loop attributes to be filled during triangulation."""
    if source is not None:
        if len(source.data.vertices) != len(mesh.vertices):
            raise ValueError(f"{source.name}: evaluated panel changed vertex count")
        basis = transform.to_3x3()
        vertices.extend(tuple(basis @ v.co) for v in source.data.vertices)
        normals.extend([None] * len(source.data.vertices))
        uv.extend([None] * len(source.data.vertices))
        return
    start = len(vertices)
    normal = transform.to_3x3().inverted().transposed()
    for v in mesh.vertices:
        p = transform @ v.co
        vertices.append(tuple(p))
        normals.append(tuple((normal @ v.normal).normalized()))
        uv.append((-p.z / 50, p.y / 50))
    if layer:
        for loop in mesh.loops:
            uv[start + loop.vertex_index] = tuple(layer.data[loop.index].uv)


def triangle_material(obj, tri, materials, cloth, checks):
    if checks and cloth:
        return checks.materials[0]
    slots = obj.material_slots
    if tri.material_index >= len(slots) or slots[tri.material_index].material is None:
        raise ValueError(f"{obj.name}: missing material assignment")
    key = slots[tri.material_index].name
    material = materials.get(key)
    if material is None or checks and material not in checks.materials:
        raise ValueError(f"{obj.name}: unsupported material {key}")
    return material


def part(names, origin, cloth=False, *, materials, panel_uv=None, checks=None):
    vertices, normals, uv, groups = [], [], [], {}
    graph = bpy.context.evaluated_depsgraph_get()
    indices = {}
    for name in names:
        source = bpy.data.objects[name]
        obj = source.evaluated_get(graph)
        mesh = (
            obj.to_mesh(preserve_all_data_layers=True, depsgraph=graph)
            if checks
            else obj.to_mesh()
        )
        try:
            if not mesh.polygons:
                raise ValueError(f"{name}: empty evaluated mesh")
            if checks:
                checks.topology(source, mesh)
                transform = (
                    CONVERSION
                    if name == names[0]
                    else CONVERSION @ origin.inverted() @ source.matrix_world
                )
            else:
                indices = {}
                transform = CONVERSION @ origin.inverted() @ obj.matrix_world
            normal = transform.to_3x3().inverted().transposed()
            start = len(vertices)
            layer = mesh.uv_layers.active if not cloth else None
            if panel_uv and name in panel_uv:
                layer = mesh.uv_layers.get(panel_uv[name])
            if layer is None and (checks or panel_uv and name in panel_uv):
                raise ValueError(f"{name}: missing UV map")
            if cloth:
                add_panel(
                    vertices,
                    normals,
                    uv,
                    mesh,
                    transform,
                    layer,
                    source=source if checks else None,
                )
            mesh.calc_loop_triangles()
            for tri in mesh.loop_triangles:
                material = triangle_material(
                    source if checks else obj, tri, materials, cloth, checks
                )
                group = groups.setdefault(material, [])
                for li in reversed(tri.loops):
                    vi = mesh.loops[li].vertex_index
                    if cloth and not checks:
                        group.append(start + vi)
                        continue
                    point = transform @ mesh.vertices[vi].co
                    direction = (normal @ mesh.corner_normals[li].vector).normalized()
                    tex = layer.data[li].uv if layer else (0, 0)
                    if checks and (
                        not all(map(math.isfinite, (*point, *direction, *tex)))
                        or direction.length <= 0.99
                    ):
                        raise ValueError(f"{name}: invalid evaluated vertex/normal/UV")
                    if cloth:
                        index = start + vi
                        normals[index], uv[index] = tuple(direction), tuple(tex)
                    else:
                        index = add_corner(
                            indices, vertices, normals, uv, point, direction, tex
                        )
                    group.append(index)
                if checks:
                    validate_triangle(
                        name,
                        group[-3:],
                        vertices,
                        normals,
                        check_winding=checks.check_winding,
                    )
        finally:
            obj.to_mesh_clear()
    if checks:
        groups = {m: groups[m] for m in checks.materials if m in groups}
    return assembled(origin, vertices, normals, uv, groups)


def finish(role, material):
    inputs = next(
        node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED"
    ).inputs
    return dict(
        name=role,
        color=inputs["Base Color"].default_value[:3],
        metallic=inputs["Metallic"].default_value,
        smoothness=1 - inputs["Roughness"].default_value,
    )
