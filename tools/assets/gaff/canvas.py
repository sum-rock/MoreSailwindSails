"""Flatten the authored flax shader into dye multipliers, keeping solver UVs intact."""

import base64
import gzip

import bpy
import numpy as np

SIZE = 1024
STRIP = 32


def shader():
    return {node.label: node for node in bpy.data.materials["Cloth"].node_tree.nodes}


def shade(nodes, u, distance, band=0):
    layers = (u % 1 < nodes["Felled seam"].inputs[1].default_value).astype(int)
    for label in ("Corner doubler", "Cringle reinforcement"):
        layers += distance < nodes[label].inputs[1].default_value
    layers += band
    mix = nodes["Flax canvas"].inputs
    base, dark = (np.array(mix[i].default_value[:3]) for i in (1, 2))
    tint = nodes["Shading"].inputs[1].default_value * (1 - dark / base)
    return np.rint(255 * (1 - layers[..., None] * tint)).clip(0, 255).astype("uint8")


def encode(pixels):
    return base64.b64encode(gzip.compress(pixels.tobytes(), mtime=0)).decode("ascii")


def coordinates(mesh, name):
    layer = mesh.uv_layers[name]
    result = np.full((len(mesh.vertices), 2), np.nan)
    for loop in mesh.loops:
        value = layer.data[loop.index].uv
        old = result[loop.vertex_index]
        if np.isfinite(old[0]) and tuple(old) != tuple(value):
            raise ValueError(f"Split {name} on {mesh.name}")
        old[:] = value
    if not np.isfinite(result).all():
        raise ValueError(f"Missing {name} on {mesh.name}")
    return result


def deployed(cloth):
    # Bottom strip belongs to the shared roll. Give the main the full width
    # and put the two independently struck panels side by side above it.
    nodes = shader()
    pixels = np.full((SIZE, SIZE, 3), 255, dtype="uint8")
    uv = []
    for name, rect in zip(
        cloth, [(0, STRIP, SIZE, 544), (0, 544, 512, SIZE), (512, 544, SIZE, SIZE)]
    ):
        obj = bpy.data.objects[name]
        mesh = obj.data
        yz = np.array([(obj.matrix_world @ v.co).yz[:] for v in mesh.vertices])
        lo, hi = np.array(rect[:2]) + 4, np.array(rect[2:]) - 4
        xy = lo + (yz - yz.min(axis=0)) / np.ptp(yz, axis=0) * (hi - lo)
        uv.extend((xy / SIZE).tolist())
        layout = coordinates(mesh, "Canvas layout")
        reef = coordinates(mesh, "Reef layout")[:, 1] if name == cloth[0] else None
        mesh.calc_loop_triangles()
        for tri in mesh.loop_triangles:
            ids = list(tri.vertices)
            corners = xy[ids]
            x0, y0 = np.floor(corners.min(axis=0)).astype(int)
            x1, y1 = np.ceil(corners.max(axis=0)).astype(int)
            y, x = np.mgrid[y0:y1, x0:x1]
            ab = (np.stack((x, y), axis=-1) + 0.5 - corners[2]) @ np.linalg.inv(
                corners[:2] - corners[2]
            )
            weights = np.dstack((ab, 1 - ab.sum(axis=2)))
            inside = weights.min(axis=2) >= -1e-7
            w = weights[inside]
            u, d = (w @ layout[ids]).T
            band = 0
            if reef is not None:
                height = w @ reef[ids]
                band = np.zeros(len(height), dtype=bool)
                for label in ("Reef band 1", "Reef band 2"):
                    inputs = nodes[label].inputs
                    band |= (
                        abs(height - inputs[1].default_value) <= inputs[2].default_value
                    )
            pixels[y[inside], x[inside]] = shade(nodes, u, d, band)
    return dict(UV=uv, Image=encode(pixels[STRIP:]))


def roll(part, *, object_name):
    # The roll is wrapped along one axis. Interpolate its evaluated layout
    # along that axis, including the doubled cloth at both ends.
    obj = bpy.data.objects[object_name]
    layout = coordinates(obj.data, "Canvas layout")
    z = np.array(part["Vertices"])[:, 2]
    indices = np.unique(part["SubmeshTriangles"][0])
    t = (z[indices] - z[indices].min()) / np.ptp(z[indices])
    for i, x in zip(indices, t, strict=True):
        part["UV"][i] = ((0.5 + x * (SIZE - 1)) / SIZE, STRIP * 0.5 / SIZE)
    y = np.array([v.co.y for v in obj.data.vertices])
    order = y.argsort()
    u, d = (
        np.interp(np.linspace(y.min(), y.max(), SIZE), y[order], values[order])
        for values in layout.T
    )
    return encode(np.tile(shade(shader(), u, d), (STRIP, 1, 1)))
