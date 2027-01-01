"""Choose extraction implementations without importing Blender during discovery."""

from importlib import import_module


class ExtractorFactory:
    families = {
        "gaff": ("topsail_gaff", "TopsailGaffExtractor"),
        "gaff_struck": ("topsail_gaff", "TopsailGaffStruckExtractor"),
        "spencer": ("spencer", "SpencerExtractor"),
        "spencer_struck": ("spencer", "SpencerStruckExtractor"),
        "staysail": ("staysail", "StaysailExtractor"),
        "staysail_struck": ("staysail", "StaysailStruckExtractor"),
        "loose_foot_spritsail": ("loose_foot_spritsail", "LooseFootSpritsailExtractor"),
        "loose_foot_spritsail_struck": (
            "loose_foot_spritsail",
            "LooseFootSpritsailStruckExtractor",
        ),
        "flying_sail": ("flying_sail", "FlyingSailExtractor"),
    }

    @classmethod
    def module(cls, kind):
        try:
            family, _ = cls.families[kind]
        except KeyError:
            raise ValueError(f"Unknown extractor {kind}") from None
        return f"tools.assets.extraction.families.{family}"

    @classmethod
    def create(cls, definition):
        kind = definition.kind
        package = cls.module(kind)
        family, classname = cls.families[kind]
        suffix = "_struck" if kind.endswith("_struck") else ""
        module = import_module(f"{package}.{family}{suffix}_extractor")
        return getattr(module, classname)(definition=definition)

    @classmethod
    def canvas(cls, kind):
        name = "struck_canvas" if kind.endswith("_struck") else "canvas"
        return import_module(f"{cls.module(kind)}.{name}")

    @classmethod
    def contract(cls, kind):
        return import_module(f"{cls.module(kind)}.validation")
