"""Validators examine one extracted asset before a writer is allocated."""

from abc import ABC, abstractmethod

from tools.assets.asset_model import Asset


class BaseValidator(ABC):
    def __init__(self, asset: Asset):
        self.asset = asset
        self.data = asset.data

    @abstractmethod
    def validated(self) -> None:
        """Return normally on success or raise ValueError describing the violated contract."""
