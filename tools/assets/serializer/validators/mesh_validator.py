"""Check indexed meshes, including nested hardware, before binary packing."""

from tools.assets.serializer.validators.base_validator import BaseValidator


class MeshValidator(BaseValidator):
    def validated(self):
        if "Vertices" in self.data:
            self.check(self.data, "asset")
        for name, mesh in self.asset.meshes.items():
            self.check(mesh, name)
        for i, fitting in enumerate(self.data.get("Fittings", ())):
            self.check(fitting["mesh"], f"Fittings[{i}]")

    def check(self, part, path):
        count = len(part["Vertices"])
        if (
            not count
            or len(part["UV"]) != count
            or ("Normals" in part and len(part["Normals"]) != count)
        ):
            raise ValueError(f"{path}: inconsistent mesh attributes")
        if "Triangles" in part:
            groups = [part["Triangles"]]
        else:
            if "Normals" not in part:
                raise ValueError(f"{path}: missing mesh normals")
            groups = part["SubmeshTriangles"]
            if len(groups) != len(part["Materials"]):
                raise ValueError(f"{path}: missing submesh material")
        if not groups:
            raise ValueError(f"{path}: empty mesh")
        for indices in groups:
            if (
                not indices
                or len(indices) % 3
                or any(type(i) is not int or i < 0 or i >= count for i in indices)
            ):
                raise ValueError(f"{path}: invalid triangles")
