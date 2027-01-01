"""Run the registered validators before encoding a family's runtime layout."""

from abc import ABC, abstractmethod

from tools.assets.asset_model import Asset
from tools.assets.serializer.component_writer import ComponentWriter
from tools.assets.serializer.validators.base_validator import BaseValidator
from tools.assets.serializer.validators.mesh_validator import MeshValidator


class BaseSerializer(ABC):
    kind: str
    validator_types: tuple[type[BaseValidator], ...] = (MeshValidator,)

    def __init__(self, asset: Asset):
        self.asset = asset
        self.validators: list[BaseValidator] = []
        for validator_type in self.validator_types:
            self.register(validator_type(asset))

    def register(self, validator: BaseValidator):
        if validator.asset is not self.asset:
            raise ValueError("Validator belongs to a different asset")
        self.validators.append(validator)

    def validate(self) -> None:
        for validator in self.validators:
            validator.validated()

    def serialize(self) -> bytes:
        try:
            self.validate()
            writer = ComponentWriter(self.kind)
            self.encode(writer)
            return writer.finish()
        except (ValueError, KeyError, IndexError, TypeError) as error:
            raise ValueError(f"{self.kind}: {error}") from error

    @abstractmethod
    def encode(self, writer: ComponentWriter) -> None:
        """Write the sections required by this runtime reader."""
