"""Ferry Pop • Via Marina. Run with Python 3 and NumPy. No samples or sound fonts."""

import argparse
import math
import wave
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[2] / "Assets" / "Resources" / "Audio"
RATE = 32_000
TAU = 2 * np.pi
BEAT = .60  # 100 bpm. Sixteen bars of 4/4 take exactly 1228800 frames.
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
            # Stereo impulse model of a small tiled room. Convolution wraps to
            # preserve the tail of the last bar under the first bar.
            ir_rng = np.random.default_rng(8233)
            t = times(1.5)
            impulse = np.zeros(len(x))
            for channel in range(2):
                reflected = ir_rng.standard_normal(len(t)) * np.exp(-t / .235)
                reflected[:round(.03 * RATE)] = 0
                reflected = np.convolve(reflected, [.25, .50, .25], "same")
                reflected -= np.convolve(reflected, np.ones(80)/80, "same")
                impulse[:len(t)] = reflected / np.linalg.norm(reflected)
                wet = np.fft.irfft(np.fft.rfft(dry[:,channel]) * np.fft.rfft(impulse))
                x[:,channel] += wet * .202
            x -= np.mean(x, axis=0)
        else:
            n = min(round(.040 * RATE), len(x) // 5)
            x[-n:] *= np.linspace(1, 0, n)[:, None]
        x = np.tanh(1.22 * x / np.max(np.abs(x)))
        pcm = np.rint(32767 * peak * x / np.max(np.abs(x))).astype("<i2")
        with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
            file.setparams((pcm.shape[1], 2, RATE, 0, "NONE", "not compressed"))
            file.writeframes(pcm.tobytes())


def guitar(midi, gate, position=.20, solo=False):
    """Nylon-string pluck. The fretted string vibrates through a resonant wooden body."""
    f = hz(midi + RNG.uniform(-.048, .048))
    t = times(gate + .15)
    pluck = position + RNG.uniform(-.012, .012)
    phase = TAU * f * (t + .00015 * (1 - np.exp(-68 * t)))
    sound = np.zeros_like(t)
    # Triangular displacement at the plucking point excites each mode differently.
    for h in range(1, 14):
        partial = h * f
        if partial > 7450:
            break
        level = np.sin(h * np.pi * pluck) / np.sin(np.pi * pluck) / h**1.42
        level *= .74 + .35 * np.exp(-((partial - 460) / 160)**2)
        level *= 1 + .28 * np.exp(-((partial - 1210) / 550)**2)
        decay = (.66 if solo else .48) / h**.79
        stiff = h * np.sqrt(1 + .000019 * h**2)
        sound += np.sin(phase * stiff) * level * envelope(t, decay, .002)
    # Damped soundboard resonance and tiny finger transient.
    sound += (.14 * np.sin(TAU * 211 * t) + .06 * np.sin(TAU * 409 * t)) * envelope(t, .023)
    sound += noise_for(sound, .08, 930, 5600, .014) * .085
    sound += np.sin(phase * 1.0023 + 1.06) * envelope(t,.39,.038) * .22
    return sound * np.exp(-np.maximum(t - gate, 0)/.032)


def noise_for(x, *args):
    burst = noise(*args)
    return np.pad(burst, (0, max(len(x) - len(burst), 0)))[:len(x)]


def upright(midi, gate):
    t = times(gate + .085)
    f = hz(midi)
    phase = TAU * f * (t + .00053 * (1 - np.exp(-55 * t)))
    body = (np.sin(phase) + .58 * np.sin(2 * phase + .52) * np.exp(-t * 1.6) +
            .30 * np.sin(3 * phase) * np.exp(-t * 4) +
            .18 * np.sin(4 * phase + .76) * np.exp(-t * 8) +
            .09 * np.sin(6 * phase) * np.exp(-t * 13))
    body = body * envelope(t, .40, .006)
    body += noise_for(t, .10, 125, 1450, .019) * .092
    return body * np.exp(-np.maximum(t - gate, 0) / .018)


def rim():
    """Gentle cross-stick and hollow side of drum, played as a bossa clave."""
    t = times(.138)
    dry = noise(.138, 1250, 4800, .009)
    return (.26*dry + np.sin(TAU * 492 * t)*envelope(t, .019)
            + .71 * np.sin(TAU * 827 * t)*envelope(t, .017)
            + .25 * np.sin(TAU * 1916 * t)*envelope(t, .011))


def brush(seconds):
    """Small brush swipe with a change of direction at the tip."""
    t = times(seconds)
    band = noise(seconds, 1200, 6600, seconds*.55, .028)
    return band * (.58 + .4*np.sin(np.pi * 1.9*t/seconds)**2)


def gourd(midi):
    """Muted hand drum."""
    f = hz(midi)
    return (sweep(f*1.26, f, .22, .058, .0017, .42) +
            .14 * noise(.22, 640, 3400, .013) +
            .18 * sweep(f*2.4, f*1.95, .22, .034, harmonics=.3))


def felt(midi):
    t = times(3.2)
    phase = TAU * hz(midi) * t
    attack = np.clip(t / .26, 0, 1)
    tail = np.cos(np.clip((t - 2.09) / 1.05, 0, 1) * np.pi/2)**2
    return (.8 * np.sin(phase) + .52 * np.sin(phase * 1.004 + .4)
            + .40 * np.sin(phase * 1.996)) * attack * tail


def theme():
    """Via Marina, original 16-bar bossa nova in D major. Beat times are local to a bar."""
    mix = Mix(64 * BEAT, loop=True)
    # Root, alternate bass and practical 4-note jazz guitar voicings.
    chords = {
        "D69": (38, 33, [54, 59, 64, 69]),
        "DM9": (38, 45, [54, 57, 61, 64]),
        "F#7": (42, 37, [52, 58, 61, 68]),
        "Bm9": (35, 42, [54, 57, 62, 73]),
        "B13": (35, 42, [51, 57, 61, 68]),
        "E9": (40, 35, [56, 59, 62, 66]),
        "Em9": (40, 35, [55, 59, 62, 66]),
        "A13": (33, 40, [55, 61, 66, 71]),
        "A7": (33, 40, [55, 61, 64, 69]),
        "GM9": (43, 38, [54, 59, 62, 69]),
        "Gm6": (43, 38, [52, 58, 62, 69]),
        "F#m": (42, 37, [52, 57, 61, 68]),
    }
    # Phrases alternate guitar and warm mallets. Octave pickups cross the loop point.
    chart = [
        ("D69", "nylon", [(0, 74), (.75, 76), (1.5, 78), (2.5, 81)]),
        ("F#7", "wood",  [(.5, 80), (1.5, 76), (2.25, 73), (3, 70)]),
        ("Bm9", "nylon", [(0, 71), (.75, 73), (1.5, 74), (2.55, 78), (3.5, 76)]),
        ("A13", "wood",  [(.25, 73), (.75, 71), (1.5, 69)]),
        ("D69", "nylon", [(0, 74), (.75, 76), (1.5, 78), (2.5, 81)]),
        ("E9",  "nylon", [(0, 83), (1.75, 80), (2.5, 78), (3.25, 76)]),
        ("Em9", "wood",  [(0, 79), (.75, 78), (1.5, 74), (3, 71)]),
        ("A7",  "nylon", [(.5, 73), (1, 76), (1.75, 73), (2.5, 69)]),
        ("GM9", "wood",  [(0, 71), (1.5, 74), (2, 78), (3.5, 81)]),
        ("Gm6", "wood",  [(.5, 79), (1.5, 76), (2.5, 74), (3.5, 70)]),
        ("F#m", "nylon", [(.25, 69), (.75, 73), (1.5, 76), (2.5, 80), (3, 78)]),
        ("B13", "nylon", [(.25, 75), (1, 73), (2.5, 71)]),
        ("Em9", "wood",  [(0, 76), (.75, 78), (1.5, 79), (2.5, 83)]),
        ("A13", "wood",  [(.5, 81), (1.5, 78), (2, 76), (2.75, 73), (3.5, 71)]),
        ("DM9", "nylon", [(.5, 69), (1, 73), (1.5, 74)]),
        ("A7",  "wood",  [(1.5, 64), (2, 69), (3.25, 71), (3.5, 73)]),
    ]
    for bar, (chord, lead, phrase) in enumerate(chart):
        root, other, pitches = chords[chord]

        def at(beat):
            return (bar*4 + beat) * BEAT

        for voice, pitch in enumerate(pitches):
            mix.add(at(0), felt(pitch), .017, -.45+voice*.3)

        # Short attacks anticipate the beat. The bass leaves space before chord changes.
        for pos, pitch, gain, duration in [(0, root, .285, .72), (1.51, root, .145, .15),
                                          (2, other, .25, .68), (3.53, other, .124, .13)]:
            if bar % 4 == 3 and pos > 3:
                continue
            mix.add(at(pos)+.012, upright(pitch, duration), gain)

        # Syncopated thumb/fingers pattern over two bars. Reverse on upstrokes.
        strums = ([(0, .072, .46), (1.50, .076, .241), (2.50, .064, .30), (3, .068, .28)]
                  if not bar % 2 else [(.50, .076, .28), (1.0, .058, .34),
                                       (2, .075, .46), (3.50, .068, .22)])
        for pos, gain, duration in strums:
            if bar in [3, 7, 15] and pos > 3:
                continue
            for i, pitch in enumerate(pitches):
                strum = (3-i if pos % 1 else i) * .009 + RNG.uniform(-.002, .002)
                mix.add(at(pos)+.003+strum, guitar(pitch, duration),
                        gain * RNG.uniform(.86, 1.1), -.48 + i*.17)

        for i, (pos, pitch) in enumerate(phrase):
            gate = min(.53, ((phrase[i+1][0] if i+1 < len(phrase) else 4.4) - pos) * BEAT*.85)
            when = at(pos) + RNG.uniform(-.004, .009)
            amp = (.152 if i==0 else .138) * RNG.uniform(.94, 1.06)
            if lead == "nylon":
                line = guitar(pitch, gate, .24, True)
                mix.add(when, line, amp, .18)
                mix.add(when+.22, line, .019, -.36)
            else:
                mix.add(when, note(pitch, "wood", 1.18), amp*.94, -.13)
                mix.add(when+.007, note(pitch, "glass", 1.38), amp*.28, .33)
            if i==0 and bar in (0, 4, 8, 12):
                mix.add(when+.005, note(pitch+12, "glass", .84), .036, .38)

        # Sand shaker, gentle brush swirls and kick. A pair of low congas answers the lead.
        for pos, weight in [(0, .204), (1.50, .080), (2, .166), (3.5, .073)]:
            if bar in (7,15) and pos>2:
                continue
            mix.add(at(pos), sweep(118, 59, .23, .061, .003, .40), weight)
        for pos in ([0, 1.5, 3] if not bar%2 else [1, 2.5]):
            mix.add(at(pos)+.006, rim(), .072, .24)
        for i in range(8):
            pos = i*.5 + (.012 if i%2 else 0)
            mix.add(at(pos) + RNG.uniform(-.006, .006),
                    noise(.14, 4750, 9400, .031, .005),
                    [.016, .025, .020, .031][i%4], -.4)
        for pos in [.93, 2.92]:
            mix.add(at(pos), brush(.28), .023, .32)
        if bar % 4 == 3:
            for pos, pitch, weight in [(2.52, 59, .10), (2.77, 54, .077), (3.15, 50, .109)]:
                mix.add(at(pos), gourd(pitch), weight, .20)
        elif bar % 4 == 2:
            mix.add(at(2.76), gourd(52), .071, .18)
    mix.save("music", .52)


def actions():
    """Pitched details echo the D-major theme, with quiet air and body layers."""
    m = Mix(.13)
    # A small hollow plastic key with a fast liquid plip.
    m.add(0, sweep(770, 905, .085, .016, .0008, .54), .42)
    m.add(.003, sweep(410, 268, .093, .022, .0012, .88), .63)
    m.add(.001, noise(.036, 1300, 7800, .006), .175)
    m.save("tap", .41)

    m = Mix(.37)
    # Brisk electric motor, rising smoothly with a little tyre rush.
    t = times(.35)
    phase = TAU * np.cumsum(83 + 82*np.sin(t*4.85)**1.3 + 2.3*np.sin(t*74))/RATE
    engine = np.sin(phase) + .40*np.sin(phase*2) + .27*np.sin(phase*3+.35)
    m.add(0, engine * envelope(t, .090, .116), .62)
    m.add(0, noise(.33, 305, 1380, .080, .112), .61)
    m.add(.042, noise(.27, 1150, 5200, .061, .139), .42)
    m.save("drive", .22)

    m = Mix(.25)
    # Soft thump and the springy chassis settling down.
    m.add(0, sweep(303, 137, .167, .030, .0015, 1.23), .68)
    m.add(.037, gourd(69), .27)
    m.add(.031, noise(.06, 1520, 5450, .010), .121)
    m.add(.038, sweep(437, 573, .124, .020, .002, .46), .19)
    m.save("park", .415)

    m = Mix(.35)
    # Two muted horn notes with closely tuned reeds.
    for delay, pitch in [(0, 235), (.12, 182)]:
        m.add(delay, sweep(pitch*1.24, pitch*.94, .18, .062, .005, 2.2), .53)
        m.add(delay+.003, sweep(pitch*1.5, pitch*1.18, .18, .055, .007, 1.6), .30)
        m.add(delay, noise(.059, 640, 2140, .018), .075)
    m.save("block", .465)

    m = Mix(.92)
    for i, pitch in enumerate([74, 78, 81]):
        start = i * .085
        m.add(start, sweep(hz(pitch)*.41, hz(pitch)*.987, .088, .038, .001, .83), .62)
        m.add(start+.005, sweep(252 + 32*i, 129+24*i, .16, .035, .0015, 1.0), .44)
        m.add(start+.017, note(pitch, "wood", .52), .45)
        m.add(start+.002, noise(.080, 2370, 7610, .020), .063)
    m.add(.17, sweep(247, 77, .34, .099), .60)
    m.add(.20, noise(.47, 2140, 8800, .105, .029), .071)
    for pos, pitch, gain in [(.235, 86, .38), (.30, 90, .17), (.362, 93, .105)]:
        m.add(pos, note(pitch, "glass", .66), gain)
    m.save("match", .65)

    m = Mix(1.96)
    # A nylon strum opens into a bright octave final cadence.
    for pos, pitch in [(0,69), (.115,74), (.225,78), (.34,81), (.56,83), (.78,86)]:
        m.add(pos, note(pitch, "wood", .92), .53)
        m.add(pos+.006, note(pitch, "glass", .84), .29)
    for pos, pitch in [(0,38), (.34,45), (.56,43), (.78,38)]:
        m.add(pos, upright(pitch, .44), .41)
        m.add(pos, sweep(170, 67, .27, .054), .45)
    for i,pitch in enumerate([54,57,62,66,71,76]):
        m.add(.788 + i*.009, guitar(pitch, .73), .22)
    for i,pitch in enumerate([62,66,69,74,78,81,86,90,93]):
        m.add(.79+i*.055, note(pitch, "glass", .80), .26 - i*.018)
    m.add(.76, noise(.82, 3100, 8800, .18, .032), .075)
    m.save("win", .665)

    m = Mix(1.41)
    for pos, pitch in [(0,74), (.18,69), (.36,66), (.61,59)]:
        m.add(pos, note(pitch, "wood", 1.15), .50)
        m.add(pos+.008, guitar(pitch-12, .31), .31)
    m.add(.62, upright(35,.44), .29)
    m.add(.62, note(62,"glass",.84), .20)
    m.save("lose", .51)

    m = Mix(.43)
    m.add(0, noise(.18,440,3500,.062,.027)[::-1], .12)
    m.add(.021, sweep(825,362,.18,.12,.08,.53), .37)
    m.add(.146, note(74,"wood",.38), .41)
    m.save("undo", .49)

    m = Mix(.73)
    m.add(0, note(78,"glass",.47), .35)
    m.add(.135, note(83,"glass",.58), .40)
    m.add(.138, note(71,"wood",.76), .26)
    m.save("hint", .46)

    m = Mix(.113)
    m.add(0, sweep(1050,508,.078,.024,.001,.64), .37)
    m.add(.005, sweep(387,174,.09,.026,.001,.5), .22)
    m.add(.002, noise(.060,1560,5280,.009), .090)
    m.save("click", .38)


def check_headroom(clips):
    """Test the volume contract, then stress the pitched combo at faster tap rates."""
    bed = clips["music"]
    offsets = range(0, len(bed), 3017)
    print(f"Testing {len(offsets)} starting offsets across the music loop.")
    for stress, master, motor, music in [(False, 1, 1, 1), (False, .78, .65, .38),
                                         (True, .78, .65, .38)]:
        events = []
        for i in range(12 if stress else 6):
            start = .24 + (.27 if stress else .41) * i
            arrival = start + (.208 if stress else .31)
            events.extend([(start, "tap", 0), (start, "drive", 0)])
            if i%3 == 2:
                events.append((arrival, "match", [0,2,4,7][i//3] if stress else 0))
            else:
                events.append((arrival, "park", 0))
        events.append((start + .76, "win", 0))
        effects = np.zeros(round(6.2 * RATE))
        for start, name, shift in events:
            x = clips[name][:,0]
            if shift:
                x = np.interp(np.arange(0,len(x),2**(shift/12)), np.arange(len(x)), x)
            pos = round(start * RATE)
            effects[pos:pos + len(x)] += x * master * (motor if name == "drive" else 1)
        # A variable start time lets us catch peaks coincident with the bass drum.
        looped = np.vstack((bed, bed[:len(effects)])) * music
        # For music quieter than the safety limit, skip samples whose worst
        # possible sum is already below the local peak found at offset zero.
        worst = np.max(np.abs(effects[:,None] + looped[:len(effects)]))
        candidates = np.flatnonzero(np.abs(effects) + np.max(np.abs(looped)) >= worst)
        for i in offsets:
            worst = max(worst, np.max(np.abs(effects[candidates, None] + looped[i+candidates])))
        label = "12 taps + pitched combo" if stress else "6 taps + win"
        print(f"{label}, music {music:.2f}, SFX {master:.2f}, drive {motor * master:.3f}: peak {worst:.3f}")
        if music < 1:
            assert worst < .95, "Leave headroom for overlapping transients"


def check():
    def db(x):
        return 20 * math.log10(x)

    files = list(OUT.glob("*.wav"))
    seconds = {"tap":.13, "drive":.37, "park":.25, "block":.35, "match":.92,
               "win":1.96, "lose":1.41, "undo":.43, "hint":.73, "click":.113,
               "music":64 * BEAT}
    assert sorted(p.stem for p in files) == sorted(seconds)
    assert sum(p.stat().st_size for p in files) < 5_500_000
    clips = {}
    for path in sorted(files):
        with wave.open(str(path), "rb") as file:
            assert file.getframerate() == RATE and file.getsampwidth() == 2
            assert file.getnframes() == round(seconds[path.stem] * RATE)
            raw = file.readframes(file.getnframes())
            x = np.frombuffer(raw, "<i2").astype(float).reshape(-1, file.getnchannels()) / 32768
        clips[path.stem] = x
        peak = np.max(np.abs(x))
        rms = np.sqrt(np.mean(x ** 2))
        assert .01 < rms < peak < .80
        if path.stem == "music":
            assert x.shape[1] == 2
            # Validate the loop seam against the median change in one sample.
            jump = np.max(np.abs(x[-1] - x[0]))
            median = np.median(np.abs(np.diff(x, axis=0)))
            print(f"Loop seam change {jump * 32768:.0f} (median {median * 32768:.0f} PCM units)")
            assert jump <= median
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
