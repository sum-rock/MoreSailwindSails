"""Register the repository's developer and manual maintainer commands."""

import click

from tools.assets.cli import assets, bake
from tools.halyards.cli import generate_fallback_halyards
from tools.inspection import inspect_boat
from tools.maintenance.decompile import decompile
from tools.maintenance.install import install
from tools.maintenance.logs import logs
from tools.maintenance.publish import publish
from tools.maintenance.release import release
from tools.maintenance.uninstall import uninstall


@click.group()
def main() -> None:
    """MoreSailwindSails development tools."""


for command in (
    assets,
    bake,
    generate_fallback_halyards,
    inspect_boat,
    install,
    uninstall,
    release,
    publish,
    decompile,
    logs,
):
    main.add_command(command)
