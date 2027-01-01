from tools.assets.serializer.validators.base_validator import BaseValidator


class TopsailGaffRingtailValidator(BaseValidator):
    def validated(self):
        strikes = self.asset.channels["reef"].strikes
        if ("ringtail" in strikes) != ("ringtail" in self.asset.panels):
            raise ValueError("Ringtail panel and strike disagree")
        if "ringtail" in strikes:
            for role in (
                "RingtailBoom",
                "RingtailClub",
                "RingtailBoomLashings",
                "RingtailClubTies",
            ):
                if role not in self.asset.meshes:
                    raise ValueError(f"Missing ringtail component {role}")
            for key in ("RingtailVertexStart", "RingtailTriangleStart"):
                if key not in self.data:
                    raise ValueError(f"Missing ringtail component {key}")
            if not 0 < strikes["ringtail"] < strikes["topsail"] < 1:
                raise ValueError("Invalid ringtail strike sequence")
