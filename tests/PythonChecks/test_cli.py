"""Test public command routing, file output and Blender isolation."""

import subprocess
import sys

from click.testing import CliRunner
import pytest

from tools.cli import main
from tools.assets import runner


def test_help_needs_no_blender_or_game():
    result = CliRunner().invoke(main, ["--help"])
    assert result.exit_code == 0
    assert "generate-fallback-halyards" in result.output
    assert "bpy" not in sys.modules


@pytest.mark.parametrize(
    "prefix, blender",
    [
        (["assets", "--blender", "custom blender", "bake"], "custom blender"),
        (["bake"], "blender"),
    ],
)
def test_asset_command_passes_cut_and_read_only_flag(
    monkeypatch, tmp_path, prefix, blender
):
    calls = []
    monkeypatch.setattr(runner, "run", lambda **kw: calls.append(kw))
    result = CliRunner().invoke(
        main,
        [
            *prefix,
            "staysail",
            "--cut",
            "b",
            "--check",
            "--output",
            str(tmp_path / "out.mesh"),
        ],
    )
    assert result.exit_code == 0, result.output
    assert calls == [
        dict(
            blender=blender,
            asset="staysail",
            cut="B",
            check=True,
            output=tmp_path / "out.mesh",
        )
    ]


def test_missing_blender_and_failed_worker(monkeypatch):
    monkeypatch.setattr(runner.shutil, "which", lambda value: None)
    result = CliRunner().invoke(main, ["assets", "bake", "flying_sail"])
    assert result.exit_code == 1 and "Blender executable not found" in result.output

    def fail(**kw):
        raise subprocess.CalledProcessError(1, ["blender"])

    monkeypatch.setattr(runner, "run", fail)
    assert CliRunner().invoke(main, ["assets", "bake", "flying_sail"]).exit_code == 1


def test_generator_separates_diagnostics_and_retains_partial_output(
    monkeypatch, tmp_path
):
    from tools.halyards import generate

    def fake(**kwargs):
        kwargs["report"]("Mast 4 unresolved")
        return "new HalyardFallbackSeat();\n", 1

    monkeypatch.setattr(generate, "generate", fake)
    result = CliRunner().invoke(
        main, ["generate-fallback-halyards", "brig", "--game-dir", str(tmp_path)]
    )
    assert result.exit_code == 1
    assert result.stdout == "new HalyardFallbackSeat();\n"
    assert "Mast 4 unresolved" in result.stderr
    output = tmp_path / "seats.cs"
    result = CliRunner().invoke(
        main,
        [
            "generate-fallback-halyards",
            "brig",
            "--game-dir",
            str(tmp_path),
            "--output",
            str(output),
        ],
    )
    assert output.read_text() == "new HalyardFallbackSeat();\n" and not result.stdout


@pytest.mark.parametrize(
    "args",
    [
        ["assets", "bake", "staysail", "--cut", "D"],
        ["assets", "bake", "stay"],
        ["assets", "generate", "flying_sail"],
        ["generate-fallback-halyards", "shroud"],
        ["assets", "bake", "gaff", "--cut", "E"],
        ["assets", "bake", "gaff", "--cut", "R"],
        ["assets", "bake", "gaff", "--cut", "AA"],
        ["generate-fallback-halyards", "brig", "--clearance", "-1"],
    ],
)
def test_invalid_commands(args):
    assert CliRunner().invoke(main, args).exit_code == 2


def test_missing_installed_assets_are_a_concise_error(tmp_path):
    result = CliRunner().invoke(
        main, ["generate-fallback-halyards", "brig", "--game-dir", str(tmp_path)]
    )
    assert result.exit_code == 1
    assert "Missing installed Sailwind input:" in result.stderr
    assert not result.stdout


@pytest.mark.parametrize(
    "options, clearance, height_range",
    [([], 0.01, 2.0), (["--clearance", "0.03", "--height-range", "0.6"], 0.03, 0.6)],
)
def test_halyard_search_defaults_and_overrides(
    monkeypatch, tmp_path, options, clearance, height_range
):
    from tools.halyards import generate

    calls = []

    def fake(**kwargs):
        calls.append(kwargs)
        return "", 0

    monkeypatch.setattr(generate, "generate", fake)
    result = CliRunner().invoke(
        main,
        ["generate-fallback-halyards", "brig", "--game-dir", str(tmp_path), *options],
    )
    assert result.exit_code == 0, result.output
    assert len(calls) == 1
    assert calls[0]["clearance"] == clearance
    assert calls[0]["height_range"] == height_range


@pytest.mark.parametrize("options", [[], ["--cut", "a"]])
def test_spritsail_default_and_explicit_cut(monkeypatch, tmp_path, options):
    calls = []
    monkeypatch.setattr(runner, "run", lambda **kw: calls.append(kw))
    output = tmp_path / "spritsail.g.mesh"
    result = CliRunner().invoke(
        main,
        [
            "assets",
            "--blender",
            "custom blender",
            "bake",
            "loose_foot_spritsail",
            *options,
            "--check",
            "--output",
            str(output),
        ],
    )
    assert result.exit_code == 0, result.output
    assert calls == [
        dict(
            blender="custom blender",
            asset="loose_foot_spritsail",
            cut="A",
            output=output,
            check=True,
        )
    ]


@pytest.mark.parametrize(
    "args,cut,mark",
    [
        ([], "A", "MkA"),
        (["--cut", "a"], "A", "MkA"),
        (["--cut", "ar"], "AR", "MkAR"),
        (["--cut", "b"], "B", "MkB"),
        (["--cut", "br"], "BR", "MkBR"),
        (["--cut", "c"], "C", "MkC"),
        (["--cut", "cr"], "CR", "MkCR"),
        (["--cut", "d"], "D", "MkD"),
        (["--cut", "dr"], "DR", "MkDR"),
    ],
)
def test_gaff_cut_routes_to_distinct_assets(monkeypatch, args, cut, mark):
    calls = []
    monkeypatch.setattr(runner, "run", lambda **kw: calls.append(kw))
    result = CliRunner().invoke(main, ["assets", "bake", "gaff", *args, "--check"])
    assert result.exit_code == 0, result.output
    assert calls[0]["cut"] == cut and calls[0]["check"]
    source, output = runner.paths(asset="gaff", cut=cut)
    assert source.parent.name == "topsail_gaff"
    assert source.name == f"topsail_gaff-mk{cut}.blend"
    assert output.parent.name == "Bakes"
    assert output.name == f"TopsailGaff{mark}BakedAsset.g.mesh"


@pytest.mark.parametrize(
    "asset,folder,prefix",
    [
        ("gaff_struck", "topsail_gaff", "TopsailGaff"),
        ("loose_foot_spritsail_struck", "loose_foot_spritsail", "LooseFootedSpritsail"),
    ],
)
def test_struck_assembly_bakes_independently(monkeypatch, asset, folder, prefix):
    calls = []
    monkeypatch.setattr(runner, "run", lambda **kw: calls.append(kw))
    cli = CliRunner()
    result = cli.invoke(main, ["assets", "bake", asset, "--check"])
    assert result.exit_code == 0, result.output
    assert calls[0]["asset"] == asset and calls[0]["check"]
    source, output = runner.paths(asset=asset, cut="A")
    assert source.parent.name == folder
    assert source.name == f"{folder}-struck.blend"
    assert output.parent.name == "Bakes"
    assert output.name == f"{prefix}StruckBakedAsset.g.mesh"
    assert cli.invoke(main, ["bake", asset, "--cut", "B"]).exit_code == 2


def test_spritsail_rejects_unauthored_cuts():
    from tools.assets.extraction.catalog import Catalog

    result = CliRunner().invoke(
        main, ["assets", "bake", "loose_foot_spritsail", "--cut", "E"]
    )
    assert result.exit_code == 2
    with pytest.raises(ValueError, match="Unsupported bake loose_foot_spritsail cut"):
        Catalog.resolve("loose_foot_spritsail", "E")


def test_asset_generation_is_removed():
    cli = CliRunner()
    assert "generate" not in cli.invoke(main, ["assets", "--help"]).output
    for asset in ("flying_sail", "staysail"):
        result = cli.invoke(main, ["assets", "generate", asset])
        assert result.exit_code == 2
        assert "No such command 'generate'" in result.output


CASES = (
    [
        ("flying_sail", "A"),
        ("gaff_struck", "A"),
        ("spencer", "A"),
        ("spencer_struck", "A"),
        ("staysail_struck", "A"),
        ("loose_foot_spritsail_struck", "A"),
    ]
    + [("gaff", c) for c in ("A", "AR", "B", "BR", "C", "CR", "D", "DR")]
    + [("staysail", c) for c in "ABC"]
    + [("loose_foot_spritsail", c) for c in "ABCD"]
)


@pytest.mark.parametrize("asset,cut", CASES)
def test_private_json_handoff(monkeypatch, tmp_path, asset, cut):
    from pathlib import Path
    from tools.assets.asset_model import Asset
    from unittest.mock import Mock

    calls = []
    monkeypatch.setattr(runner.shutil, "which", lambda _: "/path with spaces/blender")
    data = {"precise": 0.12345678912345678, "poses": [[1, 2], [1, 2]]}

    if asset in ("staysail", "flying_sail"):
        data["UV"] = [[0.25, 0.5]]
    elif not asset.endswith("_struck"):
        data["CanvasUV"] = [[0.25, 0.5]]

    def extract(args, **kw):
        calls.append((args, kw))
        Path(args[-1]).write_text(Asset(data).to_json())
        Path(args[-1]).with_suffix(".png").write_bytes(b"canvas")

    def render(**kwargs):
        assert kwargs == dict(
            kind=runner.Catalog.resolve(asset, cut).kind, asset=Asset(data)
        )
        return Mock(serialize=lambda: b"MSS2\x00")

    monkeypatch.setattr(runner.subprocess, "run", extract)
    monkeypatch.setattr(runner.SerializerFactory, "create", render)
    output = tmp_path / "out.mesh"
    runner.run(blender="blender", asset=asset, cut=cut, output=output, check=False)
    args, kw = calls[0]
    assert kw == {"check": True} and args[0] == "/path with spaces/blender"
    assert str(runner.paths(asset=asset, cut=cut)[0]) in args
    assert args[args.index("--python") + 1].endswith("/extract.py")
    assert not Path(args[-1]).exists()
    png = output.with_suffix(".png")
    assert set(tmp_path.iterdir()) == {output, png}
    assert png.read_bytes() == b"canvas"
    png.write_bytes(b"stale")
    with pytest.raises(ValueError, match="out.png"):
        runner.run(blender="blender", asset=asset, cut=cut, output=output, check=True)
    assert png.read_bytes() == b"stale"
    png.write_bytes(b"canvas")
    runner.run(blender="blender", asset=asset, cut=cut, output=output, check=True)
    mesh = output
    assert mesh.read_bytes() == b"MSS2\x00"
    mesh.unlink()
    with pytest.raises(ValueError, match="out.mesh"):
        runner.run(blender="blender", asset=asset, cut=cut, output=output, check=True)
    assert not mesh.exists()
    mesh.write_bytes(b"stale")
    with pytest.raises(ValueError, match="out.mesh"):
        runner.run(blender="blender", asset=asset, cut=cut, output=output, check=True)
    assert mesh.read_bytes() == b"stale"
    output.write_text("stale")
    with pytest.raises(ValueError, match="Stale"):
        runner.run(blender="blender", asset=asset, cut=cut, output=output, check=True)
    assert output.read_text() == "stale" and not Path(calls[-1][0][-1]).exists()
    assert "bpy" not in sys.modules


@pytest.mark.parametrize("failure", ["extraction", "rendering", "json", "nan"])
def test_failure_preserves_destination_and_cleans_handoff(
    monkeypatch, tmp_path, failure
):
    from pathlib import Path

    calls = []
    monkeypatch.setattr(runner.shutil, "which", lambda _: "/blender")

    def extract(args, **kw):
        calls.append(Path(args[-1]))
        if failure == "extraction":
            raise subprocess.CalledProcessError(1, args)
        calls[-1].with_suffix(".png").write_bytes(b"canvas")
        calls[-1].write_text(
            "invalid"
            if failure == "json"
            else '{"x": NaN}'
            if failure == "nan"
            else runner.Asset({}).to_json()
        )

    def render(**kwargs):
        raise ValueError("render failure")

    monkeypatch.setattr(runner.subprocess, "run", extract)
    monkeypatch.setattr(runner.SerializerFactory, "create", render)
    output = tmp_path / "out.mesh"
    output.write_text("original")
    with pytest.raises((ValueError, subprocess.CalledProcessError)):
        runner.run(
            blender="blender", asset="flying_sail", cut="A", output=output, check=False
        )
    assert output.read_text() == "original" and not calls[0].parent.exists()


def test_intermediate_format_has_no_public_commands():
    cli = CliRunner()
    assert cli.invoke(main, ["assets", "export"]).exit_code == 2
    assert (
        cli.invoke(
            main, ["bake", "flying_sail", "--usd-input", "example.usdc"]
        ).exit_code
        == 2
    )
