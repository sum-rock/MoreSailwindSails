"""Pack deployed spritsail parts, fittings and reef poses."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.families.loose_foot_spritsail.validators.spritsail_validator import (
    SpritsailValidator,
)
from tools.assets.serializer.validators.animation_validator import (
    AnimationValidator,
    ReefPoseValidator,
)
from tools.assets.serializer.validators.sensor_validator import SensorValidator


class LooseFootSpritsailAssemblySerializer(BaseSerializer):
    def fittings(self, w, data):
        w.fields(data, vectors=("ReefLineAttachment", "SheetLineAttachment"))
        for p, f in w.records("Fittings", data["Fittings"]):
            w.fields(f, prefix=p, strings=("name", "kind"), integers=("vertex", "top"))
            w.part(p + "Mesh", f["mesh"], uv=False)


class LooseFootSpritsailSerializer(LooseFootSpritsailAssemblySerializer):
    kind = "loose_foot_spritsail"
    validator_types = BaseSerializer.validator_types + (
        AnimationValidator,
        SpritsailValidator,
        ReefPoseValidator,
        SensorValidator,
    )

    def encode(self, w):
        data = self.asset.data
        reef = self.asset.channels["reef"]
        self.fittings(w, data)
        w.palette(data)
        w.wind(
            data,
            self.asset.sensors,
        )
        w.fields(
            data,
            floats=("MastRadius", "CollarInnerRadius"),
            integers=("Tack", "Throat", "Peak", "Clew", "SheetVertex"),
        )
        w.array("CanvasUV", "2f", data["CanvasUV"])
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
            w.part(name, self.asset.meshes[name])
        if "Spar" in self.asset.meshes:
            w.part("Spar", self.asset.meshes["Spar"])
        # Without a fraction table the reader evenly spaces the poses.
        if "topsail" in self.asset.panels or not reef.uniform:
            w.array("ReefFractions", "f", reef.fractions)
        if "topsail" in self.asset.panels:
            w.fields(data, integers=("TopsailVertexStart", "TopsailTriangleStart"))
        for p, pose in w.records("ReefPoses", data["ReefPoses"]):
            w.array(p + "Vertices", "3f", pose[0])
            w.array(p + "SpritRotation", "4f", [pose[1]])
            if "Spar" in self.asset.meshes:
                w.matrix(p + "SparTransform", pose[2])
