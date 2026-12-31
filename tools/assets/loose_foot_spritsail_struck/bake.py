"""Pack the stowed spritsail and its fittings."""

from tools.assets.loose_foot_spritsail.bake import fittings
from tools.assets.rendering import Writer


def bake(*, data, definition):
    w = Writer("loose_foot_spritsail_struck")
    fittings(w, data)
    w.fields(data, floats=("SpritLength",))
    w.part("Mesh", data["Mesh"])
    return w.finish()
