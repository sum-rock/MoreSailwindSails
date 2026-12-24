"""Check the standalone struck bake against measurements from the original Mk.A."""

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
    assert (len(cloth) // 3, len(ties) // 3) == (19072, 33864)
    # Separate the six bands along the boom, independent of mesh vertex order.
    z = np.unique(np.asarray(roll["Vertices"])[ties, 2])
    bands = np.split(z, np.flatnonzero(np.diff(z) > 0.5) + 1)
    np.testing.assert_allclose(
        [(band[0], band[-1]) for band in bands],
        [
            (-20.963886, -20.570038),
            (-17.374329, -16.956741),
            (-13.095897, -12.685848),
            (-9.207695, -8.822884),
            (-4.843504, -4.453670),
            (-2.339939, -1.957562),
        ],
        rtol=0,
        atol=5e-6,
    )
