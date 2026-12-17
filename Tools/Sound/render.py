"""Ferry Pop audio. Run with Python 3 and numpy. No samples or sound fonts."""

import argparse
import math
import wave
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[2] / "Assets" / "Resources" / "Audio"
RATE = 32_000
TAU = 2 * np.pi
BEAT = .60  # 100 bpm. Eight bars of 4/4 take exactly 614400 frames.
RNG = np.random.default_rng(946)


def hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def times(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def envelope(t, decay, attack=.0015):
    edge = np.clip((t[-1] - t) / .018, 0, 1)
    return np.exp(-t / decay) * (1 - np.exp(-t / attack)) * edge


def sweep(start, end, seconds, decay, attack=.001, harmonics=0):
    """A bubble or soft impact with a gliding pitch."""
    t = times(seconds)
    f = end + (start - end) * np.exp(-t * 5 / seconds)
    angle = TAU * np.cumsum(f) / RATE
    return envelope(t, decay, attack) * (
        np.sin(angle) + harmonics * (.32 * np.sin(2 * angle) + .19 * np.sin(3 * angle)))


def noise(seconds, low, high, decay, attack=.001):
    """Filter a fresh deterministic noise burst into the specified band."""
    t = times(seconds)
    f = np.fft.rfftfreq(len(t), 1 / RATE)
    spectrum = np.fft.rfft(RNG.standard_normal(len(t)))
    band = np.exp(-(f / high) ** 4) * (1 - np.exp(-(f / low) ** 4))
    x = np.fft.irfft(spectrum * band, n=len(t))
    return x / np.std(x) * envelope(t, decay, attack)


def note(midi, instrument, length=1):
    """Partial frequencies, amplitudes and decay rates for each material."""
    modes, seconds, decay, attack = {
        "wood": ([(1, 1, 1), (2, .13, .48), (3.99, .27, .19), (9.31, .08, .12)],
                 .90, .19, .002),
        "glass": ([(1, 1, 1), (2.005, .26, .64), (3.01, .13, .45), (4.76, .10, .19)],
                  1.30, .28, .003),
        "pluck": ([(1, 1, 1), (2.002, .46, .60), (3.005, .25, .51), (4, .12, .30)],
                  .58, .125, .0035),
        "bass": ([(1, 1, 1), (2, .48, .88), (3, .24, .57), (4, .12, .42)],
                 1.18, .285, .007),
    }[instrument]
    t = times(seconds * length)
    # String tension and hammer strike relax into the sustained note.
    phase = TAU * hz(midi) * (t + .00012 * (1 - np.exp(-t * 94)))
    x = np.zeros_like(t)
    for ratio, level, release in modes:
        if ratio * hz(midi) < RATE * .45:
            x += level * envelope(t, decay * length * release, attack) * np.sin(phase * ratio)
    return x


class Mix:
    def __init__(self, seconds, loop=False):
        self.loop = loop
        self.frames = np.zeros((round(seconds * RATE), 2 if loop else 1))

    def add(self, start, sound, gain, pan=0):
        # Split across the loop point so reverb and pickups continue into bar one.
        offset = round(start * RATE)
        if self.loop:
            offset %= len(self.frames)
        size = min(len(sound), len(self.frames) - offset)
        if size <= 0:
            return
        stereo = np.sqrt([1 - pan, 1 + pan]) if self.loop else 1
        self.frames[offset:offset + size] += sound[:size, None] * gain * stereo
        if self.loop and size < len(sound):
            self.add(0, sound[size:], gain, pan)

    def save(self, name, peak=.70):
        x = self.frames
        # Very short reflections, then a diffuse tail to glue the instruments.
        dry = x.copy()
        for index, delay in enumerate([.026, .039, .070, .091, .143, .211, .367]):
            level = [.078, .067, .044, .041, .031, .021, .012][index]
            for channel in range(x.shape[1]):
                n = round((delay + channel * .005) * RATE)
                reflected = np.roll(dry[:, -1 - channel], n)
                if not self.loop:
                    reflected[:n] = 0
                x[:, channel] += level * reflected
        if self.loop:
            x -= np.mean(x, axis=0)
        else:
            n = min(round(.040 * RATE), len(x) // 5)
            x[-n:] *= np.linspace(1, 0, n)[:, None]
        x = np.tanh(1.22 * x / np.max(np.abs(x)))
        pcm = np.rint(32767 * peak * x / np.max(np.abs(x))).astype("<i2")
        with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
            file.setparams((pcm.shape[1], 2, RATE, 0, "NONE", "not compressed"))
            file.writeframes(pcm.tobytes())


def theme():
    """Driftwood, an eight-bar call and response in D major."""
    mix = Mix(32 * BEAT, loop=True)
    # Bass, second bass note, three upper voices, short melody (beat, pitch).
    score = [
        (38, 45, [54, 59, 64], [(0, 74), (.76, 78), (1.5, 81), (2.55, 83), (3, 81)]),
        (35, 42, [54, 57, 62], [(.5, 78), (1.5, 74), (3.55, 71)]),
        (40, 47, [55, 59, 62], [(0, 76), (.76, 79), (1.5, 83), (2.55, 86), (3, 83)]),
        (33, 40, [55, 59, 61], [(.5, 81), (1.55, 76), (2.28, 73)]),
        (43, 38, [55, 59, 66], [(0, 74), (.76, 78), (1.5, 79), (2, 81), (3.52, 83)]),
        (42, 37, [52, 57, 61], [(0, 81), (1.54, 78), (2.54, 76), (3, 73)]),
        (40, 35, [55, 59, 62], [(.5, 71), (1, 74), (1.78, 76), (2.53, 79), (3, 78)]),
        (33, 40, [55, 62, 64], [(0, 76), (1.5, 74), (2.04, 73), (3.54, 69)]),
    ]
    for bar, (root, fifth, chord, tune) in enumerate(score):
        start = 4 * bar * BEAT
        for pos, pitch, strength in [(0, root, .40), (1.55, fifth, .24), (2, root, .30),
                                      (3.54, root + 12, .18)]:
            mix.add(start + pos * BEAT, note(pitch, "bass", .76 if pos else 1.12), strength)
        for offbeat in [.54, 1.54, 2.54, 3.54]:
            if bar == 7 and offbeat > 3:
                continue
            if bar == 7 and offbeat > 2:
                chord = [55, 61, 64]
            for voice, pitch in enumerate(chord):
                strum = .011 * voice + RNG.uniform(-.002, .002)
                mix.add(start + offbeat * BEAT + strum, note(pitch, "pluck", .86),
                        .090 if offbeat in [.54, 2.54] else .058, -.39 + .32 * voice)
        for pos, pitch in tune:
            mix.add(start + pos * BEAT, note(pitch, "wood"), .24 if pos % 1 < .1 else .20, -.13)
            mix.add(start + pos * BEAT + .246, note(pitch, "wood", .8), .038, .39)
        if bar in (1, 3, 5, 7):
            reply = {1: [81, 78], 3: [83, 81], 5: [78, 76], 7: [73, 81]}[bar]
            for pos, pitch in zip([2.58, 3.05], reply):
                mix.add(start + pos * BEAT, note(pitch, "glass", .95), .107, .40)
        for pos in [0, 2.03]:
            mix.add(start + pos * BEAT, sweep(147, 58, .27, .074), .25)
        for pos in [1.01, 3.02]:
            mix.add(start + pos * BEAT, noise(.15, 820, 5200, .032), .047, .19)
            mix.add(start + pos * BEAT, sweep(620, 487, .09, .019), .098, .14)
        for i in range(8):
            time = start + (.50 * i + .049 * (i % 2)) * BEAT + RNG.uniform(-.008, .008)
            mix.add(time, noise(.138, 5100, 9960, .038, .009),
                    .032 if i % 2 else .017, -.39)
    mix.save("music", .55)


def actions():
    m = Mix(.13)
    m.add(0, sweep(560, 950, .095, .026, harmonics=.54), .44)
    m.add(.004, noise(.050, 1300, 4600, .012), .051)
    m.save("tap", .47)

    m = Mix(.37)
    m.add(0, noise(.31, 390, 1960, .084, .094), .42)
    m.add(.034, noise(.28, 1300, 4200, .065, .15), .24)
    m.add(0, sweep(113, 296, .32, .098, .076, 1.18), .52)
    m.save("drive", .34)

    m = Mix(.25)
    m.add(0, sweep(384, 130, .14, .046, harmonics=.68), .61)
    m.add(.027, note(69, "wood", .25), .38)
    m.add(.024, noise(.069, 2200, 5500, .011), .068)
    m.save("park", .50)

    m = Mix(.35)
    for delay, pitch in [(0, 235), (.12, 182)]:
        m.add(delay, sweep(pitch * 1.37, pitch * .94, .19, .068, .004, 2.12), .5)
        m.add(delay, noise(.071, 620, 1980, .019), .062)
    m.save("block", .52)

    m = Mix(.92)
    for i, pitch in enumerate([74, 78, 81]):
        time = i * .085
        m.add(time, sweep(hz(pitch) * .41, hz(pitch), .079, .034, harmonics=.7), .61)
        m.add(time + .016, note(pitch, "wood", .53), .54)
        m.add(time + .003, noise(.09, 2600, 7200, .021), .064)
    m.add(.17, sweep(251, 81, .31, .085), .42)
    m.add(.235, note(86, "glass", .58), .49)
    m.add(.301, note(93, "glass", .36), .18)
    m.add(.371, note(90, "glass", .34), .12)
    m.save("match")

    m = Mix(1.96)
    for pos, pitch in [(0, 69), (.115, 74), (.225, 78), (.34, 81), (.56, 83), (.78, 86)]:
        m.add(pos, note(pitch, "wood", .86), .58)
        m.add(pos + .008, note(pitch, "glass", .81), .30)
    for pos, pitch in [(0, 38), (.34, 45), (.56, 43), (.78, 38)]:
        m.add(pos, note(pitch, "bass", .98), .42)
        m.add(pos, sweep(180, 70, .26, .058), .41)
    for i, pitch in enumerate([62, 66, 69, 74, 78, 81, 86, 90, 93]):
        m.add(.79 + i * .055, note(pitch, "glass", .80), .29 - i * .018)
    m.add(.77, noise(.79, 3900, 9900, .16, .021), .077)
    m.save("win", .74)

    m = Mix(1.41)
    for pos, pitch in [(0, 74), (.18, 69), (.36, 66), (.61, 59)]:
        m.add(pos, note(pitch, "wood", 1.17), .52)
        m.add(pos, note(pitch - 12, "pluck", 1.26), .29)
    m.add(.62, note(35, "bass", .86), .30)
    m.add(.62, note(62, "glass", .84), .18)
    m.save("lose", .54)

    m = Mix(.43)
    m.add(0, noise(.18, 440, 3500, .062, .027)[::-1], .092)
    m.add(.023, sweep(935, 390, .18, .12, .08, .53), .39)
    m.add(.146, note(74, "wood", .33), .38)
    m.save("undo", .52)

    m = Mix(.73)
    m.add(0, note(78, "glass", .47), .34)
    m.add(.135, note(83, "glass", .58), .43)
    m.save("hint", .48)

    m = Mix(.113)
    m.add(0, sweep(1180, 620, .08, .025, .001, .52), .41)
    m.add(.002, noise(.060, 1560, 5280, .010), .087)
    m.save("click", .42)


def check_headroom(clips):
    """Model six quick pickups, two matches and the final fanfare."""
    bed = clips["music"]
    events = []
    for i in range(6):
        t = .24 + .41 * i
        events.extend([(t, "tap"), (t, "drive"), (t + .31, "match" if i % 3 == 2 else "park")])
    events.append((t + .76, "win"))
    for master, motor, music in [(1, 1, 1), (.78, .65, .38)]:
        effects = np.zeros_like(bed[:round(5.2 * RATE)])
        for start, name in events:
            x = clips[name]
            pos = round(start * RATE)
            effects[pos:pos + len(x)] += x * master * (motor if name == "drive" else 1)
        # A variable start time lets us catch peaks coincident with the bass drum.
        looped = np.vstack((bed, bed[:len(effects)])) * music
        worst = max(np.max(np.abs(effects + looped[i:i + len(effects)]))
                    for i in range(0, len(bed), 3017))
        print(f"Music {music:.2f}, SFX {master:.2f}, drive {motor * master:.2f}: peak {worst:.3f}")
        if music < 1:
            assert worst < .95, "Leave headroom for overlapping transients"


def check():
    def db(x):
        return 20 * math.log10(x)

    files = list(OUT.glob("*.wav"))
    names = "tap drive park block match win lose undo hint click music".split()
    assert sorted(p.stem for p in files) == sorted(names)
    assert sum(p.stat().st_size for p in files) < 3_000_000
    clips = {}
    for path in sorted(files):
        with wave.open(str(path), "rb") as file:
            assert file.getframerate() == RATE and file.getsampwidth() == 2
            raw = file.readframes(file.getnframes())
            x = np.frombuffer(raw, "<i2").astype(float).reshape(-1, file.getnchannels()) / 32768
        clips[path.stem] = x
        peak = np.max(np.abs(x))
        rms = np.sqrt(np.mean(x ** 2))
        assert .01 < rms < peak < .80
        if path.stem == "music":
            assert x.shape == (round(RATE * 32 * BEAT), 2)
            # The seam should have no more slew than an ordinary transition.
            assert np.max(np.abs(x[-1] - x[0])) < np.percentile(np.abs(np.diff(x, axis=0)), 99)
        else:
            assert x.shape[1] == 1 and x[0, 0] == 0 and x[-1, 0] == 0
        print(f"{path.stem:6s} {len(x)/RATE:6.3f}s   peak {db(peak):5.1f}   RMS {db(rms):5.1f} dBFS")
    check_headroom(clips)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Verify the committed mix without writing")
    if not parser.parse_args().check:
        OUT.mkdir(parents=True, exist_ok=True)
        theme()
        actions()
    check()
