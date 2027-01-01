"""Pack deployed gaff parts, panel boundaries and reef poses."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.families.topsail_gaff.validators.topsail_gaff_part_validator import (
    TopsailGaffPartValidator,
)
from tools.assets.serializer.families.topsail_gaff.validators.topsail_gaff_ringtail_validator import (
    TopsailGaffRingtailValidator,
)
from tools.assets.serializer.validators.animation_validator import (
    AnimationValidator,
    ReefPoseValidator,
)
from tools.assets.serializer.validators.sensor_validator import SensorValidator


class TopsailGaffAssemblySerializer(BaseSerializer):
    def assembly(self, w, data):
        w.palette(data)
        w.fields(data, floats=("GaffLength",), vectors=("HalyardRoute",))
        for p, route in w.records("Routes", data["Routes"]):
            w.fields(route, prefix=p, strings=("name", "path"), floats=("width",))
            w.array(
                p + "corner", "i", [-1 if route["corner"] is None else route["corner"]]
            )
            w.array(p + "points", "3f", route["points"])


class TopsailGaffSerializer(TopsailGaffAssemblySerializer):
    kind = "gaff"
    validator_types = BaseSerializer.validator_types + (
        AnimationValidator,
        TopsailGaffPartValidator,
        TopsailGaffRingtailValidator,
        ReefPoseValidator,
        SensorValidator,
    )

    def encode(self, w):
        data = self.asset.data
        reef = self.asset.channels["reef"]
        self.assembly(w, data)
        w.wind(data, self.asset.sensors)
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
            w.part(name, self.asset.meshes[name])
        w.array("CanvasUV", "2f", data["CanvasUV"])
        w.array("SheetPath", "3f", data["SheetPath"])
        w.array("HoopVertices", "i", data["HoopVertices"])
        w.array("ReefAnchors", "i", data["ReefLines"]["anchors"])
        for p, line in w.records("ReefLines", data["ReefLines"]["lines"]):
            w.fields(line, prefix=p, floats=("diameter",), integers=("closed",))
            w.array(p + "samples", "f", [n for point in line["points"] for n in point])
        w.array("ReefFractions", "f", reef.fractions)
        strikes = reef.strikes
        w.array("TopsailStrikeFraction", "f", [strikes["topsail"]])
        if "ringtail" in strikes:
            for name in (
                "RingtailBoom",
                "RingtailClub",
                "RingtailBoomLashings",
                "RingtailClubTies",
            ):
                w.part(name, self.asset.meshes[name])
            w.fields(data, integers=("RingtailVertexStart", "RingtailTriangleStart"))
            w.array("RingtailStrikeFraction", "f", [strikes["ringtail"]])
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
