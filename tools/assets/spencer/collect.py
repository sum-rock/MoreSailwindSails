"""Sample Spencer cloth in the moving swivel frame and collect its static hardware."""

import bpy
from mathutils import Matrix, Vector

from tools.assets.cloth import canvas, palette, panel
from tools.assets.mesh import CONVERSION, part


def sample_reef(definition):
    scene = bpy.context.scene
    objects = bpy.data.objects
    sail = objects[definition.cloth["main"].object_name]
    controls = objects["Spencer Controls"]
    reef = definition.animation["reef"]
    topology = [tuple(p.vertices) for p in objects["Sail"].data.polygons]
    poses = []
    wind = []
    # Advance the simulation in order even when the channel only stores a few poses.
    for frame in range(1, reef.frames[-1] + 1):
        scene.frame_set(frame)
        graph = bpy.context.evaluated_depsgraph_get()
        obj = sail.evaluated_get(graph)
        if frame not in reef.frames:
            continue
        if abs(controls["Reef"] - reef.fractions[len(poses)]) > 1e-4:
            raise ValueError(
                f"Reef control disagrees with the declared fraction at frame {frame}"
            )
        origin = CONVERSION @ controls.matrix_world.inverted()

        def marker(name):
            return origin @ objects[name + ".anim"].matrix_world.translation

        mesh = obj.data
        if (
            len(mesh.vertices) != 272
            or [tuple(p.vertices) for p in mesh.polygons] != topology
        ):
            raise ValueError(f"Spencer cloth topology changed at frame {frame}")
        transform = origin @ obj.matrix_world
        vertices = [transform @ v.co for v in mesh.vertices]
        for index, control in (
            (0, "ThroatControl"),
            (16, "PeakControl"),
            (255, "TackControl"),
            (271, "SheetLineAttachment"),
        ):
            if (vertices[index] - marker(control)).length > 0.01:
                raise ValueError(
                    f"Spencer corner {index} misses {control} at frame {frame}"
                )
        # The gathered grid and lashings come from the separate struck assembly.
        if frame != reef.frames[-1]:
            poses.append(
                dict(
                    vertices=vertices,
                    hanks=[marker(f"Hank{i:02}") for i in range(1, 9)],
                )
            )
            wind.append(marker("WindCenter"))
    return poses, wind


def collect(*, definition):
    poses, wind = sample_reef(definition)
    bpy.context.scene.frame_set(1)
    layer = bpy.context.view_layer
    for collection in layer.layer_collection.children:
        collection.exclude = collection.name == "Animation"
    layer.update()
    objects = bpy.data.objects
    origin = Matrix.Translation(objects["GaffAssembly"].matrix_world.translation)

    def point(name):
        return CONVERSION @ (origin.inverted() @ objects[name].matrix_world.translation)

    def hardware(names, frame=origin):
        return part(names=names, origin=frame)

    def names(collection):
        return [
            obj.name
            for obj in bpy.data.collections[collection].objects
            if obj.type != "EMPTY"
        ]

    # Keep the mast axis separate from the swivel axis. Only the collars
    # need to expand radially with the mast.
    collars = ["TrussHoop", "JackstayBracketCollar", "PeakSupportCollar"]
    deck = [
        "DeckBolt",
        "DeckEyebolt",
        "UpperDeadeye",
        "LowerDeadeye",
        "UpperStrop",
        "LowerStrop",
        "Lanyard",
        "Seizing00",
        "Seizing01",
        "Seizing02",
    ]
    standing = [
        n
        for n in names("Standing Rigging")
        if n not in collars + deck + ["Mast", "Jackstay"]
    ]
    # The deck is Blender Z=0. Keep the bolt's buried end below that plane.
    deck_frame = Matrix.Translation((origin.translation.x, origin.translation.y, 0))
    line_frame = Matrix.Translation(objects["Jackstay"].matrix_world.translation)
    gaff = names("Gaff") + ["SupportBand00", "SupportBand01"]
    shaft = Matrix.Translation((0, 0, origin.translation.z))
    sheave = objects["ReefBlockSheave"]
    block = [name for name in names("Reef tackle") if name.startswith("ReefBlock")]
    if (point("ReefLineAttachment") - point("Reef pendant eye")).length > 0.001:
        raise ValueError("Reef attachment misses the gaff block eye")
    # The two eyes rotate around transverse pins. Bake one eye in pin space
    # and check that both lines leave the serving at the same local station.
    splice_length = (point("PeakSupportControl00") - point("SpanPin00")).length
    splice = hardware(
        ["Span splice 00", "Span thimble 00"]
        + [f"Span seizing 00 {i}" for i in range(6)],
        objects["Span splice 00"].matrix_world,
    )
    for i in range(2):
        frame = objects[f"Span splice {i:02}"].matrix_world
        pin = point(f"SpanPin{i:02}")
        tail = objects[f"PeakSupportControl{i:02}"].matrix_world.translation
        end = CONVERSION @ (frame.inverted() @ tail)
        if (pin - point(f"Span splice {i:02}")).length > 0.0001 or (
            end - Vector((0, splice_length, 0))
        ).length > 0.0001:
            raise ValueError(f"Peak support {i} misses its pin or rope splice")
    parts = {
        "Splice": splice,
        "Block": hardware(block, Matrix.Translation(sheave.matrix_world.translation)),
        "ClewRing": hardware(
            ["Clew rope cringle", "Clew thimble"],
            Matrix.Translation(objects["SheetLineAttachment"].matrix_world.translation),
        ),
        "TackRing": hardware(
            ["Tack cringle"],
            Matrix.Translation(objects["TackControl"].matrix_world.translation),
        ),
        "Gaff": hardware(gaff),
        "Standing": hardware(standing),
        "Deck": hardware(deck, deck_frame),
        "Jackstay": hardware(["Jackstay"], line_frame),
        "Collars": hardware(["TrussHoop"], shaft),
        "Bracket": hardware(["JackstayBracketCollar"], shaft),
        "PeakCollar": hardware(
            ["PeakSupportCollar", "Peak pendant eye"],
            Matrix.Translation(objects["PeakSupportCollar"].matrix_world.translation),
        ),
        "Hank": hardware(
            ["Hank01", "HankTie01"],
            Matrix.Translation(objects["Hank01"].matrix_world.translation),
        ),
    }
    # Evaluated deadeye UVs vary by a few float bits across Blender runs.
    deck_part = parts["Deck"]
    deck_part["UV"] = [(round(u, 5), round(v, 5)) for u, v in deck_part["UV"]]
    # Retain the authored rest mesh for surface area, fittings and UVs.
    cloth = parts["Sail"] = part(names=["Sail"], origin=origin, cloth=True)
    mesh = objects["Sail"].data
    uv = [None] * len(mesh.vertices)
    for loop in mesh.loops:
        uv[loop.vertex_index] = tuple(mesh.uv_layers["ClothUV"].data[loop.index].uv)
    cloth["UV"] = uv
    return dict(
        parts=parts,
        Canvas=canvas(objects["Sail"]),
        Panel=panel(objects["Sail"]),
        Palette=list(palette(definition.palette)),
        poses=poses,
        reef=point("ReefLineAttachment"),
        block=point("ReefBlockSheave"),
        sheaveRadius=sheave.dimensions.y / 2,
        spliceLength=splice_length,
        peakEye=point("Peak pendant eye") - point("PeakSupportCollar"),
        wind=wind,
        widths=[objects[f"PeakSupport{i:02}"].data.bevel_depth * 2 for i in range(2)],
        supports=[point(f"SpanPin{i:02}") for i in range(2)],
        pivot=-origin.translation.y,
        deckDrop=origin.translation.z,
        lineFoot=line_frame.translation.z,
        radius=objects["Mast"].dimensions.x / 2,
        supportHeight=point("PeakSupportCollar").y,
    )
