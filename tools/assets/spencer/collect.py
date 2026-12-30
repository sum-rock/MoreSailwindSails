"""Extract the three authored poses independently of the animation cloth cache."""

import bpy
from mathutils import Matrix, Vector

from tools.assets.cloth import canvas, palette, panel
from tools.assets.mesh import CONVERSION, part


def collect():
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
    parts = {
        "Gaff": hardware(gaff),
        "Standing": hardware(standing),
        "Deck": hardware(deck, deck_frame),
        "Jackstay": hardware(["Jackstay"], line_frame),
        "Collars": hardware(["TrussHoop"], shaft),
        "Bracket": hardware(["JackstayBracketCollar"], shaft),
        "PeakCollar": hardware(
            ["PeakSupportCollar"],
            Matrix.Translation(objects["PeakSupportCollar"].matrix_world.translation),
        ),
        "Hank": hardware(
            ["Hank01", "HankTie01"],
            Matrix.Translation(objects["Hank01"].matrix_world.translation),
        ),
        "Ties": hardware([f"Tie{i:02}.struck" for i in range(1, 6)]),
    }
    # Evaluated deadeye UVs vary by a few float bits across Blender runs.
    deck_part = parts["Deck"]
    deck_part["UV"] = [(round(u, 5), round(v, 5)) for u, v in deck_part["UV"]]
    poses = []
    topology = [tuple(p.vertices) for p in objects["Sail"].data.polygons]
    for suffix in ("", ".partial", ".struck"):
        name = "Sail" + suffix
        mesh = objects[name].data
        if (
            len(mesh.vertices) != 272
            or [tuple(p.vertices) for p in mesh.polygons] != topology
        ):
            raise ValueError(f"{name}: expected the matching 17 by 16 cloth grid")
        cloth = part(names=[name], origin=origin, cloth=True)
        vertices = cloth["Vertices"]
        for index, marker in [
            (0, "ThroatControl"),
            (16, "PeakControl"),
            (255, "TackControl" + suffix),
            (271, "SheetLineAttachment" + suffix),
        ]:
            if (Vector(vertices[index]) - point(marker)).length > 0.01:
                raise ValueError(f"{name}: corner {index} misses {marker}")
        hanks = [point(f"Hank{i:02}" + suffix) for i in range(1, 9)]
        if not suffix:
            parts["Sail"] = cloth
            # Use one UV per vertex across all reef poses, including the bundle.
            uv = [None] * len(vertices)
            for loop in mesh.loops:
                uv[loop.vertex_index] = tuple(
                    mesh.uv_layers["ClothUV"].data[loop.index].uv
                )
            cloth["UV"] = uv
        poses.append(dict(vertices=vertices, hanks=hanks))
    return dict(
        parts=parts,
        Canvas=canvas(objects["Sail"]),
        Panel=panel(objects["Sail"]),
        Palette=list(palette(("Metal", "DarkWood", "Rope"))),
        poses=poses,
        reef=point("ReefLineAttachment"),
        wind=[point("WindCenter"), point("WindCenter.partial")],
        widths=[objects[f"PeakSupport{i:02}"].data.bevel_depth * 2 for i in range(2)],
        supports=[point(f"PeakSupportControl{i:02}") for i in range(2)],
        pivot=-origin.translation.y,
        deckDrop=origin.translation.z,
        lineFoot=line_frame.translation.z,
        radius=objects["Mast"].dimensions.x / 2,
        supportHeight=point("PeakSupportCollar").y,
    )
