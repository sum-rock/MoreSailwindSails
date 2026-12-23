"""Cut choices, paths and reef timing for authored topsail gaffs."""

from tools.settings import ROOT

CUTS = ("A-T", "A-TR", "B-T", "B-TR", "C-T", "C-TR", "D-T", "D-TR")


def has_ringtail(*, cut):
    return cut.endswith("-TR")


def source_mark(*, cut):
    return "Mk" + cut.replace("-", "_")


def wind_centers(*, cut):
    if has_ringtail(cut=cut):
        return ("WindCenter", "WindCenterMainTop", "WindCenterMain")
    return ("WindCenter", "WindCenterMain")


def asset_path(*, cut):
    return ROOT / f"assets/gaff/mss_gaff-mk{cut}.blend"


def source_path(*, cut):
    mark = source_mark(cut=cut)
    return ROOT / f"src/Sails/Gaff/{mark}/Gaff{mark}BakedAsset.g.cs"


# The ringtail uses the club and boom keyframes. Each auxiliary sail takes
# 20% of reef travel followed by a 5% hold. The mainsail uses the remainder.
BILLOW_FRAME = 60
RINGTAIL_FRAMES = tuple(BILLOW_FRAME + offset for offset in (0, 10, 20, 32, 44, 54, 60))


def strike_frames(*, cut):
    if has_ringtail(cut=cut):
        return {"RingtailSail": RINGTAIL_FRAMES[-1], "TopSail": BILLOW_FRAME + 160}
    return {"TopSail": BILLOW_FRAME + 60}


def reef_samples(*, cut):
    topsail_end = strike_frames(cut=cut)["TopSail"]
    start = 0.25 if has_ringtail(cut=cut) else 0
    if has_ringtail(cut=cut):
        for frame in RINGTAIL_FRAMES:
            yield frame, (frame - BILLOW_FRAME) / 300
    for step in range(4):
        yield topsail_end - 60 + step * 20, start + step / 15
    for step in range(6):
        yield topsail_end + 40 + step * 20, start + 0.25 + (0.75 - start) * step / 5
