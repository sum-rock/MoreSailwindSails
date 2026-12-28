"""Build a local release tag in isolation and publish its Thunderstore package."""

from contextlib import contextmanager
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
from tempfile import TemporaryDirectory
import tomllib
from urllib.error import HTTPError
from urllib.request import Request, urlopen
from zipfile import BadZipFile, ZipFile

import click
from dotenv import dotenv_values

from tools import settings
from tools.maintenance.build import rebuild
from tools.maintenance.release import git, version

STABLE = re.compile(r"v[0-9]+\.[0-9]+\.[0-9]+")
NAME = "MoreSailwindSails"
SERVER = "https://thunderstore.io"


@click.group()
def publish() -> None:
    """Publish packages from local release tags."""


@publish.command()
@click.argument("tag", required=False)
@click.option(
    "--dry-run",
    is_flag=True,
    help="Build and validate without contacting Thunderstore.",
)
def thunderstore(tag: str | None, dry_run: bool) -> None:
    """Package TAG or the most recently created stable local tag.

    Set the team namespace in thunderstore/thunderstore.toml. For publication,
    set TCLI_AUTH_TOKEN in the repository's .env file or export it in your shell.
    The shell takes precedence. Run dotnet tool restore before first use.
    """
    # Keep the service token out of Git, MSBuild and the package build.
    token = os.environ.pop("TCLI_AUTH_TOKEN", None)
    try:
        package(tag=tag, dry_run=dry_run, token=token)
    except (OSError, ValueError, BadZipFile) as error:
        raise click.ClickException(str(error)) from error
    finally:
        if token is not None:
            os.environ["TCLI_AUTH_TOKEN"] = token


def select_tag(tag: str | None) -> tuple[str, str]:
    tags = git(
        "for-each-ref",
        "--sort=-creatordate",
        "--format=%(refname:strip=2)",
        "refs/tags",
    ).stdout.splitlines()
    if tag is None:
        tag = next((name for name in tags if STABLE.fullmatch(name)), None)
        if tag is None:
            raise click.ClickException("No stable local release tags found.")
    if not STABLE.fullmatch(tag) or tag not in tags:
        raise click.ClickException(
            f"Expected an existing local vMAJOR.MINOR.PATCH tag, got {tag}."
        )
    commit = git("rev-parse", "--verify", f"refs/tags/{tag}^{{commit}}").stdout.strip()
    return tag, commit


@contextmanager
def checkout(*, commit: str):
    with TemporaryDirectory() as directory:
        root = Path(directory) / "source"
        git("worktree", "add", "--detach", str(root), commit)
        try:
            yield root
        finally:
            git("worktree", "remove", "--force", str(root))


def tcli(
    *, stage: Path, number: str, archive: Path | None = None, token: str | None = None
) -> None:
    # TCLI 0.2.4 targets earlier runtimes than the repository's .NET 8 SDK.
    env = dict(os.environ, DOTNET_ROLL_FORWARD="Major")
    args = ["dotnet", "tcli"]
    if archive is None:
        args.extend(["build", "--package-version", number])
    else:
        if not token:
            raise click.ClickException("Set TCLI_AUTH_TOKEN before publishing.")
        env["TCLI_AUTH_TOKEN"] = token
        # TCLI reads the version from the ZIP and rejects overrides with --file.
        args.extend(["publish", "--file", str(archive)])
    args.extend(["--tcli-directory", str(stage / "data")])
    result = subprocess.run(
        args=args, cwd=stage, env=env, capture_output=True, text=True
    )
    if result.returncode:
        if archive is not None:
            # Raw upload output may contain credentials or signed storage URLs.
            output = f"{result.stdout}\n{result.stderr}"
            status = re.search(r"Status code: (\d{3})\b", output)
            detail = f"TCLI exit {result.returncode}"
            if status:
                detail = f"HTTP {status[1]}"
            elif "ERROR(S):" in output:
                detail = "TCLI rejected the command arguments"
            raise click.ClickException(
                f"Thunderstore upload failed ({detail}). The ZIP was retained. Check published versions before retrying."
            )
        raise click.ClickException(
            f"TCLI build failed. Check dotnet tool restore. {result.stderr or result.stdout}"
        )


def validate(*, archive: Path, stage: Path, number: str, team: str) -> None:
    contents = stage / "contents"
    files = {
        "icon.png": stage / "icon.png",
        "README.md": stage / "README.md",
        "CHANGELOG.md": contents / "CHANGELOG.md",
        f"plugins/{NAME}.dll": contents / "plugins" / f"{NAME}.dll",
    }
    with ZipFile(archive) as package:
        if sorted(package.namelist()) != sorted([*files, "manifest.json"]):
            raise click.ClickException("Unexpected Thunderstore ZIP contents.")
        for name, path in files.items():
            if not path.stat().st_size or package.read(name) != path.read_bytes():
                raise click.ClickException(f"Invalid packaged file: {name}")
        icon = package.read("icon.png")
        if (
            not icon.startswith(b"\x89PNG\r\n\x1a\n")
            or icon[16:24] != (256).to_bytes(4, "big") * 2
        ):
            raise click.ClickException("Expected a 256x256 PNG icon.")
        manifest = json.loads(package.read("manifest.json"))
        if (
            manifest.get("name") != NAME
            or manifest.get("namespace") != team
            or manifest.get("version_number") != number
            or manifest.get("dependencies") != ["BepInEx-BepInExPack-5.4.2305"]
        ):
            raise click.ClickException("Unexpected Thunderstore manifest metadata.")


def check_available(*, team: str, number: str) -> None:
    url = f"{SERVER}/api/experimental/package/{team}/{NAME}/{number}/"
    # Thunderstore rejects urllib's default client identification with HTTP 403.
    request = Request(
        url=url,
        headers={
            "User-Agent": f"{NAME}/{number} (+https://github.com/sum-rock/{NAME})",
            "Accept": "application/json",
        },
    )
    try:
        with urlopen(request, timeout=15):
            raise click.ClickException(
                f"{team}-{NAME}-{number} already exists on Thunderstore."
            )
    except HTTPError as error:
        if error.code != 404:
            raise click.ClickException(
                f"Thunderstore version check failed: {error}"
            ) from error


def package(*, tag: str | None, dry_run: bool, token: str | None) -> None:
    tag, commit = select_tag(tag)
    number = tag[1:]
    click.echo(f"Building {tag} at {commit}")
    output = settings.ROOT / "build" / "thunderstore"
    output.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=output) as directory:
        stage = Path(directory)
        for name in ("thunderstore.toml", "README.md", "icon.png"):
            shutil.copyfile(settings.ROOT / "thunderstore" / name, stage / name)
        config = tomllib.loads((stage / "thunderstore.toml").read_text())
        team = config.get("package", {}).get("namespace", "")
        if not re.fullmatch(r"[A-Za-z0-9_]+", team) or (
            not dry_run and team == "Unconfigured"
        ):
            raise click.ClickException(
                "Set your team namespace in thunderstore/thunderstore.toml."
            )
        publish_settings = config.get("publish", {})
        if (
            publish_settings.get("repository") != SERVER
            or publish_settings.get("communities") != ["sailwind"]
            or publish_settings.get("categories", {}).get("sailwind") != ["mods"]
        ):
            raise click.ClickException(
                "Expected the Sailwind community on thunderstore.io."
            )
        if not dry_run and token is None:
            token = dotenv_values(settings.ROOT / ".env", interpolate=False).get(
                "TCLI_AUTH_TOKEN"
            )
        if not dry_run and not token:
            raise click.ClickException(
                "Set TCLI_AUTH_TOKEN in the repository's .env file or your shell before publishing."
            )
        contents = stage / "contents"
        (contents / "plugins").mkdir(parents=True)
        with checkout(commit=commit) as root:
            if version(root=root) != number:
                raise click.ClickException(
                    f"Tagged plugin version does not match {tag}."
                )
            shutil.copyfile(
                root / settings.RELEASE_NOTES.name, contents / "CHANGELOG.md"
            )
            shutil.copyfile(rebuild(root=root), contents / "plugins" / f"{NAME}.dll")
        tcli(stage=stage, number=number)
        built = stage / "dist" / f"{team}-{NAME}-{number}.zip"
        validate(archive=built, stage=stage, number=number, team=team)
        archive = output / f"{NAME}-{number}.zip"
        shutil.copyfile(built, stage / archive.name).replace(archive)
        click.echo(f"{team}-{NAME}-{number} for sailwind (mods)\nPackage: {archive}")
        if dry_run:
            return
        check_available(team=team, number=number)
        click.confirm(
            "Publish this package to Thunderstore?", default=False, abort=True
        )
        tcli(stage=stage, number=number, archive=built, token=token)
        click.echo(f"Published {team}-{NAME}-{number} to Thunderstore.")
