"""Derive gaff sampling and strike events from the authored frame intervals."""

from dataclasses import dataclass


@dataclass(frozen=True)
class GaffSettings:
    billow_frame: int
    strike_duration: int
    hold_duration: int
    sample_interval: int
    main_duration: int
    ringtail: bool

    @property
    def wind_centers(self):
        if self.ringtail:
            return ("WindCenter", "WindCenterMainTop", "WindCenterMain")
        return ("WindCenter", "WindCenterMain")

    @property
    def ringtail_frames(self):
        # Sampling every frame keeps the moving folds from shrinking during playback.
        return range(self.billow_frame, self.billow_frame + self.strike_duration + 1)

    @property
    def strike_frames(self):
        first = self.billow_frame + self.strike_duration
        if self.ringtail:
            return {
                "RingtailSail": first,
                "TopSail": first + self.hold_duration + self.strike_duration,
            }
        return {"TopSail": first}

    def reef_samples(self):
        # Each auxiliary sail takes 20% of reef travel followed by a 5% hold.
        end = self.strike_frames["TopSail"]
        start = 0.25 if self.ringtail else 0
        if self.ringtail:
            for frame in self.ringtail_frames:
                yield frame, (frame - self.billow_frame) / (5 * self.strike_duration)
        for offset in range(0, self.strike_duration + 1, self.sample_interval):
            yield (
                end - self.strike_duration + offset,
                start + offset / (5 * self.strike_duration),
            )
        for offset in range(0, self.main_duration + 1, self.sample_interval):
            yield (
                end + self.hold_duration + offset,
                start + 0.25 + (0.75 - start) * offset / self.main_duration,
            )
