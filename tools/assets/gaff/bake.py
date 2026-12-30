"""Pack deployed gaff parts, panel boundaries and reef poses."""

from tools.assets.gaff.authoring import (
    has_ringtail,
    reef_samples,
    strike_frames,
    wind_centers,
)
from tools.assets.rendering import Writer


def assembly(w, data):
    w.palette(data)
    w.fields(data, floats=("GaffLength",), vectors=("HalyardRoute",))
    for p, route in w.records("Routes", data["Routes"]):
        w.fields(route, prefix=p, strings=("name", "path"), floats=("width",))
        w.array(p + "corner", "i", [-1 if route["corner"] is None else route["corner"]])
        w.array(p + "points", "3f", route["points"])


def bake(*, data, cut):
    samples = dict(reef_samples(cut=cut))
    if len(data["ReefPoses"]) != len(samples):
        raise ValueError("Gaff reef samples do not match authored timing")
    w = Writer("gaff")
    assembly(w, data)
    w.wind(data, wind_centers(cut=cut))
    w.fields(
        data,
        floats=("BoomLength", "ReferenceMastRadius", "GaffJawReach"),
        integers=(
            "Tack",
            "Throat",
            "Peak",
            "Clew",
            "TopsailVertexStart",
            "TopsailTriangleStart",
        ),
        vectors=("HalyardTie", "SheetLineAttachment"),
    )
    for name in (
        "Sail",
        "Boom",
        "BoomFittings",
        "TopBlock",
        "SheetBlock",
        "GaffSpar",
        "BoomJaws",
        "GaffJaws",
    ):
        w.part(name, data[name])
    w.array("Canvas", "s", data["Canvas"]["Image"])
    w.array("CanvasUV", "2f", data["Canvas"]["UV"])
    w.array("SheetPath", "3f", data["SheetPath"])
    w.array("HoopVertices", "i", data["HoopVertices"])
    w.array("ReefAnchors", "i", data["ReefLines"]["anchors"])
    for p, line in w.records("ReefLines", data["ReefLines"]["lines"]):
        w.fields(line, prefix=p, floats=("diameter",), integers=("closed",))
        w.array(p + "samples", "f", [n for point in line["points"] for n in point])
    w.array("ReefFractions", "f", samples.values())
    strikes = strike_frames(cut=cut)
    w.array("TopsailStrikeFraction", "f", [samples[strikes["TopSail"]]])
    if has_ringtail(cut=cut):
        for name in (
            "RingtailBoom",
            "RingtailClub",
            "RingtailBoomLashings",
            "RingtailClubTies",
        ):
            w.part(name, data[name])
        w.fields(data, integers=("RingtailVertexStart", "RingtailTriangleStart"))
        w.array("RingtailStrikeFraction", "f", [samples[strikes["RingtailSail"]]])
        if "ForwardHalyard" in data:
            w.array("ForwardHalyard", "3f", data["ForwardHalyard"])
    for p, pose in w.records("ReefPoses", data["ReefPoses"]):
        w.array(p + "Vertices", "3f", pose["points"])
        w.matrix(p + "GaffSparTransform", pose["spar"])
        if "ClubTransform" in pose:
            for key in ("ClubTransform", "BoomTransform"):
                w.matrix(p + key, pose[key])
            w.fields(pose, prefix=p, integers=("ClubTiesVisible",))
            for key in ("Halyard", "ClewTie"):
                w.array(p + key, "3f", pose[key])
    return w.finish()
