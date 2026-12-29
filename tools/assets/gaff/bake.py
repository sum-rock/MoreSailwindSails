"""Render the gaff with the common mast-mounted mesh format."""

from pathlib import Path
from tools.assets.gaff.authoring import (
    has_ringtail,
    reef_samples,
    source_mark,
    strike_frames,
    wind_centers,
)
from tools.assets.rendering import render

ATTACHMENTS = (
    "HalyardRoute",
    "HalyardTie",
    "SheetLineAttachment",
)
CORNERS = ("Tack", "Throat", "Peak", "Clew")


def number(value):
    return ("0" if value == 0 else format(value, ".9g")) + "f"


def components(values):
    return ", ".join(number(n) for n in values)


def vector(values, kind="Vector3"):
    return f"new {kind}({components(values)})"


def matrix(transform):
    return ", ".join(vector(column, "Vector4") for column in transform)


def bake(*, data, cut):
    samples = dict(reef_samples(cut=cut))
    fractions = list(samples.values())
    if len(data["ReefPoses"]) != len(fractions):
        raise ValueError("Gaff reef samples do not match authored timing")
    ringtail_parts = (
        ("RingtailBoom", "RingtailClub", "RingtailBoomLashings", "RingtailClubTies")
        if has_ringtail(cut=cut)
        else ()
    )
    return render(
        template=Path(__file__).with_name("topsail_gaff.cs.jinja"),
        reef_fractions=fractions,
        strikes={
            name: samples[frame] for name, frame in strike_frames(cut=cut).items()
        },
        cut=cut,
        struck=False,
        canvas=data["Canvas"]["Image"],
        gaff_length=number(data["GaffLength"]),
        boom_length=number(data["BoomLength"]),
        mark=source_mark(cut=cut),
        ringtail=bool(ringtail_parts),
        matrix=matrix,
        parts={
            name: data[name]
            for name in (
                "Sail",
                "Boom",
                "BoomFittings",
                "TopBlock",
                "SheetBlock",
                "GaffSpar",
                "BoomJaws",
                "GaffJaws",
                *ringtail_parts,
            )
        },
        palette=data["Palette"],
        routes=data["Routes"],
        poses=data["ReefPoses"],
        radius=number(data["ReferenceMastRadius"]),
        gaff_jaw_reach=number(data["GaffJawReach"]),
        attachments={name: vector(data[name]) for name in ATTACHMENTS},
        corners={name: data[name] for name in CORNERS},
        windcenters={name: data[name] for name in wind_centers(cut=cut)},
        topsail=data,
        vector=vector,
        components=components,
        number=number,
    )
