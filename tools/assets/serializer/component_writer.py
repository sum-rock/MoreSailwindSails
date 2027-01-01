"""Encode the compound records shared by multiple runtime readers."""

from tools.assets.asset_model import MeshPart
from tools.assets.serializer.writer.writer import Writer


class ComponentWriter(Writer):
    def fields(
        self, data, *, prefix="", floats=(), integers=(), vectors=(), strings=()
    ):
        for key in floats:
            self.array(prefix + key, "f", [data[key]])
        for key in integers:
            self.array(prefix + key, "i", [data[key]])
        for key in vectors:
            self.array(prefix + key, "3f", [data[key]])
        for key in strings:
            self.array(prefix + key, "s", data[key])

    def records(self, name, items):
        self.array(name + ".count", "i", [len(items)])
        for index, item in enumerate(items):
            yield f"{name}.{index}.", item

    def matrix(self, name, columns):
        self.array(name, "16f", [[n for column in columns for n in column]])

    def part(self, name, part: MeshPart, *, uv=True):
        p = name + "."
        self.matrix(p + "RestTransform", part["RestTransform"])
        self.fields(part, prefix=p, vectors=("BoundsMin", "BoundsMax"))
        for field in ("Vertices", "Normals"):
            self.array(p + field, "3f", part[field])
        if uv:
            self.array(p + "UV", "2f", part["UV"])
        for group, (material, indices) in self.records(
            p + "Submesh",
            list(zip(part["Materials"], part["SubmeshTriangles"], strict=True)),
        ):
            self.array(group + "Material", "s", material)
            self.array(group + "Triangles", "i", indices)

    def palette(self, data):
        for p, finish in self.records("Palette", data["Palette"]):
            self.fields(
                finish,
                prefix=p,
                strings=("name",),
                vectors=("color",),
                floats=("metallic", "smoothness"),
            )

    def wind(self, data, names):
        for name in names:
            self.array(name + ".Position", "3f", [data[name]["Position"]])
            self.array(name + ".Rotation", "4f", [data[name]["Rotation"]])

    def grid(self, data, channels, *, epsilon=0):
        self.array("UV", "2f", data["UV"])
        self.array("Triangles", "i", data["Triangles"])
        self.array("Center", "3f", [data["Center"]])
        self.array("WindRotation", "4f", [data["WindRotation"]])
        poses = dict(data["Poses"])
        for name, frames in channels:
            for p, frame in self.records(name, frames):
                self.array(p + "Vertices", "3f", poses[frame], epsilon=epsilon)
