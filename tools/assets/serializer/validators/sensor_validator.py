"""Check the runtime sensor set required by each panel arrangement."""

from tools.assets.serializer.validators.base_validator import BaseValidator


class SensorValidator(BaseValidator):
    def validated(self):
        expected = {"WindCenter"}
        if "topsail" in self.asset.panels:
            expected.add("WindCenterMain")
        if "ringtail" in self.asset.panels:
            expected.add("WindCenterMainTop")
        if not expected.issubset(self.asset.sensors):
            raise ValueError(
                f"Missing wind sensors {sorted(expected.difference(self.asset.sensors))}"
            )
        for name in self.asset.sensors:
            marker = self.data[name]
            if len(marker["Position"]) != 3 or len(marker["Rotation"]) != 4:
                raise ValueError(f"{name}: invalid wind sensor transform")
