from tools.assets.serializer.validators.base_validator import BaseValidator


class TopsailGaffPartValidator(BaseValidator):
    def validated(self):
        for role in (
            "Sail",
            "Boom",
            "BoomFittings",
            "TopBlock",
            "SheetBlock",
            "GaffSpar",
            "BoomJaws",
            "GaffJaws",
        ):
            if role not in self.asset.meshes:
                raise ValueError(f"Missing gaff part {role}")
        if "topsail" not in self.asset.channels["reef"].strikes:
            raise ValueError("Missing topsail strike")
