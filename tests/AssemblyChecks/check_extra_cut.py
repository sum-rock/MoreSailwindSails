"""Exercise the registry with an extra cut and an inherited struck resource."""

import json
from pathlib import Path
import shutil
import subprocess
import tempfile

root = Path(__file__).resolve().parents[2]
with tempfile.TemporaryDirectory(prefix="mss-extra-cut-") as folder:
    project = Path(folder)
    for path in ("src", "tests/AssemblyChecks"):
        shutil.copytree(
            root / path, project / path, ignore=shutil.ignore_patterns("bin", "obj")
        )
    family = project / "src/Sails/TopsailGaff"
    meshes = family / "Internal/Bakes"
    shutil.copyfile(
        meshes / "TopsailGaffMkABakedAsset.g.mesh", meshes / "Example.g.mesh"
    )
    (family / "Configuration/Example.sail.json").write_text(
        json.dumps(
            dict(
                version=1,
                family="TopsailGaff",
                prefabIndex=417,
                displayName="Example cut",
                asset="Example",
            )
        )
    )
    result = subprocess.run(
        [
            "dotnet",
            "run",
            "--project",
            "tests/AssemblyChecks",
            "-c",
            "Release",
            "-p:NuGetAudit=false",
        ],
        cwd=project,
        stdout=subprocess.PIPE,
        text=True,
    )
    print(result.stdout)
    result.check_returncode()
    assert (
        "Decoded 417 Example cut from Example and TopsailGaffStruckBakedAsset"
        in result.stdout
    )
