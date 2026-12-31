"""Pack deployed spritsail parts, fittings and reef poses."""

from tools.assets.rendering import Writer


def fittings(w, data):
    w.fields(data, vectors=("ReefLineAttachment", "SheetLineAttachment"))
    for p, f in w.records("Fittings", data["Fittings"]):
        w.fields(f, prefix=p, strings=("name", "kind"), integers=("vertex", "top"))
        w.part(p + "Mesh", f["mesh"], uv=False)


def bake(*, data, definition):
    reef = definition.animation["reef"]
    w = Writer("loose_foot_spritsail")
    fittings(w, data)
    w.palette(data)
    w.wind(
        data,
        definition.wind_centers,
    )
    w.fields(
        data,
        floats=("MastRadius", "CollarInnerRadius"),
        integers=("Tack", "Throat", "Peak", "Clew", "SheetVertex"),
    )
    w.fields(
        data["Panel"],
        prefix="Panel.",
        floats=("seam", "doubler", "cringle"),
        vectors=("darkening",),
    )
    w.array("Canvas", "2f", data["Canvas"])
    for p, route in w.records("Routes", data["Routes"]):
        w.fields(
            route,
            prefix=p,
            strings=("name", "material"),
            floats=("width",),
            integers=("closed", "top"),
        )
        anchors, points = zip(*route["points"])
        w.array(p + "anchors", "i", anchors)
        w.array(p + "points", "3f", points)
    for name in ("Sail", "Sprit", "SnotterAssembly", "RotationPlate"):
        w.part(name, data[name])
    if definition.rigging.spar:
        w.part("Spar", data["Spar"])
    # Without a fraction table the reader evenly spaces the poses.
    if "topsail" in definition.cloth or not reef.uniform:
        w.array("ReefFractions", "f", reef.fractions)
    if "topsail" in definition.cloth:
        w.fields(data, integers=("TopsailVertexStart", "TopsailTriangleStart"))
    for p, pose in w.records("ReefPoses", data["ReefPoses"]):
        w.array(p + "Vertices", "3f", pose[0])
        w.array(p + "SpritRotation", "4f", [pose[1]])
        if definition.rigging.spar:
            w.matrix(p + "SparTransform", pose[2])
    return w.finish()
