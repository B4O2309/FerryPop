"""Small offline sampler for the CC0 sources listed in Kenney/sources.json."""

import hashlib
import json
import wave
from pathlib import Path

import numpy as np


class Samples:
    def __init__(self, rate):
        self.rate = rate
        self.clips = {}
        root = Path(__file__).with_name("Kenney")
        packs = json.loads((root / "sources.json").read_text(encoding="utf-8"))
        for name, pack in packs.items():
            if pack["license"] != "CC0-1.0" or not (root / name / "License.txt").is_file():
                raise ValueError(f"Check license for {name}")
            for file, spec in pack["samples"].items():
                src = root / name / file
                if hashlib.sha256(src.read_bytes()).hexdigest() != spec["wav_sha256"]:
                    raise ValueError(f"Changed sample: {src}")
                with wave.open(str(src), "rb") as w:
                    if (w.getframerate(), w.getsampwidth(), w.getnchannels()) != (rate, 2, 1):
                        raise ValueError(f"Expected mono PCM16 at {rate} Hz: {file}")
                    x = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float)
                x -= x.mean()
                if src.stem in self.clips or not np.any(x):
                    raise ValueError(f"Duplicate or silent sample: {file}")
                self.clips[src.stem] = x / np.max(np.abs(x))

    def __call__(self, key, speed=1., *, start=0., length=None, reverse=False,
                 attack=.00045, release=.012, low=45, high=7200):
        """Resample a cut, with optional speed curve and independent edge fades."""
        x = self.clips[key]
        length = length or len(x) / (self.rate * speed)
        t = np.arange(round(length * self.rate)) / self.rate
        if callable(speed):
            speeds = speed(t)
            offset = np.cumsum(speeds) - speeds
        else:
            offset = t * (self.rate * speed)
        pos = start * self.rate + offset
        part = x[int(pos[0]):int(pos[-1]) + 2].copy()
        # Limit the source bandwidth before shifting a note upward.
        limit = min(high, .45 * self.rate / max(1., np.max(np.diff(pos))))
        f = np.fft.rfftfreq(len(part), 1 / self.rate)
        window = (1 - np.exp(-(f / low)**4)) * np.exp(-(f / limit)**6)
        part = np.fft.irfft(np.fft.rfft(part) * window, n=len(part))
        y = np.interp(pos - int(pos[0]), np.arange(len(part)), part, right=0)
        if reverse:
            y = y[::-1]
        fade = np.minimum(t / attack, (t[-1] - t) / release)
        return y * np.sin(.5 * np.pi * np.clip(fade, 0, 1)) ** 2
