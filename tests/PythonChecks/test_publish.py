"""Exercise local tag builds in a disposable Git repository with fake external services."""

import io
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
from urllib.error import HTTPError
from zipfile import ZipFile

import click
from click.testing import CliRunner
import pytest

from tools import settings
from tools.cli import main
from tools.maintenance import publish


def invoke(*args, answer=None):
    return CliRunner().invoke(main, ["publish", "thunderstore", *args], input=answer)


@pytest.fixture
def repository(tmp_path, monkeypatch):
    root = tmp_path / "local checkout"
    root.mkdir()
    for key in ("PLUGIN_SOURCE", "PROJECT_FILE", "RELEASE_DLL", "RELEASE_NOTES"):
        monkeypatch.setattr(
            settings, key, root / getattr(settings, key).relative_to(settings.ROOT)
        )
    shutil.copytree(settings.ROOT / "thunderstore", root / "thunderstore")
    config = root / "thunderstore/thunderstore.toml"
    config.write_text(
        re.sub(r"(?m)^namespace = .*", 'namespace = "Team"', config.read_text())
    )
    monkeypatch.setattr(settings, "ROOT", root)
    monkeypatch.delenv("TCLI_AUTH_TOKEN", raising=False)
    monkeypatch.setenv("GIT_CONFIG_GLOBAL", os.devnull)
    for role in ("AUTHOR", "COMMITTER"):
        monkeypatch.setenv(f"GIT_{role}_NAME", "Test")
        monkeypatch.setenv(f"GIT_{role}_EMAIL", "test@example.com")
    git = publish.git
    git("init", "-b", "master")
    settings.PLUGIN_SOURCE.parent.mkdir()
    for i, number in enumerate(("4.0.0", "0.5.0", "0.6.0-dev"), 1):
        monkeypatch.setenv("GIT_COMMITTER_DATE", f"2026-01-0{i}T00:00:00Z")
        settings.PLUGIN_SOURCE.write_text(
            f'public const string PluginVersion = "{number}";'
        )
        settings.PROJECT_FILE.write_text(
            f"<Project><PropertyGroup><Version>{number}</Version></PropertyGroup></Project>"
        )
        settings.RELEASE_NOTES.write_text(number)
        git("add", "src", "RELEASE_NOTES.md")
        git("commit", "-m", number)
        git("tag", "-a", "v" + number, "-m", number)
    settings.PLUGIN_SOURCE.write_text("unsaved changes")
    head = git("rev-parse", "HEAD").stdout
    state = dict(status=404, uploads=[], checks=[], failure=None)

    def build(*, root):
        assert root != settings.ROOT and "TCLI_AUTH_TOKEN" not in os.environ
        if state["failure"] == "build":
            raise click.ClickException("build failed")
        dll = root / "built.dll"
        dll.write_bytes(b"DLL " + (root / "RELEASE_NOTES.md").read_bytes())
        return dll

    def lookup(request, timeout):
        url = request.full_url
        assert request.get_header("User-agent").startswith(f"{publish.NAME}/")
        assert request.get_header("Accept") == "application/json"
        assert not request.has_header("Authorization")
        state["checks"].append(url)
        if state["status"] == 200:
            return io.BytesIO()
        raise HTTPError(url, state["status"], "lookup failed", {}, None)

    run = subprocess.run

    def fake_run(*, args, **kwargs):
        if args[0] == "git":
            return run(args=args, **kwargs)
        assert args[:2] == ["dotnet", "tcli"]
        stage = kwargs["cwd"]
        if args[2] == "publish":
            assert "--package-version" not in args
            assert kwargs["env"]["TCLI_AUTH_TOKEN"] == "secret"
            assert "secret" not in str(args)
            state["uploads"].append(Path(args[args.index("--file") + 1]).read_bytes())
            return subprocess.CompletedProcess(
                args,
                int(state["failure"] == "upload"),
                "Status code: 403 Forbidden",
                "secret",
            )
        assert args[2] == "build" and "TCLI_AUTH_TOKEN" not in kwargs["env"]
        number = args[args.index("--package-version") + 1]
        (stage / "dist").mkdir()
        manifest = dict(
            namespace="Team",
            name=publish.NAME,
            version_number=number,
            dependencies=["BepInEx-BepInExPack-5.4.2305"],
        )
        with ZipFile(
            stage / "dist" / f"Team-{publish.NAME}-{number}.zip", "w"
        ) as archive:
            archive.writestr("manifest.json", json.dumps(manifest))
            for name in ("icon.png", "README.md"):
                archive.write(stage / name, name)
            archive.write(stage / "contents/CHANGELOG.md", "CHANGELOG.md")
            dll = f"plugins/{publish.NAME}.dll"
            archive.writestr(
                dll,
                b"corrupt"
                if state["failure"] == "dll"
                else (stage / "contents" / dll).read_bytes(),
            )
        return subprocess.CompletedProcess(args, 0, "", "")

    monkeypatch.setattr(publish, "rebuild", build)
    monkeypatch.setattr(publish, "urlopen", lookup)
    monkeypatch.setattr(subprocess, "run", fake_run)
    yield state
    assert git("rev-parse", "HEAD").stdout == head
    assert settings.PLUGIN_SOURCE.read_text() == "unsaved changes"
    assert git("worktree", "list", "--porcelain").stdout.count("worktree ") == 1


@pytest.mark.parametrize(("args", "number"), [((), "0.5.0"), (("v4.0.0",), "4.0.0")])
def test_dry_run(repository, args, number):
    result = invoke(*args, "--dry-run")
    assert result.exit_code == 0, result.output
    assert not repository["checks"] and not repository["uploads"]
    with ZipFile(
        settings.ROOT / f"build/thunderstore/MoreSailwindSails-{number}.zip"
    ) as archive:
        assert archive.read("CHANGELOG.md") == number.encode()
        assert (
            archive.read("plugins/MoreSailwindSails.dll") == b"DLL " + number.encode()
        )


@pytest.mark.parametrize("tag", ["HEAD", "v1.2.3", "v0.6.0-dev", "v0.5.0~1"])
def test_invalid_tag(repository, tag):
    assert "existing local" in invoke(tag, "--dry-run").output


def test_version_mismatch(repository):
    publish.git("tag", "v1.2.3")
    assert "does not match" in invoke("v1.2.3", "--dry-run").output


@pytest.mark.parametrize("failure", ["build", "dll"])
def test_packaging_failure(repository, failure):
    repository["failure"] = failure
    result = invoke("--dry-run")
    assert result.exit_code == 1
    assert (
        "build failed" if failure == "build" else "Invalid packaged file"
    ) in result.output


def test_missing_token(repository):
    assert "Set TCLI_AUTH_TOKEN" in invoke().output
    assert not repository["checks"]


@pytest.mark.parametrize("shell_token", [None, "secret"])
def test_publish_token_from_root_env(repository, monkeypatch, tmp_path, shell_token):
    if shell_token:
        monkeypatch.setenv("TCLI_AUTH_TOKEN", shell_token)
    file_token = "ignored" if shell_token else "secret"
    (settings.ROOT / ".env").write_text(
        f'UNRELATED_SETTING=unused\nTCLI_AUTH_TOKEN="{file_token}" # local token\n'
    )
    monkeypatch.chdir(tmp_path)
    result = invoke(answer="y\n")
    assert result.exit_code == 0, result.output
    assert len(repository["uploads"]) == 1
    assert "secret" not in result.output
    assert os.environ.get("TCLI_AUTH_TOKEN") == shell_token
    assert "UNRELATED_SETTING" not in os.environ


def test_dry_run_skips_env_file(repository, monkeypatch):
    def unexpected(*args, **kwargs):
        pytest.fail("Dry runs should not read credentials")

    monkeypatch.setattr(publish, "dotenv_values", unexpected)
    assert invoke("--dry-run").exit_code == 0


@pytest.mark.parametrize(
    ("status", "answer", "failure", "message"),
    [
        (200, "y", None, "already exists"),
        (403, "y", None, "version check failed"),
        (500, "y", None, "version check failed"),
        (404, "", None, "Aborted"),
        (404, "y", "upload", "upload failed (HTTP 403)"),
        (404, "y", None, "Published Team"),
    ],
)
def test_publish(repository, monkeypatch, status, answer, failure, message):
    monkeypatch.setenv("TCLI_AUTH_TOKEN", "secret")
    repository.update(status=status, failure=failure)
    result = invoke(answer=answer + "\n")
    assert message in result.output and "secret" not in result.output
    assert result.exit_code == (0 if message == "Published Team" else 1)
    assert repository["checks"] == [
        "https://thunderstore.io/api/experimental/package/Team/MoreSailwindSails/0.5.0/"
    ]
    archive = settings.ROOT / "build/thunderstore/MoreSailwindSails-0.5.0.zip"
    assert archive.is_file()
    assert repository["uploads"] == (
        [archive.read_bytes()] if status == 404 and answer else []
    )


def test_unconfigured_team(repository, monkeypatch):
    config = settings.ROOT / "thunderstore/thunderstore.toml"
    config.write_text(
        config.read_text().replace('namespace = "Team"', 'namespace = "Unconfigured"')
    )
    monkeypatch.setenv("TCLI_AUTH_TOKEN", "secret")
    result = invoke()
    assert result.exit_code == 1 and "Set your team namespace" in result.output
    assert not repository["checks"] and not repository["uploads"]


def test_missing_stable_tags(repository):
    publish.git("tag", "-d", "v0.5.0", "v4.0.0")
    result = invoke("--dry-run")
    assert result.exit_code == 1 and "No stable local release tags" in result.output


@pytest.mark.parametrize("args", [("publish",), ("publish", "thunderstore")])
def test_publish_help(args):
    result = CliRunner().invoke(main, [*args, "--help"])
    assert result.exit_code == 0 and "thunderstore" in result.output
