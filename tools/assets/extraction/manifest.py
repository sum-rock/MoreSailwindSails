"""Resolve family defaults, optional variants and individual cuts for Blender and Python."""

import sys
from functools import cache
from pathlib import Path

from tools.assets.extraction.animation import channel
from tools.assets.extraction.extraction_model import BakeDefinition, Rigging
from tools.assets.extraction.extractor_factory import ExtractorFactory
from tools.assets.extraction.manifest_validator import ManifestValidator
from tools.assets.extraction.resource_factory import (
    ResourceFactory,
    canvas_layout,
    check_fields,
    name,
    named,
    optional,
    panel,
    section,
)
from tools.settings import ROOT


def merge(base, override):
    """Merge named sections. Lists such as frames and stages replace the inherited list."""
    result = base.copy()
    for key, value in override.items():
        if isinstance(value, dict) and isinstance(result.get(key), dict):
            value = merge(result[key], value)
        result[key] = value
    return result


@cache
def yaml_parser():
    try:
        from ruamel.yaml import YAML, YAMLError
    except ModuleNotFoundError:
        if "bpy" not in sys.modules:
            raise
        return blender_yaml()
    return YAML, YAMLError


def blender_yaml():
    # Blender runs a separate interpreter. Expose the project's pure Python YAML
    # package only during import, leaving Blender's own libraries in place.
    packages = next(
        (ROOT / ".venv").glob("lib/python*/site-packages/ruamel/yaml"), None
    )
    if packages is None:
        raise ValueError("Run uv sync --locked to install the bake tools")
    sys.path.insert(0, str(packages.parents[1]))
    try:
        from ruamel.yaml import YAML, YAMLError
    finally:
        sys.path.pop(0)
    return YAML, YAMLError


def read_manifest(path):
    YAML, YAMLError = yaml_parser()
    try:
        data = YAML(typ="safe").load(path)
    except YAMLError as error:
        raise ValueError(str(error)) from error
    if not isinstance(data, dict):
        raise ValueError("Expected a YAML mapping for the bake manifest")
    return data


def indexed(layer):
    return {**layer, "resources": ResourceFactory.index(layer.get("resources", []))}


class Manifest:
    @classmethod
    def definition(cls, path, family, kind, cut, entry, *, defaults, variant=None):
        try:
            base = indexed(defaults)
            options = indexed(entry)
            if kind.endswith("_struck"):
                # The roll has its own scene. Only its routes use deployed defaults.
                if "route" in options["resources"]:
                    routes = base["resources"].get("route", {})
                    options["resources"]["route"] = merge(
                        routes, options["resources"]["route"]
                    )
            else:
                if variant is not None:
                    base = merge(base, indexed(variant))
                options = merge(base, options)
            return cls.parse_definition(path, family, kind, cut, options)
        except (AttributeError, KeyError, TypeError, ValueError) as error:
            raise ValueError(f"{entry.get('asset', kind)}: {error}") from error

    @staticmethod
    def parse_definition(path, family, kind, cut, options):
        if (
            kind not in ExtractorFactory.families
            or not cut.isalnum()
            or cut != cut.upper()
        ):
            raise ValueError(f"Invalid bake kind or cut {kind}/{cut}")
        source = options.pop("source")
        asset = options.pop("asset")
        if (
            Path(source).name != source
            or not source.endswith(".blend")
            or not asset.isidentifier()
        ):
            raise ValueError(f"Invalid source or resource {source}, {asset}")
        cloth = options.pop("cloth", {})
        animation = options.pop("animation", {})
        groups = options.pop("resources")
        resources = ResourceFactory.create(groups)
        materials = options.pop("materials", {})
        rest_frame = options.pop("restFrame", 0)
        canvas = canvas_layout(options.pop("canvas"))
        check_fields(options, ())
        check_fields(materials, ("palette", "names", "baseNode", "aliases"))
        if not isinstance(materials.get("palette", []), list):
            raise ValueError("Expected a list of palette materials")
        item = BakeDefinition(
            family=family,
            kind=kind,
            cut=cut,
            source=path.parent / source,
            asset=asset,
            cloth=section("cloth", cloth, panel),
            materials=named(materials["names"]),
            aliases=named(materials.get("aliases", {})),
            base_node=optional(materials, "baseNode"),
            objects=resources["object"],
            canvas=canvas,
            rest_frame=rest_frame,
            measurements=resources["measurement"],
            motions=resources["motion"],
            sensors=resources["sensor"],
            bindings=resources["binding"],
            origins=resources["origin"],
            attachments=resources["attachment"],
            hardware=resources["hardware"],
            collections=resources["collection"],
            series=resources["series"],
            patterns=resources["pattern"],
            properties=resources["property"],
            animation=section("animation", animation, channel),
            rigging=Rigging(
                routes=resources["route"],
                fittings=resources["fitting"],
                spar=resources["spar"].get("spar"),
            ),
            palette=tuple(map(name, materials.get("palette", []))),
        )
        ManifestValidator(item).validated()
        contract = ExtractorFactory.contract(item.kind)
        contract.Validator(item).validated()
        for role in item.cloth.keys() - getattr(contract, "REFERENCE_PANELS", set()):
            if not item.cloth[role].material:
                raise ValueError(f"cloth.{role}: missing material")
        return item

    @classmethod
    def load(cls, path):
        data = read_manifest(path)
        family = data.pop("family")
        kind = data.pop("kind")
        command = name(data.pop("command", kind))
        if not command.isidentifier() or command.endswith("_struck"):
            raise ValueError(f"Invalid bake command {command}")
        version = data.pop("version")
        if (
            type(version) is not int
            or version != 3
            or not family.isidentifier()
            or kind.endswith("_struck")
        ):
            raise ValueError("Invalid bake version, family or kind")
        defaults = data.pop("defaults", {})
        variants = data.pop("variants", {})
        cuts = data.pop("cuts")
        if "A" not in cuts:
            raise ValueError("Missing default cut A")
        for cut, entry in cuts.items():
            try:
                entry = entry.copy()
                variant = variants[entry.pop("variant")] if "variant" in entry else None
                yield (
                    command,
                    cls.definition(
                        path,
                        family,
                        kind,
                        cut,
                        entry,
                        defaults=defaults,
                        variant=variant,
                    ),
                )
            except (AttributeError, KeyError, TypeError, ValueError) as error:
                raise ValueError(f"Cut {cut}: {error}") from error
        if "struck" in data:
            struck = data.pop("struck")
            yield (
                command + "_struck",
                cls.definition(
                    path, family, kind + "_struck", "A", struck, defaults=defaults
                ),
            )
        if data:
            raise ValueError(f"Unknown family fields: {', '.join(data)}")
