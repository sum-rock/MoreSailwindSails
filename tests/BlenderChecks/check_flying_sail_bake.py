"""Check the Flying Sail JSON pipeline without saving its source asset."""

from pathlib import Path
import sys

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root))
sys.path.insert(0, str(Path(__file__).resolve().parent))
from tools.assets.extraction.catalog import Catalog
from json_bake_checks import bake
from sail_bake_checks import check

definition = Catalog.resolve("flying_sail")
check(
    bake=lambda: bake(asset="flying_sail"),
    source_path=definition.output,
    object_name=definition.cloth["main"].object_name,
)
