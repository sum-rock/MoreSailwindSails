"""Common checks for the binary layouts shared by several families."""


def layers(item, *roles):
    for role in roles or item.cloth:
        if not item.cloth[role].layer:
            raise ValueError(
                f"cloth.{role}: missing UV layer for {item.cloth[role].rest}"
            )


def layout(item):
    if not item.cloth["main"].layout:
        raise ValueError(
            f"cloth.main: missing canvas layout for {item.cloth['main'].rest}"
        )


def reef_channel(item):
    if set(item.animation) != {"reef"}:
        raise ValueError("Expected a single reef channel")
    return item.animation["reef"]


def grid(item, *, sheet_count, reef_count=None):
    if item.cloth["main"].grid != (24, 32):
        raise ValueError("Fisherman readers require a 24 by 32 grid")
    item.require("objects", "WindCenter")
    layers(item)
    animation = item.animation
    if set(animation) != {"sheet", "reefIn", "reefOut"}:
        raise ValueError("Expected sheet, reefIn and reefOut channels")
    sheet = animation["sheet"]
    reef = animation["reefIn"]
    if (
        len(sheet.frames) != sheet_count
        or reef.fractions != animation["reefOut"].fractions
        or (reef_count is not None and len(reef.frames) != reef_count)
    ):
        raise ValueError("Invalid animation channel lengths or fractions")
    for key, c in animation.items():
        if reef_count is not None or key == "sheet":
            if not c.uniform:
                raise ValueError(f"{key} requires evenly spaced fractions")


def grid_channels(item):
    return tuple(
        (name, item.animation[key].frames)
        for name, key in (
            ("Sheet", "sheet"),
            ("ReefIn", "reefIn"),
            ("ReefOut", "reefOut"),
        )
    )


def check_motion(item, role, mode, stage=None):
    item.require("motions", role)
    motion = item.motions[role]
    if motion.mode != mode or motion.stage != stage:
        raise ValueError(f"motion.{role}: expected {mode} motion with stage {stage}")


def wind_centers(item):
    if "ringtail" in item.cloth:
        return ("WindCenter", "WindCenterMainTop", "WindCenterMain")
    if "topsail" in item.cloth:
        return ("WindCenter", "WindCenterMain")
    return ("WindCenter",)
