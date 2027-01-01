from tools.assets.serializer.validators.base_validator import BaseValidator


class SpritsailValidator(BaseValidator):
    def validated(self):
        if "Spar" in self.asset.meshes and "topsail" not in self.asset.panels:
            raise ValueError("A spar requires a topsail")
        length = 3 if "Spar" in self.asset.meshes else 2
        if any(len(pose) != length for pose in self.data["ReefPoses"]):
            raise ValueError("Inconsistent spritsail pose transforms")


class SpritsailStruckValidator(BaseValidator):
    def validated(self):
        if self.data["SpritLength"] <= 0:
            raise ValueError("Expected positive struck sprit length")
