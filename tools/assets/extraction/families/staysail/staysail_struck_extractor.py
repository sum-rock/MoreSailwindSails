"""Express the roll in a unit-length stay frame, preserving transverse dimensions."""

from tools.assets.extraction.base_extractor import BaseExtractor
from tools.assets.extraction.families.staysail.struck_canvas import atlas


class StaysailStruckExtractor(BaseExtractor):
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
