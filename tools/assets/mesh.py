"""Combine evaluated meshes and bevelled curves in an authored fitting frame."""

import bpy
from mathutils import Matrix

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


def part(names, origin, cloth=False, *, materials=None, panel_uv=None):
    vertices, normals, uv, groups = [], [], [], {}
    graph = bpy.context.evaluated_depsgraph_get()
    for name in names:
        obj = bpy.data.objects[name].evaluated_get(graph)
        mesh = obj.to_mesh()
        try:
            if not mesh.polygons:
                raise ValueError(f"{name}: empty evaluated mesh")
            transform = CONVERSION @ origin.inverted() @ obj.matrix_world
            normal = transform.to_3x3().inverted().transposed()
            start = len(vertices)
            if cloth:
                for v in mesh.vertices:
                    p = transform @ v.co
                    vertices.append(tuple(p))
                    normals.append(tuple((normal @ v.normal).normalized()))
                    uv.append((-p.z / 50, p.y / 50))
                if isinstance(panel_uv, str) and panel_uv == name:
                    panel_uv = {name: mesh.uv_layers.active.name}
                if isinstance(panel_uv, dict) and name in panel_uv:
                    # Panel coordinates keep the raised head and both foot corners pinned during flutter.
                    for loop in mesh.loops:
                        uv[start + loop.vertex_index] = tuple(
                            mesh.uv_layers[panel_uv[name]].data[loop.index].uv
                        )
            mesh.calc_loop_triangles()
            indices = {}
            for tri in mesh.loop_triangles:
                source = obj.material_slots[tri.material_index].name
                if materials is None:
                    material = "Black" if source == "Black cord" else source
                else:
                    material = materials[source]
                group = groups.setdefault(material, [])
                for li in reversed(tri.loops):
                    vi = mesh.loops[li].vertex_index
                    if cloth:
                        group.append(start + vi)
                        continue
                    point = tuple(transform @ mesh.vertices[vi].co)
                    direction = tuple(
                        (normal @ mesh.corner_normals[li].vector).normalized()
                    )
                    tex = (
                        tuple(mesh.uv_layers.active.data[li].uv)
                        if mesh.uv_layers.active
                        else (0, 0)
                    )
                    group.append(
                        add_corner(
                            indices, vertices, normals, uv, point, direction, tex
                        )
                    )
        finally:
            obj.to_mesh_clear()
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


def palette(names):
    for name in names:
        yield finish(
            "Black" if name == "Black cord" else name, bpy.data.materials[name]
        )
