"""Pack the struck Spencer and its final hank positions."""

from tools.assets.rendering import Writer


def bake(*, data, definition):
    writer = Writer("spencer_struck")
    writer.part("Sail", data["sail"])
    writer.part("Ties", data["ties"])
    writer.array("ReefTarget", "3f", data["target"])
    writer.array("Hanks", "3f", data["hanks"])
    return writer.finish()
