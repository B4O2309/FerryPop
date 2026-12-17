"""Ferry Pop • Chạm mây. Render with Python 3 and NumPy. No samples or sound fonts."""

import argparse
import math
import wave
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[2] / "Assets" / "Resources" / "Audio"
RATE = 32_000
TAU = 2 * np.pi
BEAT = .6  # 100 bpm in 4/4.
RNG = np.random.default_rng(11278)


def hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def times(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def envelope(t, decay, attack=.0015):
    edge = np.clip((t[-1] - t) / .018, 0, 1)
    return np.exp(-t / decay) * (1 - np.exp(-t / attack)) * edge


def sweep(start, end, seconds, decay, attack=.001, harmonics=0):
    """Pitch of a stroke relaxes as the membrane returns to rest."""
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


def noise_for(x, *args):
    burst = noise(*args)
    return np.pad(burst, (0, max(len(x) - len(burst), 0)))[:len(x)]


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
            level = [.058, .045, .030, .032, .025, .016, .012][index]
            for channel in range(x.shape[1]):
                n = round((delay + channel * .005) * RATE)
                reflected = np.roll(dry[:, -1 - channel], n)
                if not self.loop:
                    reflected[:n] = 0
                x[:, channel] += level * reflected
        if self.loop:
            # Stereo diffuse reverb. Circular convolution wraps to
            # preserve the tail of the last bar under the first bar.
            ir_rng = np.random.default_rng(38253)
            t = times(2)
            impulse = np.zeros(len(x))
            for channel in range(2):
                reflected = ir_rng.standard_normal(len(t)) * np.exp(-t / .39)
                reflected[:round(.03 * RATE)] = 0
                reflected = np.convolve(reflected, [.25, .50, .25], "same")
                reflected -= np.convolve(reflected, np.ones(80)/80, "same")
                impulse[:len(t)] = reflected / np.linalg.norm(reflected)
                wet = np.fft.irfft(np.fft.rfft(dry[:,channel]) * np.fft.rfft(impulse))
                x[:,channel] += wet * .198
            x -= np.mean(x, axis=0)
        else:
            n = min(round(.040 * RATE), len(x) // 5)
            x[-n:] *= np.linspace(1, 0, n)[:, None]
        x = np.tanh(1.22 * x / np.max(np.abs(x)))
        pcm = np.rint(32767 * peak * x / np.max(np.abs(x))).astype("<i2")
        if self.loop:
            # Cut both channels at a gentle point in the existing circular signal.
            # Shift by <2 ms. No added samples, fades, or time stretching.
            edges = np.abs(np.diff(pcm[-65:].astype(np.int32), axis=0)).max(axis=1)
            pcm = np.roll(pcm, len(edges) - int(np.argmin(edges)), axis=0)
        with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
            file.setparams((pcm.shape[1], 2, RATE, 0, "NONE", "not compressed"))
            file.writeframes(pcm.tobytes())


def mallet(midi, kind="marimba", length=1):
    """Pitched blocks and tiny springs. Higher modes decay at independent rates."""
    modes, seconds, decay, attack = {
        "marimba": ([(1, 1, 1), (2, .07, .3), (3.996, .217, .29), (9.91, .064, .12)],
                    .94, .218, .003),
        "musicbox": ([(1, 1, 1), (1.0019, .43, .98), (2.012, .19, .36), (5.975, .13, .27),
                      (9.143, .060, .12)], 1.94, .428, .0018),
        "key": ([(1, 1, 1), (1.605, .568, .71), (2.44, .41, .59), (3.37, .13, .25)],
                .147, .026, .0009),
    }[kind]
    t = times(seconds * length)
    f = hz(midi)
    phase = TAU * f * (t + .00008 * (1 - np.exp(-t * 103)))
    x = np.zeros_like(t)
    for ratio, level, release in modes:
        if ratio * f < RATE * .43:
            x += level * envelope(t, decay * length * release, attack) * np.sin(phase * ratio)
    return x


def pizz(midi, gate=.42):
    """Finger pluck on a stopped string. Short gate, soft impulse and body."""
    t = times(gate + .13)
    f = hz(midi + RNG.uniform(-.026, .026))
    phase = TAU * f * (t + .00022 * (1 - np.exp(-54 * t)))
    pluck = RNG.uniform(.18, .25)
    x = np.zeros_like(t)
    for n in range(1, 10):
        ratio = n * np.sqrt(1 + .000073 * n * n)
        if ratio * f > 7500:
            break
        level = np.sin(n * np.pi * pluck) / np.sin(np.pi * pluck) / n ** 1.46
        x += level * np.sin(phase * ratio + .16 * n) * envelope(t, .31 / n ** .9, .002)
    x += .18 * np.sin(phase * .996 + .2) * envelope(t, .26, .012)
    x += .16 * np.sin(TAU * 316 * t) * envelope(t, .036, .003)
    x += .061 * noise_for(t, .082, 870, 4300, .013)
    return x * np.exp(-np.maximum(t - gate, 0) / .028)


def keys(midi, gate):
    """Warm FM keys, with two softly detuned tines and a gentle tremolo."""
    t = times(gate + .68)
    phase = TAU * hz(midi) * t
    mod = .4 * np.exp(-t * 5) * np.sin(2.002 * phase)
    tone = np.sin(phase + mod) + .56 * np.sin(phase * .9986 - .53 + mod)
    level = envelope(t, 1.33, .034) * (1 + .055 * np.sin(TAU * 4.2 * t + midi))
    return tone * level * np.exp(-np.maximum(t - gate, 0) / .173)


def bass(midi, gate):
    t = times(gate + .15)
    phase = TAU * hz(midi) * (t + .00085 * (1 - np.exp(-39 * t)))
    tone = np.sin(phase + .45 * np.sin(phase + .22) * np.exp(-2 * t))
    tone += np.sin(2 * phase + .57) * .308 * np.exp(-2.9 * t)
    tone += np.sin(3 * phase + .21) * .21 * np.exp(-4.1 * t)
    return tone * envelope(t, .614, .008) * np.exp(-np.maximum(t - gate, 0) / .041)


def kick():
    t = times(.34)
    phase = TAU * (68 * t + 2.72 * (1 - np.exp(-69 * t)))
    return (np.sin(phase) + .208 * np.sin(2 * phase)) * envelope(t, .079, .0019)


def snap():
    """Finger snap mellowed by a felt cover."""
    return (sweep(566,348,.14,.019,.001,.49)
            + .44 * noise(.14,1750,6100,.012,.0015)
            + .25 * noise(.14,890,3100,.028,.0046))


def theme():
    """Chạm mây. F major, slightly swung sixteenth notes."""
    mix = Mix(64 * BEAT, loop=True)
    # Bass, alternating note, voicing. Middle voices remain below the melody.
    chords = {
        "F6":  (41, 36, [53, 57, 60, 62]),
        "C/E": (40, 43, [52, 55, 60, 64]),
        "Dm9": (38, 45, [53, 57, 60, 64]),
        "Cm7": (36, 43, [51, 55, 58, 63]),
        "Bb":  (34, 41, [50, 53, 57, 60]),
        "Am7": (33, 40, [48, 52, 55, 60]),
        "Gm9": (43, 38, [50, 53, 58, 65]),
        "C7":  (36, 43, [52, 55, 58, 62]),
        "A7":  (33, 40, [49, 52, 55, 61]),
        "F/A": (45, 36, [53, 57, 60, 65]),
    }
    # Every note is (sixteenth offset, MIDI pitch). A short climbing figure
    # returns on the music box and later in a lower register on the strings.
    chart = [
        ("F6", "marimba", [(0,69),(3,72),(6,74),(8,77),(13,72)]),
        ("C/E","marimba", [(0,67),(3,69),(6,72),(11,67)]),
        ("Dm9","musicbox",[(0,65),(3,69),(6,72),(9,76),(12,74)]),
        ("Cm7","pizz",    [(0,70),(2,69),(4,67),(8,63)]),
        ("Bb", "marimba", [(0,65),(3,69),(6,72),(8,74),(12,72),(14,69)]),
        ("Am7","pizz",    [(0,67),(3,64),(6,60),(10,64),(12,67)]),
        ("Gm9","marimba", [(0,65),(3,67),(6,70),(11,69),(13,67)]),
        ("C7", "musicbox",[(0,64),(4,67),(8,72)]),
        ("Dm9","pizz",    [(0,62),(3,65),(6,69),(8,72),(13,69)]),
        ("A7", "marimba", [(0,64),(6,61),(8,64),(11,67),(14,69)]),
        ("Bb", "musicbox",[(0,70),(4,72),(6,74),(11,77)]),
        ("C7", "marimba", [(0,76),(3,74),(6,72),(10,67)]),
        ("F/A","musicbox",[(0,69),(3,72),(6,74),(8,77),(13,72)]),
        ("Dm9","marimba", [(0,69),(3,65),(6,64),(8,62),(12,65)]),
        ("Gm9","pizz",    [(0,67),(3,70),(6,74),(10,72),(12,70)]),
        ("C7", "marimba", [(0,67),(2,64),(4,62),(8,60)]),
    ]
    assert len(chart) == 16
    for bar, (symbol, voice, phrase) in enumerate(chart):
        root, alt, voicing = chords[symbol]

        def at(step):
            # Displace odd subdivisions without accumulating drift at the seam.
            return (bar * 4 + step / 4) * BEAT + (step % 2) * .019

        rest = bar in (7, 15)
        for j, note in enumerate(voicing):
            mix.add(at(0) + .005 * j, keys(note, 1.48 if rest else 2.10),
                    .043, (-.43, .40, -.29, .24)[j])
        # Two short pizzicato stabs, interlocked with a little mallet reply.
        for step in ([3] if rest else [3, 10]):
            for j in range(1,4):
                mix.add(at(step) + j * .009, pizz(voicing[j], .164),
                        .058 if step == 3 else .051, -.39)
        if bar % 4 in [0, 2]:
            for step, note in [(11, voicing[0]), (14, voicing[2])]:
                mix.add(at(step), mallet(note, length=.68), .093, .41)

        for j, (step, note) in enumerate(phrase):
            start = at(step) + RNG.uniform(.004, .012)
            lead = pizz(note, .47) if voice == "pizz" else mallet(note, voice)
            gain = {"pizz":.169, "musicbox":.106, "marimba":.212}[voice]
            gain *= RNG.uniform(.88, 1.) * (1.10 if j == 0 else 1.)
            mix.add(start, lead, gain, .08)
            mix.add(start + .45, lead, gain * .091, -.48)
            if voice == "musicbox":
                mix.add(start, mallet(note-12, length=.86), .086, .27)
            if voice == "marimba" and j in (0, 3):
                mix.add(start + .009, mallet(note+12,"musicbox",.82), .024, -.34)
        if bar % 4 == 3:
            notes = {3:[67,70,72], 7:[64,65,67], 11:[67,69,70], 15:[60,64,67]}[bar]
            for j, pitch in enumerate(notes):
                mix.add(at(12 + j), mallet(pitch, "musicbox", .69), .073, .42)

        # Syncopated rubber bass, kick, shaker and soft finger snaps.
        for step, pitch, gate, gain in [(0,root,.537,.199),(6,root+12,.164,.107),
                                        (8,alt,.447,.157),(14,root+12,.150,.092)]:
            if rest and step >= 6:
                continue
            mix.add(at(step) + .012, bass(pitch, gate), gain)
        for step in ([0] if rest else [0, 8]):
            mix.add(at(step), kick(), .199 if step == 0 else .148)
        if bar % 4 == 2:
            mix.add(at(11), kick(), .083)
        for step in ([4] if rest else [4, 12]):
            mix.add(at(step) + .009, snap(), .077, .27)
            mix.add(at(step) + .014, mallet(69, "key"), .047, -.19)
        for step in [2, 5, 6, 10, 13, 14]:
            if rest and step > 6:
                continue
            mix.add(at(step), noise(.139,3940,9050,.032,.009),
                    .009 if step % 2 else .018, -.42)
    mix.save("music", .43)


def bop(midi, strength=1.0, length=.098):
    """Pop from a soft rubber key. The pitch rises as the key springs back."""
    f = hz(midi)
    t = times(length)
    phase = TAU * f * (t - .0075 * strength * (1 - np.exp(-81 * t)))
    return (np.sin(phase) + .19 * np.sin(2 * phase + .87)) * envelope(t,.024,.0014)


def actions():
    # Soft rubber button and a spring under it.
    m = Mix(.13)
    m.add(0, bop(72), .76)
    m.add(.002, mallet(83,"key",.65), .215)
    m.add(.005, sweep(214,106,.117,.026,.0014,.88), .44)
    m.save("tap", .365)

    # Miniature wind-up motor. A toothed wheel accelerates, then coasts.
    m = Mix(.37)
    t = times(.352)
    frequency = 135 + 227 * np.sin(np.pi * (t / .424)) + 3 * np.sin(102 * t)
    phase = TAU * np.cumsum(frequency) / RATE
    wheel = (.73 + .27 * np.sin(phase / 12))
    motor = np.sin(phase + .56 * np.sin(2 * phase)) + .176 * np.sin(phase * 2.03)
    m.add(0, motor * wheel * envelope(t,.109,.106), .553)
    m.add(0, noise(.35,655,3080,.105,.138), .33)
    for i, start in enumerate([.046,.088,.123,.153,.180,.206,.235,.271]):
        m.add(start, mallet(76+i,"key",.36), .024 - .001*i)
    m.save("drive", .134)

    # Cushion compression, then a higher rubber rebound.
    m = Mix(.25)
    m.add(0, sweep(258,111,.185,.043,.002,.79), .8)
    m.add(.002, noise(.134,710,2520,.031,.006), .11)
    m.add(.034, bop(65,1.22), .44)
    m.add(.092, bop(72,.78,.074), .157)
    m.save("park", .39)

    # Double squeeze of a tiny toy horn.
    m = Mix(.35)
    for start, midi in [(0,65),(.136,60)]:
        t = times(.186)
        phase = TAU * hz(midi) * (t - .0016 * (1 - np.exp(-99*t)) - t*t*.27)
        horn = np.sin(phase + .73 * np.sin(phase)) + .28 * np.sin(phase * 1.012)
        m.add(start, horn * envelope(t,.066,.012), .624)
        m.add(start, sweep(270,142,.128,.028,.002,.45), .35)
    m.save("block", .43)

    m = Mix(.92)
    # C-F-C stays open even at the fourth consecutive combo (+7 semitones).
    for i, pitch in enumerate([72,77,84]):
        pos = .085*i
        m.add(pos, bop(pitch, 1.18), .86)
        m.add(pos, mallet(pitch, length=.261), .49)
        m.add(pos, sweep(246+i*29,130+i*12,.129,.024,.0017,.84), .56)
        m.add(pos+.001, noise(.063,1760,5490,.014,.001), .073)
    m.add(.17, sweep(182,81,.295,.064,.0014,.47), .686)
    m.add(.19, noise(.443,3180,7300,.076,.033), .069)
    # A high arpeggio carries a small trail of stars out past the last impact.
    for pos, pitch, gain in [(.205,77,.21),(.274,84,.166),(.331,89,.113),(.377,96,.072)]:
        m.add(pos, mallet(pitch,"musicbox",.55), gain)
    m.save("match", .647)

    m = Mix(1.96)
    # Answer the music-box theme with a bouncing F6 cadence.
    for pos, pitch in [(0,65),(.115,69),(.221,72),(.371,77),(.565,74),(.67,76),(.82,77)]:
        m.add(pos, mallet(pitch, length=1.18), .41)
        m.add(pos+.006, mallet(pitch+12, "musicbox",.69), .123)
        m.add(pos+.008, pizz(pitch-12,.46), .262)
    for pos, pitch in [(0,34),(.37,36),(.82,41)]:
        m.add(pos, bass(pitch,.56), .387)
        m.add(pos, kick(), .403)
    for i, pitch in enumerate([53,57,60,65,69,74]):
        m.add(.828+i*.016, keys(pitch,.55), .087)
    for i, pitch in enumerate([65,69,72,74,77,81,84,89,93]):
        m.add(.871 + i*.055, mallet(pitch, "musicbox",.69), .195 - .013*i)
    m.add(.801, noise(.81,3420,7250,.138,.038), .088)
    m.save("win", .639)

    m = Mix(1.41)
    # A soft descent to the relative minor without a harsh buzzer.
    for pos, pitch in [(0,74),(.16,72),(.33,69),(.49,65),(.707,62)]:
        m.add(pos, mallet(pitch), .49)
        m.add(pos+.005, pizz(pitch-12,.35), .322)
    m.add(.71, bass(38,.46), .371)
    m.add(.72, sweep(307,227,.649,.245,.029,.24), .172)
    m.save("lose", .42)

    m = Mix(.43)
    m.add(0, noise(.213,1350,5980,.069,.019)[::-1], .106)
    m.add(.005, mallet(77,"musicbox",.103)[::-1], .146)
    m.add(.025, sweep(1065,286,.239,.112,.073,.32), .53)
    m.add(.217, bop(67,1.23), .349)
    m.add(.218, mallet(72,length=.32), .253)
    m.save("undo", .438)

    m = Mix(.73)
    for start, pitch in [(0,77),(.118,84),(.198,89)]:
        m.add(start, mallet(pitch,"musicbox",.58), .329)
        m.add(start, bop(pitch-12), .223)
    m.add(.198, noise(.416,3180,7970,.109,.031), .029)
    m.save("hint", .405)

    m = Mix(.113)
    m.add(0, mallet(81,"key",.69), .454)
    m.add(.005, sweep(444,236,.096,.023,.0016,.48), .64)
    m.add(.02, noise(.059,2050,5920,.009), .079)
    m.save("click", .37)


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
    # Guard the musical/visual timing contract. Each of the three onsets
    # must have at least twice the RMS of the preceding 10 ms.
    match = clips["match"][:, 0]
    width = round(.01 * RATE)
    for ms in (0, 85, 170):
        frame = round(ms * RATE / 1000)
        before = np.linalg.norm(match[max(0, frame - width):frame])
        after = np.linalg.norm(match[frame:frame + width])
        assert after > 2 * before, f"Missing attack at {ms} ms"
    print("Match accents verified at 0, 85 and 170 ms.")
    check_headroom(clips)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Verify the committed mix without writing")
    if not parser.parse_args().check:
        OUT.mkdir(parents=True, exist_ok=True)
        theme()
        actions()
    check()
