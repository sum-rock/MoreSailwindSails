"""Bind the authored reef paths to the same triangles used by the moving cloth."""

import numpy as np
from mathutils import Vector
from tools.assets.extraction.canvas import coordinates
from tools.assets.extraction.mesh import CONVERSION


def collect(collector, scale):
    main = collector.objects["main"]
    props = collector.definition.properties
    mesh = main.data
    mesh.calc_loop_triangles()
    triangles = np.array([tuple(t.vertices) for t in mesh.loop_triangles])
    uv = coordinates(mesh, props["reefUV"])[triangles]
    inverse = np.linalg.inv(uv[:, :2] - uv[:, 2:3])
    vertices = np.array([tuple(main.matrix_world @ v.co) for v in mesh.vertices])
    paths = []
    for obj in collector.collections["reef"].objects:
        nodes = obj.modifiers[props["modifier"]].node_group.nodes
        profile = next((n for n in nodes if n.label == props["profile"]), None)
        if profile is None:
            raise ValueError(f"{obj.name}: missing profile {props['profile']}")
        diameter = profile.inputs["Radius"].default_value * 2 * scale
        m = obj.data
        attrs = m.attributes
        anchors = np.array([tuple(v.vector)[:2] for v in attrs[props["anchor"]].data])
        ab = np.einsum("pti,tij->ptj", anchors[:, None, :] - uv[None, :, 2], inverse)
        w = np.dstack((ab, 1 - ab.sum(axis=2)))
        selected = w.min(axis=2).argmax(axis=1)
        path = []
        # Each spline is an ordered strip of edges in the source mesh.
        edges = {tuple(e.vertices) for e in m.edges}
        if any(b != a + 1 for a, b in edges):
            raise ValueError(f"{obj.name}: expected ordered reef paths")
        for i, v in enumerate(m.vertices):
            tri = selected[i]
            weights = w[i, tri]
            if weights.min() < -1e-5:
                raise ValueError(f"{obj.name}: anchor {i} outside mainsail")
            weights = np.maximum(weights, 0)
            weights /= weights.sum()
            ids = triangles[tri]
            p = Vector(weights @ vertices[ids])
            p.x += attrs[props["offset"]].data[i].value
            boom = attrs[props["weight"]].data[i].value
            point = CONVERSION @ p.lerp(obj.matrix_world @ v.co, boom) * scale
            # Unity expects descending weights. The final bone follows the boom.
            influences = sorted(
                zip(
                    [*(weights * (1 - boom)), boom], [*ids, len(vertices)], strict=True
                ),
                reverse=True,
            )
            path.append(
                [
                    *point,
                    *(int(j) for _, j in influences),
                    *(float(x) for x, _ in influences),
                ]
            )
            if (i, i + 1) in edges:
                continue
            if len(path) < 2:
                raise ValueError(f"{obj.name}: isolated point {i}")
            closed = (Vector(path[0][:3]) - Vector(path[-1][:3])).length < 1e-5
            if closed:
                path.pop()
                # Keep round eyes and boom turns smooth without carrying every
                # Blender preview subdivision into the shared runtime mesh.
                if len(path) == 24:
                    path = path[::2]
            paths.append(dict(points=path, closed=closed, diameter=diameter))
            path = []
    # Share a single set of anchors across every cringle, tail and pendant.
    bones = sorted(
        {index for path in paths for point in path["points"] for index in point[3:7]}
    )
    if bones[-1] != len(vertices):
        raise ValueError("Reef pendants must have boom attachments")
    indices = {v: i for i, v in enumerate(bones)}
    for path in paths:
        for point in path["points"]:
            point[3:7] = [indices[v] for v in point[3:7]]
    return dict(lines=paths, anchors=bones[:-1])
