"""Express the roll in a unit-length stay frame, preserving transverse dimensions."""

from tools.assets.collector import BaseCollector
from tools.assets.staysail_struck.canvas import atlas


class StruckStaysailCollector(BaseCollector):
    def collect_cloth(self):
        panel = self.definition.cloth["main"]
        return dict(roll=self.part([panel.rest], self.origin(panel.origin)))

    def collect(self):
        parts = super().collect()
        if parts["ties"]["Materials"] != ["ties"]:
            raise ValueError(
                f"{self.definition.asset}: hardware.ties must use {self.definition.materials['ties']}"
            )
        data = dict(Vertices=[], Normals=[], UV=[], Triangles=[])
        for role in ("roll", "ties"):
            mesh = parts[role]
            start = len(data["Vertices"])
            data["Vertices"].extend(mesh["Vertices"])
            data["Normals"].extend(mesh["Normals"])
            data["UV"].extend(atlas(mesh["UV"], self.definition.canvas, role))
            (indices,) = mesh["SubmeshTriangles"]
            data["Triangles"].extend(start + i for i in indices)
        return data


def collect(*, definition):
    return StruckStaysailCollector(definition=definition).collect()
