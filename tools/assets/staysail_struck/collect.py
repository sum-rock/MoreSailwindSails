"""Express the roll in a unit-length stay frame, preserving transverse dimensions."""

from mathutils import Matrix, Vector

from tools.assets.collector import BaseCollector
from tools.assets.staysail_struck.canvas import atlas, CLOTH, TIES


class StruckStaysailCollector(BaseCollector):
    def collect_cloth(self):
        panel = self.definition.cloth["main"]
        return dict(roll=self.part([panel.rest], self.origin(panel.origin)))

    def collect(self):
        # Local Z follows the head. Y is the mast direction projected off the stay.
        head = Vector((13.8, 0, 5.022789))
        up = Vector((-head.z, 0, head.x)).normalized()
        self.origins["stay"] = Matrix(((0, -1, 0), head, up)).transposed().to_4x4()
        parts = super().collect()
        if parts["ties"]["Materials"] != ["ties"]:
            raise ValueError(
                f"{self.definition.asset}: hardware.ties must use {self.definition.materials['ties']}"
            )
        data = dict(Vertices=[], Normals=[], UV=[], Triangles=[])
        for role, span in [("roll", CLOTH), ("ties", TIES)]:
            mesh = parts[role]
            start = len(data["Vertices"])
            data["Vertices"].extend(mesh["Vertices"])
            data["Normals"].extend(mesh["Normals"])
            data["UV"].extend(atlas(mesh["UV"], span))
            (indices,) = mesh["SubmeshTriangles"]
            data["Triangles"].extend(start + i for i in indices)
        return data


def collect(*, definition):
    return StruckStaysailCollector(definition=definition).collect()
