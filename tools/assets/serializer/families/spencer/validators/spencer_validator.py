from tools.assets.serializer.validators.base_validator import BaseValidator


class SpencerValidator(BaseValidator):
    def validated(self):
        if (
            self.asset.channels["reef"].fractions != (0, 0.5, 1)
            or len(self.data["poses"]) != 2
        ):
            raise ValueError("Expected two deployed poses and one struck target")
        for pose in self.data["poses"]:
            if len(pose["vertices"]) != 272 or len(pose["hanks"]) != 8:
                raise ValueError("Expected 272 vertices and eight hanks")
        if len(self.data["supports"]) != 2 or len(self.data["widths"]) != 2:
            raise ValueError("Expected two peak supports")


class SpencerStruckValidator(BaseValidator):
    def validated(self):
        if len(self.data["target"]) != 272 or len(self.data["hanks"]) != 8:
            raise ValueError("Expected a 272 vertex reef target and eight hanks")
