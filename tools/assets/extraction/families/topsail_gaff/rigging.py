"""Collect gaff fittings and the moving anchors of the Blender rope paths."""

from tools.assets.yaml_config import read_mapping
from tools.assets.extraction.mesh import CONVERSION
from tools.assets.extraction.fittings import route_points
from tools.assets.extraction.families.topsail_gaff.validation import GAFF_ROUTES
from tools.settings import ROOT


def routes(collector, scale):
    routes = collector.definition.rigging.routes
    mast = collector.origin("mast")
    frames = {"M": mast, "P": mast, "G": collector.origin("gaff")}
    # P follows the pinrails and stowed hoops at the lower mast radius.
    # M follows the upper mast, G the gaff and C a cloth corner.
    codes = {"Mast": "M", "Pinrail": "P", "Gaff": "G", "Cloth": "C"}
    # The first three route positions also index the runtime mast blocks.
    for key in GAFF_ROUTES:
        route = routes[key]
        name = route.object_name
        path = "".join(codes[anchor] for anchor in route.anchors)
        curve = collector.scene.objects[name]
        points = []
        for label, world in route_points(curve, route):
            anchor = codes[label]
            if anchor == "C":
                points.append((0, 0, 0))
            else:
                points.append((CONVERSION @ frames[anchor].inverted() @ world) * scale)
        yield dict(
            name=name,
            path=path,
            points=points,
            corner=route.corner,
            width=curve.data.bevel_depth * 2,
        )


def sheet_path(collector, scale):
    # The native winch replaces the example deck cleat at the last point.
    sheet = collector.objects["sheet"]
    deck = collector.origin("sheetBlock").inverted()
    boom = collector.origin("boom").inverted()
    family = collector.definition.family
    config = ROOT / "src/Sails" / family / "Configuration" / f"{family}.family.yaml"
    anchors = read_mapping(config)["rig"]["sheet"]["anchors"]
    if not anchors or anchors[-1] != "AngleController":
        raise ValueError(
            f"{config.name}: rig.sheet.anchors must end with AngleController"
        )
    frames = {"Boom": boom, "SheetBlock": deck}
    return [
        (CONVERSION @ frames[anchor] @ sheet.matrix_world @ point.co.xyz) * scale
        for anchor, point in zip(
            anchors[:-1], sheet.data.splines[0].points[:-1], strict=True
        )
    ]
