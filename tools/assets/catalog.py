"""Resolve authored bake definitions in both Blender and the host Python process."""

from dataclasses import dataclass
from functools import cache
import json
from pathlib import Path

from tools.assets.gaff.authoring import GaffSettings
from tools.assets.rendering import KINDS
from tools.settings import ROOT


@dataclass(frozen=True)
class GridSettings:
    object_name: str
    sheet: tuple[int, ...]
    reef_in: tuple[int, ...]
    reef_out: tuple[int, ...]

    @property
    def channels(self):
        return (
            ("Sheet", self.sheet),
            ("ReefIn", self.reef_in),
            ("ReefOut", self.reef_out),
        )

    @property
    def frames(self):
        return set(self.sheet + self.reef_in + self.reef_out)


@dataclass(frozen=True)
class SpritsailSettings:
    reef_frames: tuple[int, ...]
    reef_fractions: tuple[float, ...] | None
    generate_cloth_uv: bool
    topsail: bool
    spar: bool
    topsail_hide_frame: int | None


@dataclass(frozen=True)
class BakeDefinition:
    family: str
    kind: str
    cut: str
    source: Path
    asset: str
    settings: GridSettings | SpritsailSettings | GaffSettings | None

    @property
    def output(self):
        directory = ROOT / "src"
        if self.kind != "stay":
            directory /= "Sails"
        directory = directory / self.family / "Internal"
        if self.kind not in ("stay", "flying_sail"):
            directory /= "Bakes"
        return directory / (self.asset + ".g.mesh")


def positive(value):
    if type(value) is not int or value <= 0:
        raise ValueError(f"Expected a positive frame number or interval, got {value!r}")
    return value


def frames(values, *, allow_holds=False):
    if not isinstance(values, list) or len(values) < 2:
        raise ValueError("Expected at least two animation frames")
    result = tuple(positive(v) for v in values)
    if any(a > b or (a == b and not allow_holds) for a, b in zip(result, result[1:])):
        raise ValueError("Animation frames are out of order")
    return result


def flag(options, name):
    value = options.pop(name, False)
    if type(value) is not bool:
        raise ValueError(f"Expected boolean {name}")
    return value


def settings(kind, options):
    if kind in ("staysail", "flying_sail"):
        name = options.pop("objectName")
        sheet = frames(options.pop("sheet"))
        reef = frames(options.pop("reefIn"))
        if kind == "staysail":
            offset = positive(options.pop("easedOffset"))
            eased = tuple(f + offset for f in reef)
        else:
            eased = frames(options.pop("reefOut"))
        if not isinstance(name, str) or not name.strip():
            raise ValueError("Expected a Blender object name")
        if (
            len(sheet) != (3 if kind == "staysail" else 6)
            or len(reef) != len(eased)
            or (kind == "flying_sail" and len(reef) != 6)
        ):
            raise ValueError("Invalid animation channel lengths")
        return GridSettings(object_name=name, sheet=sheet, reef_in=reef, reef_out=eased)
    if kind == "gaff":
        timing = GaffSettings(
            billow_frame=positive(options.pop("billowFrame")),
            strike_duration=positive(options.pop("strikeDuration")),
            hold_duration=positive(options.pop("holdDuration")),
            sample_interval=positive(options.pop("sampleInterval")),
            main_duration=positive(options.pop("mainDuration")),
            ringtail=flag(options, "ringtail"),
        )
        if (
            timing.strike_duration % timing.sample_interval
            or timing.main_duration % timing.sample_interval
        ):
            raise ValueError("Gaff sampling must include the end of each stage")
        return timing
    if kind == "loose_foot_spritsail":
        samples = frames(options.pop("reefFrames"), allow_holds=True)
        fractions = options.pop("reefFractions", None)
        top = flag(options, "topsail")
        spar = flag(options, "spar")
        hide = options.pop("topsailHideFrame", None)
        if top != (fractions is not None) or (not top and (spar or hide is not None)):
            raise ValueError("Inconsistent topsail settings")
        if fractions is not None:
            if (
                not isinstance(fractions, list)
                or len(fractions) != len(samples)
                or any(type(v) not in (float, int) for v in fractions)
                or fractions[0] != 0
                or fractions[-1] != 1
                or not all(a < b for a, b in zip(fractions, fractions[1:]))
            ):
                raise ValueError(
                    "Expected increasing reef fractions from 0 to 1 matching reef frames"
                )
        return SpritsailSettings(
            reef_frames=samples,
            reef_fractions=tuple(fractions) if fractions else None,
            generate_cloth_uv=flag(options, "generateClothUV"),
            topsail=top,
            spar=spar,
            topsail_hide_frame=positive(hide) if hide is not None else None,
        )


def unique_fields(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Duplicate field or cut {key}")
        result[key] = value
    return result


def definition(path, family, kind, cut, options):
    if kind not in KINDS or not cut.isalnum() or cut != cut.upper():
        raise ValueError(f"Invalid bake kind or cut {kind}/{cut}")
    source = options.pop("source")
    asset = options.pop("asset")
    if (
        Path(source).name != source
        or not source.endswith(".blend")
        or not asset.isidentifier()
    ):
        raise ValueError(f"Invalid source or resource {source}, {asset}")
    config = settings(kind, options)
    if options:
        raise ValueError(f"Unknown {kind} settings: {', '.join(options)}")
    return BakeDefinition(
        family=family,
        kind=kind,
        cut=cut,
        source=path.parent / source,
        asset=asset,
        settings=config,
    )


def load_family(path):
    data = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_fields)
    family = data.pop("family")
    kind = data.pop("kind")
    version = data.pop("version")
    if (
        type(version) is not int
        or version != 1
        or not family.isidentifier()
        or kind.endswith("_struck")
    ):
        raise ValueError("Invalid bake version, family or kind")
    defaults = data.pop("defaults", {})
    cuts = data.pop("cuts")
    if "A" not in cuts:
        raise ValueError("Missing default cut A")
    for cut, entry in cuts.items():
        try:
            yield definition(path, family, kind, cut, {**defaults, **entry})
        except (AttributeError, KeyError, TypeError, ValueError) as error:
            raise ValueError(f"Cut {cut}: {error}") from error
    if "struck" in data:
        yield definition(path, family, kind + "_struck", "A", data.pop("struck"))
    if data:
        raise ValueError(f"Unknown family fields: {', '.join(data)}")


def load_catalog(directory):
    catalog = {}
    resources = set()
    for path in sorted(directory.glob("*/*.bake.json")):
        try:
            for item in load_family(path):
                cuts = catalog.setdefault(item.kind, {})
                if item.cut in cuts or item.asset in resources:
                    raise ValueError(
                        f"Duplicate bake {item.kind}/{item.cut} or resource {item.asset}"
                    )
                cuts[item.cut] = item
                resources.add(item.asset)
        except (AttributeError, KeyError, TypeError, ValueError) as error:
            raise ValueError(f"{path}: {error}") from error
    return catalog


@cache
def catalog():
    return load_catalog(ROOT / "assets")


def resolve(kind, cut="A"):
    try:
        return catalog()[kind][cut.upper()]
    except KeyError:
        raise ValueError(f"Unsupported bake {kind} cut {cut}") from None
