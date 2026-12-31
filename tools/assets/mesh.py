"""Combine evaluated meshes and bevelled curves in an authored fitting frame."""

import bpy
from mathutils import Matrix

CONVERSION = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def part(names, origin, cloth=False, *, panel_uv=None):
    vertices, normals, uv, groups = [], [], [], {}
    graph = bpy.context.evaluated_depsgraph_get()
    for name in names:
        obj = bpy.data.objects[name].evaluated_get(graph)
        mesh = obj.to_mesh()
        try:
            transform = CONVERSION @ origin.inverted() @ obj.matrix_world
            normal = transform.to_3x3().inverted().transposed()
            start = len(vertices)
            if cloth:
                for v in mesh.vertices:
                    p = transform @ v.co
                    vertices.append(tuple(p))
                    normals.append(tuple((normal @ v.normal).normalized()))
                    uv.append((-p.z / 50, p.y / 50))
                if name == panel_uv:
                    # Panel coordinates keep the raised head and both foot corners pinned during flutter.
                    for loop in mesh.loops:
                        uv[start + loop.vertex_index] = tuple(
                            mesh.uv_layers.active.data[loop.index].uv
                        )
            mesh.calc_loop_triangles()
            indices = {}
            for tri in mesh.loop_triangles:
                materials = obj.material_slots
                material = (
                    materials[tri.material_index].name
                    if materials
                    else ("Black" if "Tie" in name else "DarkWood")
                )
                if material == "Black cord":
                    material = "Black"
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
                    key = (point, direction, tex)
                    if key not in indices:
                        indices[key] = len(vertices)
                        vertices.append(point)
                        normals.append(direction)
                        uv.append(tex)
                    group.append(indices[key])
        finally:
            obj.to_mesh_clear()
    return dict(
        RestTransform=CONVERSION @ origin @ CONVERSION,
        Vertices=vertices,
        Normals=normals,
        UV=uv,
        Materials=list(groups),
        SubmeshTriangles=list(groups.values()),
        BoundsMin=list(map(min, zip(*vertices))),
        BoundsMax=list(map(max, zip(*vertices))),
    )


def palette(names):
    for name in names:
        inputs = bpy.data.materials[name].node_tree.nodes["Principled BSDF"].inputs
        yield dict(
            name="Black" if name == "Black cord" else name,
            color=inputs["Base Color"].default_value[:3],
            metallic=inputs["Metallic"].default_value,
            smoothness=1 - inputs["Roughness"].default_value,
        )
