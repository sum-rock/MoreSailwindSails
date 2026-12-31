"""Expose asset baking commands without importing Blender."""

from pathlib import Path
import subprocess

import click


@click.group()
@click.option(
    "--blender",
    default="blender",
    show_default=True,
    help="Blender executable or path.",
)
@click.pass_context
def assets(context: click.Context, blender: str) -> None:
    """Bake authored Blender assets into embedded mesh resources."""
    context.ensure_object(dict)
    context.obj["blender"] = blender


def asset_command(*, asset: str, cuts):
    @click.command(name=asset)
    @click.option(
        "--output",
        type=click.Path(path_type=Path, dir_okay=False),
        help="Binary output path (.g.mesh). Gaff, spritsail and Spencer bakes also write a sibling PNG.",
    )
    @click.pass_context
    def command(
        context: click.Context, output: Path | None, cut: str = "A", check: bool = False
    ) -> None:
        from tools.assets.runner import run

        try:
            run(
                blender=context.obj["blender"],
                asset=asset,
                cut=cut,
                output=output,
                check=check,
            )
        except (ValueError, OSError, subprocess.CalledProcessError) as error:
            raise click.ClickException(str(error)) from error

    if len(cuts) > 1:
        command = click.option(
            "--cut",
            type=click.Choice(tuple(cuts), case_sensitive=False),
            default="A",
            show_default=True,
        )(command)
    command = click.option(
        "--check",
        is_flag=True,
        help="Compare against the current bake; write nothing.",
    )(command)
    return command


class BakeGroup(click.Group):
    """Load manifests only for bake commands so other tools work during edits."""

    def definitions(self):
        from tools.assets.catalog import catalog

        try:
            return catalog()
        except (ValueError, OSError) as error:
            raise click.ClickException(str(error)) from error

    def list_commands(self, ctx):
        return sorted(self.definitions())

    def get_command(self, ctx, cmd_name):
        cuts = self.definitions().get(cmd_name)
        if cuts:
            return asset_command(asset=cmd_name, cuts=cuts)


@assets.group(cls=BakeGroup)
@click.pass_context
def bake(context: click.Context) -> None:
    """Bake an authored asset into a deterministic binary resource."""
    context.ensure_object(dict)
    context.obj.setdefault("blender", "blender")


@assets.command()
@click.argument("file", type=click.Path(path_type=Path, dir_okay=False, exists=True))
def inspect(file: Path) -> None:
    """Validate a baked file and print parts, transforms, materials and attachments."""
    from tools.assets.inspection import describe

    try:
        click.echo("\n".join(describe(file.read_bytes())))
    except (OSError, ValueError) as error:
        raise click.ClickException(f"{file}: {error}") from error
