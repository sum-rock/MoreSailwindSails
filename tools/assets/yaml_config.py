"""Read YAML mappings in the project environment or Blender."""

import sys
from functools import cache

from tools.settings import ROOT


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


def read_mapping(path):
    YAML, YAMLError = yaml_parser()
    try:
        data = YAML(typ="safe").load(path)
    except YAMLError as error:
        raise ValueError(f"{path}: {error}") from error
    if not isinstance(data, dict):
        raise ValueError(f"{path}: Expected a YAML mapping")
    return data
