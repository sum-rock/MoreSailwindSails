"""Build once and install into the game and its active BepInEx profile."""

import configparser
from contextlib import ExitStack
from pathlib import Path
import shutil
from tempfile import TemporaryDirectory

import click

from tools.maintenance.build import rebuild
from tools import settings


def plugin_directories(game_dir: Path) -> list[Path]:
    plugins = (game_dir / settings.PLUGINS_DIRECTORY).resolve()
    directories = [plugins]
    doorstop = game_dir / "doorstop_config.ini"
    if doorstop.is_file():
        config = configparser.ConfigParser(
            interpolation=None, inline_comment_prefixes=("#", ";")
        )
        with doorstop.open(encoding="utf-8-sig") as stream:
            config.read_file(stream)
        target = config.get("General", "target_assembly", fallback="")
        assembly = game_dir / target.strip('"').replace("\\", "/")
        if (
            config.getboolean("General", "enabled", fallback=True)
            and assembly.name.lower() == "bepinex.preloader.dll"
            and assembly.parent.name.lower() == "core"
        ):
            profile = (assembly.parent.parent / "plugins").resolve()
            if profile != plugins:
                directories.append(profile)
    for directory in directories:
        if not directory.is_dir():
            raise click.ClickException(
                f"BepInEx plugins directory not found: {directory}"
            )
    return directories


def install_copies(dll: Path, destinations: list[Path]) -> None:
    # Stage on each destination filesystem before replacing either live copy.
    with ExitStack() as stack:
        staged = []
        for destination in destinations:
            destination.parent.mkdir(parents=True, exist_ok=True)
            folder = Path(
                stack.enter_context(TemporaryDirectory(dir=destination.parent))
            )
            new = folder / "new"
            shutil.copyfile(src=dll, dst=new)
            new.chmod(mode=0o644)
            previous = folder / "previous"
            if destination.is_symlink() or destination.exists():
                shutil.copy2(destination, previous, follow_symlinks=False)
            staged.append((new, destination, previous))

        installed = []
        try:
            for new, destination, previous in staged:
                new.replace(destination)
                installed.append((destination, previous))
        except OSError:
            for destination, previous in reversed(installed):
                if previous.is_symlink() or previous.exists():
                    previous.replace(destination)
                else:
                    destination.unlink(missing_ok=True)
            raise


@click.command()
@click.option(
    "--game-dir",
    type=click.Path(path_type=Path, file_okay=False),
    default=settings.DEFAULT_GAME,
    show_default=True,
)
def install(game_dir: Path) -> None:
    """Rebuild and install in the game and any BepInEx profile selected by Doorstop.

    Close Sailwind first.
    """
    game_dir = game_dir.expanduser().resolve()
    try:
        directories = plugin_directories(game_dir)
        dll = rebuild(game_dir=game_dir)
        destinations = [
            path / settings.PLUGIN_DIRECTORY / dll.name for path in directories
        ]
        install_copies(dll=dll, destinations=destinations)
    except (OSError, configparser.Error, ValueError) as error:
        raise click.ClickException(str(error)) from error
    for destination in destinations:
        click.echo(f"Installed {destination}")
