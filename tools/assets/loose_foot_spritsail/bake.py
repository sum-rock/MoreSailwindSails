"""Pack deployed spritsail parts, fittings and reef poses."""

from tools.assets.rendering import Writer


def fittings(w, data):
    w.fields(data, vectors=("ReefLineAttachment", "SheetLineAttachment"))
    for p, f in w.records("Fittings", data["Fittings"]):
        w.fields(f, prefix=p, strings=("name", "kind"), integers=("vertex", "top"))
        w.part(p + "Mesh", f["mesh"], uv=False)


def bake(*, data, definition):
    options = definition.settings
    w = Writer("loose_foot_spritsail")
    fittings(w, data)
    w.palette(data)
    w.wind(
        data,
        ("WindCenter", "WindCenterMain") if options.topsail else ("WindCenter",),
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
    if options.spar:
        w.part("Spar", data["Spar"])
    if options.reef_fractions:
        w.array("ReefFractions", "f", options.reef_fractions)
        w.fields(data, integers=("TopsailVertexStart", "TopsailTriangleStart"))
    for p, pose in w.records("ReefPoses", data["ReefPoses"]):
        w.array(p + "Vertices", "3f", pose[0])
        w.array(p + "SpritRotation", "4f", [pose[1]])
        if options.spar:
            w.matrix(p + "SparTransform", pose[2])
    return w.finish()
