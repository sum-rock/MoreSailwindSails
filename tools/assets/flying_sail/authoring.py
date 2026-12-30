"""Flying Sail object name and authoring paths."""

from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OBJECT_NAME = "Fishermans Flying Sail"
ASSET_PATH = ROOT / "assets/flying_sail/fishermans_flying_sail.blend"
SOURCE_PATH = (
    ROOT
    / "src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailBakedMesh.g.mesh"
)

# Both reef channels run from set to struck, so setting plays in reverse.
CHANNELS = (
    ("Sheet", tuple(range(100, 201, 20))),
    ("ReefIn", tuple(range(500, 601, 20))),
    ("ReefOut", tuple(range(250, 351, 20))),
)
