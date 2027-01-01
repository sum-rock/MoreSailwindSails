"""Stable MSS2 identifiers and primitive layouts."""

from struct import Struct

# MSS2 IDs are stable across bakes. ID 6 is retired.
KINDS = {
    "gaff": 0,
    "gaff_struck": 1,
    "loose_foot_spritsail": 2,
    "loose_foot_spritsail_struck": 3,
    "staysail": 4,
    "flying_sail": 5,
    "spencer": 7,
    "spencer_struck": 8,
    "staysail_struck": 9,
}
HEADER = Struct("<III")  # kind, file length, section count
ENTRY = Struct(
    "<BBIII"
)  # UTF-8 name length, type, payload-relative offset, length, count
ROWS = {key: Struct("<" + key) for key in ("s", "i", "H", "f", "2f", "3f", "4f", "16f")}
