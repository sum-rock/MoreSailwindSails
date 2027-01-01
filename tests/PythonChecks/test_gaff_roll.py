"""Check the standalone struck bake against the reduced Blender geometry."""

import shutil

import numpy as np
import pytest

from tools.assets import runner
from tools.assets.extraction.catalog import Catalog


@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
def test_shared_gaff_roll():
    asset, _ = runner.extract(
        blender="blender",
        source=Catalog.resolve("gaff_struck").source,
        asset="gaff_struck",
        cut="A",
    )
    roll = asset.meshes["Roll"]
    assert roll["Materials"] == ["Cloth", "Black"]
    cloth, ties = roll["SubmeshTriangles"]
    assert (len(cloth) // 3, len(ties) // 3) == (4768, 6384)
    # Separate the six bands along the boom, independent of mesh vertex order.
    z = np.unique(np.asarray(roll["Vertices"])[ties, 2])
    bands = np.split(z, np.flatnonzero(np.diff(z) > 0.5) + 1)
    np.testing.assert_allclose(
        [(band[0], band[-1]) for band in bands],
        [
            (-10.482075, -10.285057),
            (-8.685182, -8.478409),
            (-6.546804, -6.3429625),
            (-4.602729, -4.4114795),
            (-2.420253, -2.225746),
            (-1.169856, -0.9788195),
        ],
        rtol=0,
        atol=5e-6,
    )
