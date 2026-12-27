"""Cut catalog shared by the CLI and Blender workers; importing it needs no Blender."""

from dataclasses import dataclass
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


@dataclass(frozen=True)
class SpritsailCut:
    asset_path: Path
    source_path: Path
    class_name: str
    generate_cloth_uv: bool = False
    reef_fractions: tuple[float, ...] | None = None
    topsail: bool = False
    spar: bool = False
    topsail_hide_frame: int | None = 140
    reef_frames: tuple[int, ...] = (10, 60, 120, 180, 240)


CUTS = {
    "A": SpritsailCut(
        asset_path=ROOT / "assets/loose_foot_spritsail/loose_foot_spritsail-mkA.blend",
        source_path=ROOT
        / "src/Sails/LooseFootedSpritsail/Internal/Bakes/LooseFootedSpritsailMkABakedAsset.g.cs",
        class_name="LooseFootedSpritsailMkABakedAsset",
    ),
    "B": SpritsailCut(
        asset_path=ROOT / "assets/loose_foot_spritsail/loose_foot_spritsail-mkB.blend",
        source_path=ROOT
        / "src/Sails/LooseFootedSpritsail/Internal/Bakes/LooseFootedSpritsailMkBBakedAsset.g.cs",
        class_name="LooseFootedSpritsailMkBBakedAsset",
        generate_cloth_uv=True,
        reef_frames=(40, 60, 120, 180, 240),
    ),
    "C": SpritsailCut(
        asset_path=ROOT / "assets/loose_foot_spritsail/loose_foot_spritsail-mkC.blend",
        source_path=ROOT
        / "src/Sails/LooseFootedSpritsail/Internal/Bakes/LooseFootedSpritsailMkCBakedAsset.g.cs",
        class_name="LooseFootedSpritsailMkCBakedAsset",
        generate_cloth_uv=True,
        reef_frames=(40, 60, 120, 140, 160, 160, 220, 280, 340),
        reef_fractions=(0, 0.04, 0.16, 0.2, 0.25, 0.3, 8 / 15, 23 / 30, 1),
        topsail=True,
    ),
    "D": SpritsailCut(
        asset_path=ROOT / "assets/loose_foot_spritsail/loose_foot_spritsail-mkD.blend",
        source_path=ROOT
        / "src/Sails/LooseFootedSpritsail/Internal/Bakes/LooseFootedSpritsailMkDBakedAsset.g.cs",
        class_name="LooseFootedSpritsailMkDBakedAsset",
        generate_cloth_uv=True,
        reef_frames=(40, 60, 80, 120, 150, 150, 151, 180, 210, 240, 270),
        reef_fractions=(0, 0.05, 0.1, 0.15, 0.2, 0.25, 0.26, 0.4375, 0.625, 0.8125, 1),
        topsail=True,
        spar=True,
        topsail_hide_frame=None,
    ),
}


def get_cut(cut: str) -> SpritsailCut:
    try:
        return CUTS[cut.upper()]
    except KeyError:
        raise ValueError(
            f"Unsupported loose footed spritsail cut {cut!r}; supported: {', '.join(CUTS)}"
        ) from None
