"""Rebuild the plugin for manual installation or release publication."""

from pathlib import Path

import click

from tools import settings
from tools.process import run


def rebuild(*, root: Path | None = None, game_dir: Path | None = None) -> Path:
    root = root or settings.ROOT
    project = root / settings.PROJECT_FILE.relative_to(settings.ROOT)
    arguments = [
        "dotnet",
        "build",
        str(project),
        "-c",
        "Release",
        "-t:Rebuild",
    ]
    if game_dir is not None:
        arguments.append(f"-p:SailwindDir={game_dir}")
    run(arguments=arguments, cwd=root)
    dll = root / settings.RELEASE_DLL.relative_to(settings.ROOT)
    if not dll.is_file():
        raise click.ClickException(f"Build did not produce the Release DLL: {dll}")
    return dll
