"""Check the standalone struck bake against the reduced Blender geometry."""

import shutil

import numpy as np
import pytest

from tools.assets import runner
from tools.assets.gaff_struck.authoring import ASSET_PATH


@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
def test_shared_gaff_roll():
    data = runner.extract(
        blender="blender", source=ASSET_PATH, asset="gaff_struck", cut="A"
    )
    roll = data["Roll"]
    assert roll["Materials"] == ["Cloth", "Black"]
    cloth, ties = roll["SubmeshTriangles"]
    assert (len(cloth) // 3, len(ties) // 3) == (9536, 12720)
    # Separate the six bands along the boom, independent of mesh vertex order.
    z = np.unique(np.asarray(roll["Vertices"])[ties, 2])
    bands = np.split(z, np.flatnonzero(np.diff(z) > 0.5) + 1)
    np.testing.assert_allclose(
        [(band[0], band[-1]) for band in bands],
        [
            (-20.965542, -20.570114),
            (-17.370630, -16.956818),
            (-13.094880, -12.685925),
            (-9.206710, -8.822959),
            (-4.839940, -4.451965),
            (-2.339992, -1.957639),
        ],
        rtol=0,
        atol=5e-6,
    )
