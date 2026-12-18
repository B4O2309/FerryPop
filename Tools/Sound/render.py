"""Ferry Pop • Chạm mây. Original score and Kenney CC0 layers. See Docs/Audio.md."""

import argparse
import hashlib
import io
import math
import wave
from pathlib import Path

import numpy as np

from samples import Samples

OUT = Path(__file__).resolve().parents[2] / "Assets" / "Resources" / "Audio"
RATE = 32_000
TAU = 2 * np.pi
BEAT = .6  # 100 bpm in 4/4.
SEED = 11278
RNG = np.random.default_rng(SEED)
THEME_SHA256 = "534830f7f79ef7803c965fc27d4794432398d3da5a9db89ce8f7db334979ca0d"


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
        if not self.loop:
            # Soft saturation adds a small DC bias. Remove it within the sound
            # envelope, so the first and last PCM samples still meet silence.
            power = np.pad(x[:, 0]**2, 640)
            energy = np.cumsum(power)
            weight = energy[1280:] - energy[:-1280]
            weight *= np.minimum(1, np.minimum(np.arange(len(x)), np.arange(len(x))[::-1]) / 320)
            x[:, 0] -= x.sum() * weight / weight.sum()
        pcm = np.rint(32767 * peak * x / np.max(np.abs(x))).astype("<i2")
        if self.loop:
            # Cut both channels at a gentle point in the existing circular signal.
            # Shift by <2 ms. No added samples, fades, or time stretching.
            edges = np.abs(np.diff(pcm[-65:].astype(np.int32), axis=0)).max(axis=1)
            pcm = np.roll(pcm, len(edges) - int(np.argmin(edges)), axis=0)
        buffer = io.BytesIO()
        with wave.open(buffer, "wb") as file:
            file.setparams((pcm.shape[1], 2, RATE, 0, "NONE", "not compressed"))
            file.writeframes(pcm.tobytes())
        data = buffer.getvalue()
        if name == "music" and hashlib.sha256(data).hexdigest() != THEME_SHA256:
            raise ValueError("Render differs from the original Chạm mây. Kept music.wav unchanged.")
        (OUT / f"{name}.wav").write_bytes(data)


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
    global RNG
    RNG = np.random.default_rng(SEED)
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
    """Cảng Mây. Tuned toy, wood, wind and glass layers, rendered entirely offline."""
    global RNG
    RNG = np.random.default_rng(SEED)
    s = Samples(RATE)
    # Short bubble on input, lower landing on arrival. Leave the upper octave
    # to the three-note match so that rapid taps never sound like free matches.
    m = Mix(.13)
    m.add(0, s("drop_002", .87, length=.091), .64)
    m.add(0, s("impactWood_light_000", .96, length=.098), .44)
    m.add(.004, s("click1", 1.12, start=.002, length=.047), .24)
    m.add(.002, bop(72), .33)
    m.save("tap", .338)

    # A wind-up car. Variable-rate engine under a filtered air stream, with
    # wheel ticks spaced more tightly during acceleration and wider on braking.
    m = Mix(.37)
    t = times(.37)
    turn = np.sin(np.pi * t / .37)
    engine = s("spaceEngineSmall_002", lambda u: 1.02 + .74*np.sin(np.pi*u/.37),
               start=.65, length=.37, attack=.024, release=.062, low=85, high=2200)
    m.add(0, engine * turn**.67, .82)
    air = s("thrusterFire_000", 1.14, start=.28, length=.37, low=520, high=4100)
    m.add(0, air * turn**1.4, .44)
    for i, onset in enumerate([.013,.073,.115,.147,.178,.209,.248,.296]):
        m.add(onset, s("footstep_carpet_003", 1.48+.34*np.sin(i*.45), length=.047), .102)
    m.save("drive", .112)

    m = Mix(.25)
    m.add(0, s("impactSoft_medium_000", 1.32), .84)
    m.add(.001, s("impactWood_light_000", hz(60)/353), .48)
    m.add(.005, sweep(240,108,.125,.031,.0015,.72), .31)
    m.add(.045, s("bong_001", hz(65)/232, length=.11), .43)
    m.add(.091, s("drop_003", hz(72)/733, length=.113), .215)
    m.save("park", .389)

    # Two short horn squeezes answer the blocked-car shake.
    m = Mix(.35)
    for start, midi in [(0,65),(.136,60)]:
        t = times(.186)
        phase = TAU * hz(midi) * (t - .0016 * (1 - np.exp(-99*t)) - t*t*.22)
        horn = np.sin(phase + .73 * np.sin(phase)) + .28 * np.sin(phase * 1.012)
        m.add(start, s("select_002", hz(midi)/601, high=3600), .41)
        m.add(start, s("bong_001", hz(midi)/232, length=.112), .44)
        m.add(start, horn * envelope(t,.048,.009), .557)
    m.save("block", .366)

    # Keep C-F-C and the original ascending music-box response. Three layers
    # start together at each VFX anchor. The Unity voice shifts the entire clip.
    m = Mix(.92)
    for i, pitch in enumerate([72,77,84]):
        pos = .085*i
        m.add(pos, s("drop_003", hz(pitch)/733, length=.078, release=.027), .55)
        m.add(pos, s("impactGlass_light_000", hz(pitch+12)/1080,
                     length=.075, release=.025, high=3800), .245)
        m.add(pos, bop(pitch, 1.18), .72)
        m.add(pos, mallet(pitch, length=.261), .49)
        m.add(pos, sweep(246+i*29,130+i*12,.129,.024,.0017,.84), .54)
    m.add(.17, s("impactSoft_medium_000", .90), .59)
    m.add(.17, sweep(182,81,.295,.064,.0014,.47), .46)
    for pos, pitch, gain in [(.205,77,.21),(.274,84,.166),(.331,89,.113),(.377,96,.072)]:
        m.add(pos, mallet(pitch,"musicbox",.55), gain)
        m.add(pos, s("glass_001", hz(pitch+12)/1916), gain*.43)
    m.save("match", .557)

    # Airship lift, three star reveals, then the F6 answer to the theme.
    m = Mix(1.96)
    t = times(1.35)
    rotor = s("engineCircular_000", lambda u: .62 + .91*u, start=.72, length=1.35,
              low=82, high=1650, attack=.085, release=.28)
    m.add(0, rotor * np.sin(np.pi*t/1.35), .23)
    m.add(.04, s("thrusterFire_000", .89, start=1.73, length=1.30,
                 low=610, high=4500, attack=.35, release=.62), .26)
    for pos, pitch in [(.09,81),(.21,84),(.33,89)]:
        m.add(pos, s("glass_001", hz(pitch+12)/1916), .274)
        m.add(pos, s("drop_003", hz(pitch)/733), .25)
    for pos, pitch in [(0,65),(.09,69),(.21,72),(.33,77),(.565,74),(.67,76),(.82,77)]:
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
    m.save("win", .525)

    m = Mix(1.41)
    for pos, pitch in [(0,74),(.16,72),(.33,69),(.49,65),(.707,62)]:
        m.add(pos, mallet(pitch), .46)
        m.add(pos+.005, pizz(pitch-12,.35), .322)
        m.add(pos, s("pluck_001", hz(pitch)/1319, high=3900), .36)
    m.add(.707, s("bong_001", hz(50)/232), .39)
    m.add(.71, bass(38,.46), .371)
    m.save("lose", .395)

    # Pull a chime back into the original cell and release a gentle spring.
    m = Mix(.43)
    m.add(0, s("glass_001", .65, length=.208, reverse=True, attack=.071), .33)
    m.add(0, s("thrusterFire_000", 1.3, start=.61, length=.214, reverse=True,
               low=720, high=3800, attack=.134), .31)
    m.add(.005, mallet(77,"musicbox",.103)[::-1], .122)
    m.add(.021, sweep(912,309,.218,.09,.056,.24), .48)
    m.add(.198, s("drop_002", hz(72)/798), .46)
    m.add(.211, s("impactWood_light_000", .94), .34)
    m.save("undo", .376)

    m = Mix(.73)
    for start, pitch in [(0,77),(.118,84),(.198,89)]:
        m.add(start, s("glass_001", hz(pitch+12)/1916), .229)
        m.add(start, s("pluck_001", hz(pitch)/1319, high=4800), .152)
        m.add(start, mallet(pitch,"musicbox",.58), .29)
        m.add(start, bop(pitch-12), .146)
    m.save("hint", .383)

    m = Mix(.113)
    m.add(0, s("click1", 1.14, start=.002, length=.062), .64)
    m.add(.008, s("rollover5", .91, start=.001, length=.093), .49)
    m.add(.006, s("impactWood_light_000", 1.45, length=.084), .32)
    m.save("click", .311)

    # Lower the spare deck on a soft descending fifth. The landing has
    # its own park cue at 320 ms, so leave the final frames quiet.
    m = Mix(.32)
    t = times(.32)
    arc = np.sin(np.pi*t/.32)
    phase = TAU * np.cumsum(hz(72) * 2**(-7*t/(12*.32))) / RATE
    m.add(0, s("drop_002", hz(72)/798, length=.11), .37)
    m.add(0, (np.sin(phase) + .18*np.sin(2*phase)) * arc**1.4, .17)
    m.add(0, s("thrusterFire_000", .92, start=.89, length=.32,
               low=440, high=3600) * arc, .33)
    m.save("stow", .279)

    # Two crossing gusts and a glint on each passing roof.
    m = Mix(.64)
    for pos, offset, reverse in [(0, .32, False), (.22, 1.76, True)]:
        air = s("thrusterFire_000", lambda u: .84+1.2*np.sin(np.pi*u/.42),
                start=offset, length=.42, low=340, high=5100, reverse=reverse)
        m.add(pos, air * np.sin(np.pi*times(.42)/.42)**1.7, .67)
    for pos, note in [(0,65),(.102,69),(.181,72),(.242,77),(.311,81),(.386,77),(.46,72),(.538,69)]:
        m.add(pos, s("glass_001", hz(note+12)/1916, length=.16, release=.06), .16)
        m.add(pos, s("rollover5", hz(note)/540, length=.078), .13)
        m.add(pos, mallet(note, "musicbox", .18), .131)
    m.save("shuffle", .316)

    # Accelerating magnetic pulse resolves into the separate match at 570 ms.
    m = Mix(.57)
    t = times(.57)
    u = t/.57
    pulse = .69+.31*np.sin(TAU*(4*t+14*t*t))
    lift = np.sin(np.pi*u**2)**.55 * pulse
    phase = TAU * np.cumsum(hz(53) * 2**(2*u*u)) / RATE
    m.add(0, np.sin(phase + .58*np.sin(2*phase)) * lift, .21)
    m.add(0, s("engineCircular_000", lambda x: .69+2.5*x, start=1.3, length=.57,
               low=110, high=3300) * lift, .39)
    m.add(0, s("select_002", .82), .26)
    m.add(.30, s("glass_001", .73, length=.26, reverse=True, attack=.15, release=.018), .24)
    m.save("magnet", .305)


def rewards():
    """Original gift sounds. Separate seed keeps the score and car cues unchanged."""
    global RNG
    RNG = np.random.default_rng(6401)
    # The box latch springs open on the F6 chord of the victory cue. A puff
    # of filtered air and a bright reply shadow its arpeggio an octave up.
    m = Mix(.70)
    m.add(0, sweep(318,110,.184,.026,.002,.56), .27)
    m.add(0, bop(65,1.12), .22)
    m.add(.002, mallet(72,"key"), .19)
    m.add(.003, noise(.21,930,5200,.054,.022), .039)
    for i, note in enumerate((77,81,84,86,89)):
        onset = .055 * (i+1)
        m.add(onset, mallet(note-12, length=.25), .22-.024*i)
        m.add(onset, mallet(note,"musicbox",.33), .174-.013*i)
    m.add(.275, pizz(65,.11), .104)
    m.add(.349, mallet(84,"musicbox",.19), .045)
    m.save("reveal", .244)

    # Each icon lands separately. Keep the contact short enough for four
    # staggered rewards, with a high glint above a muted marimba fifth.
    m = Mix(.22)
    m.add(0, mallet(77, length=.135), .56)
    m.add(.002, mallet(84,"musicbox",.101), .25)
    m.add(.004, bop(65,.72,.077), .29)
    m.add(.039, mallet(89,"musicbox",.11), .175)
    m.save("collect", .235)


def check_headroom(clips):
    """Test the volume contract, then stress the pitched combo at faster tap rates."""
    bed = clips["music"]
    offsets = range(0, len(bed), 3017)
    print(f"Testing {len(offsets)} starting offsets across the music loop.")

    def verify(effects, music):
        # Look for transients that coincide with the bass drum. Skip samples
        # whose worst possible sum is below the peak found at offset zero.
        looped = np.vstack((bed, bed[:len(effects)])) * music
        worst = np.max(np.abs(effects[:,None] + looped[:len(effects)]))
        candidates = np.flatnonzero(np.abs(effects) + np.max(np.abs(looped)) >= worst)
        for i in offsets:
            worst = max(worst, np.max(np.abs(effects[candidates, None] + looped[i+candidates])))
        assert worst < (1 if music == 1 else .95), "Leave headroom for overlapping transients"
        return worst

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
            if name == "drive" or shift:
                rate = .37 / (.208 if stress else .31) if name == "drive" else 2**(shift/12)
                x = np.interp(np.arange(0,len(x),rate), np.arange(len(x)), x)
            pos = round(start * RATE)
            effects[pos:pos + len(x)] += x * master * (motor if name == "drive" else 1)
        worst = verify(effects, music)
        label = "12 taps + pitched combo" if stress else "6 taps + win"
        print(f"{label}, music {music:.2f}, SFX {master:.2f}, drive {motor * master:.3f}: peak {worst:.3f}")

    # A designer can award all four booster types at once. Exercise both
    # fanfares and a fast claim while the prize animation is still playing.
    for cue in ("win", "lose"):
        for master, music in ((1,1), (.78,.38)):
            effects = np.zeros(round(2.5 * RATE))
            events = [(0,cue), (.82,"reveal")] + [(1.18+i*.09,"collect") for i in range(4)]
            for start, name in events:
                pos = round(start * RATE)
                x = clips[name][:,0]
                effects[pos:pos+len(x)] += master * x
            peak = verify(effects, music)
            print(f"{cue} + reveal + 4 landings, music {music:.2f}, SFX {master:.2f}: peak {peak:.3f}")


def check():
    def db(x):
        return 20 * math.log10(x)

    Samples(RATE)  # Check committed sources and licenses even in read-only mode.
    files = list(OUT.glob("*.wav"))
    seconds = {"tap":.13, "drive":.37, "park":.25, "block":.35, "match":.92,
               "win":1.96, "lose":1.41, "undo":.43, "hint":.73, "click":.113,
               "stow":.32, "shuffle":.64, "magnet":.57, "music":64 * BEAT,
               "reveal":.70, "collect":.22}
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
            assert hashlib.sha256(path.read_bytes()).hexdigest() == THEME_SHA256, "The released Chạm mây loop changed"
            assert x.shape[1] == 2
            # Validate the loop seam against the median change in one sample.
            jump = np.max(np.abs(x[-1] - x[0]))
            median = np.median(np.abs(np.diff(x, axis=0)))
            print(f"Loop seam change {jump * 32768:.0f} (median {median * 32768:.0f} PCM units)")
            assert jump <= median
        else:
            assert abs(x.mean()) < 1 / 32768, f"DC offset in {path.stem}"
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
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true", help="Verify the committed mix without writing")
    mode.add_argument("--theme", action="store_true", help="Rebuild only the original 38.4 s loop")
    args = parser.parse_args()
    if not args.check:
        OUT.mkdir(parents=True, exist_ok=True)
        if args.theme:
            theme()
        else:
            actions()
            rewards()
    check()
