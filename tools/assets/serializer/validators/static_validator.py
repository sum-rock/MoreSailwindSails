"""Static assemblies cannot carry animation samples."""

from tools.assets.serializer.validators.base_validator import BaseValidator


class StaticValidator(BaseValidator):
    def validated(self):
        if self.asset.channels:
            raise ValueError("Unexpected animation on static asset")
