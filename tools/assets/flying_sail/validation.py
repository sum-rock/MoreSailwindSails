"""Validate the flying_sail runtime contract without loading Blender."""

from tools.assets.validation import grid


def validate(item):
    grid(item, sheet_count=6, reef_count=6)
