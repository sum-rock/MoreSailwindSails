"""Discover available bake commands and resolve a requested cut."""

from functools import cache
from tools.assets.extraction.manifest import Manifest
from tools.settings import ROOT


class Catalog:
    @staticmethod
    def load(directory):
        catalog = {}
        resources = set()
        for path in sorted(directory.glob("*/*.bake.yaml")):
            try:
                for command, item in Manifest.load(path):
                    cuts = catalog.setdefault(command, {})
                    if item.cut in cuts or item.asset in resources:
                        raise ValueError(
                            f"Duplicate bake {command}/{item.cut} or resource {item.asset}"
                        )
                    cuts[item.cut] = item
                    resources.add(item.asset)
            except (AttributeError, KeyError, TypeError, ValueError) as error:
                raise ValueError(f"{path}: {error}") from error
        return catalog

    @classmethod
    @cache
    def all(cls):
        return cls.load(ROOT / "assets")

    @classmethod
    def resolve(cls, kind, cut="A"):
        try:
            return cls.all()[kind][cut.upper()]
        except KeyError:
            raise ValueError(f"Unsupported bake {kind} cut {cut}") from None
