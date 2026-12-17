"""Ferry Pop • Đèn trên sông. Render with Python 3 and NumPy. No samples or sound fonts."""

import argparse
import math
import wave
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[2] / "Assets" / "Resources" / "Audio"
RATE = 32_000
TAU = 2 * np.pi
BEAT = .6  # One dotted quarter at 100 bpm. A bar contains four beats, twelve pulses.
PULSE = BEAT / 3
RNG = np.random.default_rng(6845)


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
            # Stereo impulse model of a wooden pavilion. Convolution wraps to
            # preserve the tail of the last bar under the first bar.
            ir_rng = np.random.default_rng(8233)
            t = times(2)
            impulse = np.zeros(len(x))
            for channel in range(2):
                reflected = ir_rng.standard_normal(len(t)) * np.exp(-t / .305)
                reflected[:round(.03 * RATE)] = 0
                reflected = np.convolve(reflected, [.25, .50, .25], "same")
                reflected -= np.convolve(reflected, np.ones(80)/80, "same")
                impulse[:len(t)] = reflected / np.linalg.norm(reflected)
                wet = np.fft.irfft(np.fft.rfft(dry[:,channel]) * np.fft.rfft(impulse))
                x[:,channel] += wet * .215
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


def strike(midi, kind="bamboo", length=1):
    """Damped modal resonances. Tube, brass bell, or a hollow carved wood block."""
    modes, seconds, decay, attack = {
        "bamboo": ([(1, 1, 1), (1.992, .16, .37), (3.86, .23, .16), (8.44, .07, .08)],
                   .98, .205, .0018),
        "bell": ([(1, .9, 1), (1.004, .16, .46), (2.014, .29, .51), (2.802, .067, .26),
                  (4.213, .10, .14)], 1.7, .343, .002),
        "wood": ([(1, 1, 1), (1.47, .41, .77), (2.24, .59, .42), (3.74, .26, .30),
                  (5.63, .14, .24)], .215, .038, .00062),
    }[kind]
    t = times(seconds * length)
    f = hz(midi)
    phase = TAU * f * (t + .00014 * (1 - np.exp(-t * 103)))
    x = np.zeros_like(t)
    for ratio, level, release in modes:
        if ratio * f < RATE * .44:
            x += level * envelope(t, decay * length * release, attack) * np.sin(phase * ratio)
    return x


def tranh(midi, gate, bend=0., soft=False):
    """Steel strings across a hollow body. Press the string behind the bridge to bend it."""
    f = hz(midi + RNG.uniform(-.024, .024))
    t = times(gate + .25)
    pressure = np.sin(np.pi * np.clip((t / gate - .20) / .72, 0, 1)) ** 2
    ring = .061 * np.sin(TAU * t * RNG.uniform(4.7, 5.7)) * (1 - np.exp(-t / .225))
    cents = 100 * (pressure * bend + ring + .20 * np.exp(-t * 110))
    phase = TAU * f * np.cumsum(2 ** (cents / 1200)) / RATE
    position = RNG.uniform(.22, .26) if soft else RNG.uniform(.103, .165)
    x = np.zeros_like(t)
    for n in range(1, 17):
        ratio = n * np.sqrt(1 + .000133 * n * n)
        freq = ratio * f
        if freq > 7800:
            break
        # The plucking position suppresses harmonics with a node at the pick.
        level = np.sin(n * np.pi * position) / np.sin(np.pi * position)
        level /= n ** (1.65 if soft else 1.30)
        level *= .68 + .40 * np.exp(-((freq - 520) / 240) ** 2)
        level *= 1 + .29 * np.exp(-((freq - 2600) / 795) ** 2)
        decay = (.60 if soft else .69) / n ** 1.02
        x += level * np.sin(phase * ratio + .17 * np.sqrt(n)) * envelope(t, decay, .00151)
        # String stiffness produces a short bright transient that settles into
        # a mellow fundamental. Two polarizations have slightly different rates.
        x += .147 * level * np.sin(phase * ratio * 1.003 + .4) * envelope(t, decay * 1.65, .006)
    # Ringing string and short pick scrape over the soundboard resonance.
    x += .27 * np.sin(phase * .9974 + .52) * envelope(t, .56, .049)
    x += (.21 * np.sin(TAU * 309 * t) + .11 * np.sin(TAU * 464 * t)) * envelope(t, .023)
    x += .142 * noise_for(x, .081, 1630, 6760, .008)
    x += .059 * noise_for(x, .19, 700, 3300, .026, .0023)
    return x * np.exp(-np.maximum(t - gate, 0) / .049)


def flute(midi, gate, scoop=.34, drop=.08):
    """Bamboo flute. Vibrato opens towards the second half of a held note."""
    t = times(gate + .119)
    vibrato = np.sin(TAU * t * RNG.uniform(4.6, 5.4)) * np.clip((t - .097) * 3.8, 0, 1)
    bend = -scoop * np.exp(-t / .029) - drop * np.clip((t / gate - .65) / .44, 0, 1)
    phase = TAU * hz(midi) * np.cumsum(2 ** ((.105 * vibrato + bend) / 12)) / RATE
    tone = (np.sin(phase) + .112 * np.sin(phase * 2 + .48) + .071 * np.sin(phase * 3 + 1.83)
            + .023 * np.sin(phase * 4) + .012 * np.sin(phase * 5 + .49))
    # Small airy chiff followed by continuous quiet breath in the tube.
    air = noise(gate + .119, 1240, 6750, 2.6, .006) * (.79 + .39*np.sin(phase))
    shape = (1 - np.exp(-t / .028)) * (.74 + .26 * np.exp(-t / .37)) * (1 + .08 * vibrato)
    release = np.cos(.5 * np.pi * np.clip((t - gate) / .116, 0, 1)) ** 2
    return release * (tone * shape + air * (.079 + .16 * np.exp(-t / .034)))


def bass(midi, gate):
    t = times(gate + .13)
    phase = TAU * hz(midi) * (t + .00044 * (1 - np.exp(-47 * t)))
    body = (np.sin(phase) + .49 * np.sin(2 * phase + .52) * np.exp(-t * 2.1)
            + .30 * np.sin(3 * phase) * np.exp(-t * 5.7)
            + .16 * np.sin(5 * phase + .76) * np.exp(-t * 8.1))
    body = body * envelope(t, .51, .009)
    body += noise_for(t, .12, 135, 930, .019) * .083
    return body * np.exp(-np.maximum(t - gate, 0) / .024)


def drum(midi):
    """Small skin drum played with fingers."""
    f = hz(midi)
    return (sweep(f*1.39, f, .31, .068, .0019, .53)
            + .123 * noise(.31, 740, 3750, .016)
            + .22 * sweep(f*2.49, f*1.92, .31, .054, .002, .3))


def shimmer(midi):
    """Quiet sustained strings behind the plucked notes."""
    t = times(3.34)
    phase = TAU * hz(midi) * t
    level = np.sin(np.pi / 2 * np.minimum(1., t / .47)) ** 2
    level *= np.cos(np.clip((t - 2.10) / 1.2, 0, 1) * np.pi/2) ** 2
    return (.84 * np.sin(phase) + .61 * np.sin(phase * 1.003 + .76)
            + .31 * np.sin(phase * 1.997) + .15 * np.sin(phase * 3.002)) * level


def theme():
    """Đèn trên sông. D major pentatonic melody, 16 bars in a rolling 12/8."""
    mix = Mix(64 * BEAT, loop=True)
    # A low string, a second bass note, and four arpeggio tones per harmony.
    chords = {
        "D6":  (38, 45, [50, 57, 62, 71]),
        "F#m": (42, 37, [54, 57, 61, 69]),
        "G9":  (43, 38, [55, 59, 62, 69]),
        "A4":  (45, 40, [52, 57, 62, 71]),
        "Bm":  (35, 42, [54, 59, 62, 69]),
        "D/A": (45, 40, [54, 57, 62, 66]),
        "Em":  (40, 47, [52, 59, 62, 67]),
        "D/F": (42, 45, [54, 57, 62, 69]),
    }
    # Each part is a list of (pulse, MIDI pitch, length in pulses).
    # The first phrase is passed from the zither to the flute, then ornaments
    # and bamboo percussion answer it above a different bass.
    chart = [
        ("D6", "tranh", [(0,74,3.4), (4,76,1), (5,78,2.8), (8,76,1), (9,74,2.7)]),
        ("F#m","tranh", [(1,69,3.8), (5,66,1), (6,69,4.6)]),
        ("G9", "flute", [(0,71,2.7), (3,74,1.8), (5,76,3.6), (9,74,2.5)]),
        ("A4", "flute", [(0,71,1.5), (2,69,4.8)]),
        ("D6", "flute", [(0,74,3.4), (4,76,.8), (5,78,2.7), (8,76,.8), (9,74,2.7)]),
        ("D/F","tranh", [(1,69,1), (2,71,1), (3,74,2.3), (6,78,3), (10,76,1.8)]),
        ("G9", "tranh", [(0,74,1.8), (2,71,3.7), (6,69,2), (8,66,1), (9,64,3.1)]),
        ("A4", "flute", [(0,69,4.7), (5,71,.85), (6,74,3.2)]),
        ("Bm", "mallet",[(0,66,2.4), (3,69,2), (5,71,2), (8,69,1), (9,66,2.8)]),
        ("G9", "tranh", [(0,62,3.6), (4,64,1), (5,69,2.1), (8,71,3.4)]),
        ("D/A","mallet",[(0,74,2), (2,76,1), (3,78,2.5), (6,74,2), (8,69,1), (9,66,3)]),
        ("A4", "flute", [(0,64,2.6), (3,69,4.9), (9,71,2)]),
        ("G9", "flute", [(0,74,3.5), (4,76,.9), (5,74,2.65), (8,71,.8), (9,69,2.6)]),
        ("D/F","tranh", [(0,66,2.5), (3,69,1.8), (5,74,3.2), (9,78,2), (11,76,1)]),
        ("Em", "flute", [(0,76,2.7), (3,74,1.7), (5,71,4.7)]),
        ("A4", "tranh", [(0,69,2.4), (3,64,1.5), (5,69,4.5)]),
    ]
    assert len(chart) == 16
    for bar, (chord, instrument, phrase) in enumerate(chart):
        root, fifth, arpeggio = chords[chord]

        def at(pulse):
            return (bar * 12 + pulse) * PULSE

        for i, pitch in enumerate(arpeggio):
            mix.add(at(0), shimmer(pitch), .021, -.62 + i * .39)

        # Leave space for the melody as it changes hands at the ends of bars.
        for position, pitch, gate, gain in [(0,root,.91,.226), (6,fifth,.67,.18)]:
            mix.add(at(position) + .014, bass(pitch, gate), gain)
        if bar % 4 in (0, 2):
            mix.add(at(10), bass(root + 12, .245), .111)

        pattern = ([(0,0), (2,1), (3,2), (5,3), (6,1), (8,2), (9,3), (11,2)]
                   if bar % 2 == 0 else [(0,0), (2,1), (3,3), (5,2), (6,1), (9,2), (10,1)])
        for position, index in pattern:
            if bar in (3, 7, 11, 15) and position >= 9:
                continue
            gain = (.110 if position % 3 == 0 else .084) * RNG.uniform(.84, 1.)
            delay = RNG.uniform(.004, .018)
            mix.add(at(position) + delay, tranh(arpeggio[index], .68, soft=True),
                    gain, -.54 + index * .075)

        for i, (pos, pitch, duration) in enumerate(phrase):
            gate = duration * PULSE
            when = at(pos) + RNG.uniform(.001, .012)
            gain = (.154 if i == 0 else .143) * RNG.uniform(.95, 1.05)
            if instrument == "tranh":
                bend = .21 if duration > 3 else 0
                if pitch == 69 and duration > 3:
                    bend = .46
                line = tranh(pitch, gate, bend)
            elif instrument == "flute":
                line = flute(pitch, gate, 1.21 if i == 0 else .18, .31 if duration > 3 else .07)
                gain *= .85
            else:
                line = strike(pitch, "bamboo", 1.07)
                mix.add(when + .006, strike(pitch + 12, "bell", .70), .028, -.26)
                gain *= 1.14
            mix.add(when, line, gain, .19)
            mix.add(when + PULSE * 1.5, line, gain * .106, -.35)
            if i == 0 and bar in (0, 4, 12):
                mix.add(when + .009, strike(pitch + 12, "bell", .84), .037, .51)

        # A quiet reply in the gaps, letting the last pickup cross the seam.
        if bar in (3, 7, 11, 15):
            notes = {3:[64,69,71], 7:[74,71,69], 11:[69,71,74], 15:[64,66,69,71]}[bar]
            for i, pitch in enumerate(notes):
                mix.add(at(10 + (i - len(notes) + 3) * .5), tranh(pitch,.52), .098, .44)
        if bar in (1, 9, 14):
            for i, pitch in enumerate([69,71,74]):
                mix.add(at(9 + i), strike(pitch, "bamboo", .81), .083 - i * .012, .43)

        # Half-bar pulse, offbeat seed rattle and a syncopated hollow wood tap.
        for pos, weight in [(0, .168), (6, .119)]:
            mix.add(at(pos), drum(37), weight)
        if bar not in (7, 15):
            for pulse in (3, 9):
                mix.add(at(pulse) + .012, strike(70, "wood", 1.19), .046, .27)
                mix.add(at(pulse) + .018, drum(57), .053, .21)
            if bar % 2:
                mix.add(at(8), strike(76, "wood"), .034, .23)
        for i in (2, 5, 8, 11):
            if bar % 4 == 3 and i >= 8:
                break
            gain = .015 if i % 6 == 2 else .011
            mix.add(at(i) + RNG.uniform(-.004, .009), noise(.18, 3760, 8750, .048, .011),
                    gain, -.39)
        if bar in (3, 7, 11, 15):
            for pos, pitch, weight in [(6.04, 57, .062), (7.4, 54, .047), (8.6, 48, .092)]:
                mix.add(at(pos), drum(pitch), weight, .22)
    mix.save("music", .433)


def actions():
    """Actions share the zither, lacquered wood, water and suspended brass palette."""
    # A short hollow tap, as if selecting a painted wooden car.
    m = Mix(.13)
    m.add(0, strike(75, "wood", .56), .36)
    m.add(.002, sweep(401, 224, .10, .024, .001, .48), .47)
    m.add(.004, noise(.05, 1210, 6420, .008), .092)
    m.add(.009, strike(81, "bamboo", .16), .16)
    m.save("tap", .38)

    m = Mix(.37)
    # A miniature engine rises under the sound of tyres on planks.
    t = times(.36)
    f = 126 + 168*np.sin(6.24*t)**1.2 + 1.4*np.sin(81*t)
    phase = TAU * np.cumsum(f) / RATE
    motor = (np.sin(phase) + .28*np.sin(2*phase + .61)
             + .14*np.sin(3*phase) + .04*np.sin(5*phase + .12))
    m.add(0, motor * envelope(t, .105, .096) * (.91 + .09 * np.sin(phase / 2)), .42)
    m.add(0, noise(.34, 445, 2220, .088, .117), .56)
    m.add(.055, noise(.29, 1400, 4620, .08, .123), .46)
    for i, pos in enumerate((.052, .129, .191, .236)):
        m.add(pos, strike(58 + i, "wood", .41), .031)
    m.save("drive", .16)

    m = Mix(.25)
    # Hull contact, a wooden knock and a rising water drop.
    m.add(0, sweep(241, 125, .20, .042, .0015, 1.25), .67)
    m.add(.009, strike(62, "wood", .96), .36)
    m.add(.026, noise(.13, 926, 4880, .033, .006), .059)
    m.add(.042, sweep(316, 506, .146, .028, .0012, .49), .36)
    m.add(.066, strike(69, "bamboo", .175), .16)
    m.save("park", .40)

    m = Mix(.35)
    # Vintage two-note horn and a soft impact.
    for start, pitch in [(0, 62), (.127, 57)]:
        f = hz(pitch)
        t = times(.179)
        phase = TAU*f*(t + .00047*(1 - np.exp(-115*t)) - .172*t**2)
        reed = (np.sin(phase) + .59*np.sin(2*phase) + .24*np.sin(3*phase + .27)
                + .31*np.sin(phase * 1.012 + .47))
        m.add(start, reed * envelope(t, .053, .011), .55)
        m.add(start, strike(pitch, "wood", .64), .129)
    m.save("block", .455)

    m = Mix(.92)
    # A fifth and an octave, with separate attacks aligned to Yard.Sail.
    for i, pitch in enumerate([69, 74, 81]):
        pos = i * .085
        f = hz(pitch)
        m.add(pos, strike(pitch, "bamboo", .465), .51)
        m.add(pos, sweep(f*.42, f, .106, .032, .0011, .76), .57)
        m.add(pos, sweep(255 + 29*i, 121 + 20*i, .182, .031, .0015, .89), .40)
        m.add(pos+.002, noise(.069, 2250, 6880, .013), .077)
    m.add(.17, sweep(176, 74, .34, .091), .64)
    m.add(.187, noise(.49, 2460, 8460, .122, .023), .076)
    m.add(.204, tranh(74, .39, .14), .150)
    for pos, pitch, gain in [(.215, 86, .26), (.287, 93, .125), (.360, 98, .068)]:
        m.add(pos, strike(pitch, "bell", .54), gain)
    m.save("match", .65)

    m = Mix(1.96)
    # The opening call rises above a quick glissando, then resolves to D.
    for pos, pitch in [(0,69), (.096,71), (.183,74), (.27,76), (.381,78), (.535,81), (.789,86)]:
        m.add(pos, tranh(pitch, .52), .38)
        m.add(pos + .003, strike(pitch, "bamboo", 1.05), .24)
    for pos, pitch in [(0,43), (.381,45), (.789,38)]:
        m.add(pos, bass(pitch, .54), .43)
        m.add(pos, drum(42), .39)
    m.add(.2, flute(69,.25), .16)
    m.add(.53, flute(71,.19), .17)
    m.add(.784, flute(74,.688,.31), .22)
    for i, pitch in enumerate([50,57,62,66,71,74]):
        m.add(.79 + i*.016, tranh(pitch, .81), .165)
    for i, pitch in enumerate([66,69,71,74,76,78,81,86,90,93]):
        m.add(.864 + i*.049, strike(pitch, "bell", .62), .199 - i*.012)
    m.add(.745, noise(.92, 2610, 8310, .188, .034), .081)
    m.save("win", .67)

    m = Mix(1.41)
    # A descending answer in B minor. The flute lets its last note fall away.
    for pos, pitch in [(0,74), (.157,71), (.3,69), (.49,66), (.686,59)]:
        m.add(pos, strike(pitch, "bamboo"), .46)
        m.add(pos + .013, tranh(pitch - 12,.32, soft=True), .272)
    m.add(.69, bass(35,.46), .285)
    m.add(.7, flute(62,.492, .61, .79), .21)
    m.save("lose", .437)

    m = Mix(.43)
    m.add(0, noise(.19, 610, 4470, .067, .028)[::-1], .104)
    m.add(.008, strike(76, "bamboo", .195)[::-1], .25)
    m.add(.02, sweep(962, 360, .189, .12, .067, .32), .38)
    m.add(.156, strike(69, "wood", .86), .31)
    m.add(.158, strike(74, "bamboo", .268), .39)
    m.save("undo", .485)

    m = Mix(.73)
    # Tiny chimes hung on a lantern.
    for start, pitch in [(0, 78), (.074, 81), (.176, 86)]:
        m.add(start, strike(pitch, "bell", .43), .355)
        m.add(start + .002, strike(pitch - 12, "bamboo", .46), .224)
    m.add(.15, noise(.40, 3900, 8280, .089, .034), .029)
    m.save("hint", .422)

    m = Mix(.113)
    m.add(0, strike(79, "wood", .48), .35)
    m.add(.004, sweep(335, 169, .094, .022, .001, .42), .28)
    m.add(.009, noise(.078, 1340, 4660, .011), .098)
    m.save("click", .39)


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
