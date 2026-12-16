"""Synthesize the original 12-bar stereo accompaniment."""

import wave

import numpy as np

# Each bar is one 2.4-second scene, at 100 BPM.
sr = 48000
span = 28.8
mix = np.zeros((int(sr * span), 2))
rand = np.random.default_rng(22)


def add(s, y, vol, pan=0):
    i = round(s * sr)
    n = min(len(y), len(mix) - i)
    if n <= 0:
        return
    mix[i : i + n] += y[:n, None] * vol * np.sqrt([1 - pan, 1 + pan])


def key(s, n, gain, voice, pan=0, hold=0.28):
    f = 440 * 2 ** ((n - 69) / 12)
    t = np.arange(int((hold + 0.6) * sr)) / sr
    p = 2 * np.pi * t * f
    a = 0.003
    if voice == "marimba":
        y = (
            np.sin(p)
            + 0.23 * np.sin(2.002 * p) * np.exp(-t * 14)
            + 0.2 * np.sin(p * 4.03) * np.exp(-t * 24)
        ) * np.exp(-t * 1.72 / hold)
        y += 0.04 * rand.normal(size=len(t)) * np.exp(-t * 110)
        a = 0.002
    elif voice == "bass":
        y = (
            np.sin(p + 0.25 * (1 - np.exp(-t * 100)))
            + 0.49 * np.sin(2 * p) * np.exp(-5 * t)
            + 0.12 * np.sin(p * 3)
        ) * np.exp(-t * 1.1 / hold)
        a = 0.008
    elif voice == "chord":
        y = (np.sin(p) + 0.22 * np.sin(2 * p) + 0.11 * np.sin(3.009 * p)) * np.exp(
            -t * 1.7 / hold
        )
        a = 0.012
    else:
        y = (
            np.sin(p)
            + 0.19 * np.sin(p * 2.006)
            + 0.12 * np.sin(p * 3.015) * np.exp(-t * 5)
        ) * np.exp(-t * 1.6 / hold)
        a = 0.012
    y *= np.minimum(1, t / a) * np.exp(-np.maximum(0, t - hold) * 10)
    add(s, y, gain, pan)


def percussion(s, kind, v):
    t = np.arange(int(0.30 * sr)) / sr
    if kind == "kick":
        y = np.sin(2 * np.pi * (64 * t + 1.5 * (1 - np.exp(-50 * t)))) * np.exp(-t * 16)
    elif kind == "tick":
        y = (
            np.sin(2 * np.pi * 410 * t) * np.exp(-55 * t)
            + 0.4 * np.sin(2 * np.pi * 836 * t) * np.exp(-95 * t)
            + 0.35 * rand.normal(size=len(t)) * np.exp(-t * 50)
        )
    else:
        y = np.diff(rand.normal(size=len(t) + 1)) * np.exp(-t * 40)
    add(
        s,
        y * v * np.minimum(t / 0.0025, 1),
        1,
        0.26 if kind == "tick" else -0.18 if kind == "sh" else 0,
    )


chords = [
    (41, 48, [57, 60, 64, 67]),
    (41, 48, [57, 60, 62, 65]),
    (46, 41, [58, 62, 65, 69]),
    (48, 43, [58, 60, 64, 67]),
    (41, 48, [57, 60, 65, 69]),
    (46, 41, [58, 62, 65, 69]),
    (38, 45, [57, 60, 62, 65]),
    (43, 50, [58, 62, 65, 69]),
    (46, 41, [58, 62, 65, 67]),
    (48, 43, [58, 60, 64, 67]),
    (46, 48, [58, 62, 65, 69]),
    (41, 48, [57, 60, 65, 67]),
]
mel = [
    [(0, 72), (0.5, 77), (1, 81), (1.75, 79), (2, 77), (3, 72)],
    [(0, 69), (0.75, 72), (1.5, 74), (2, 72), (3, 69)],
    [(0, 70), (0.5, 74), (1, 77), (2, 79), (2.5, 81), (3, 82)],
    [(0, 79), (0.5, 76), (1, 72), (2, 70), (2.5, 67), (3, 64)],
    [(0, 69), (0.5, 72), (1.5, 77), (2, 81), (2.5, 77), (3.5, 72)],
    [(0, 74), (0.5, 77), (1, 82), (1.5, 81), (2, 77), (2.5, 82), (3, 86)],
    [(0, 81), (0.75, 77), (1.5, 74), (2.5, 69), (3, 65)],
    [(0, 67), (1, 70), (2, 74), (3.5, 77)],
    [(0, 70), (0.5, 74), (1, 77), (1.5, 74), (2, 79), (2.5, 77), (3, 74), (3.5, 70)],
    [(0, 72), (0.5, 76), (1, 79), (2, 82), (2.5, 79), (3, 76)],
    [(0, 74), (0.5, 77), (1, 81), (1.75, 79), (2, 76), (2.5, 72), (3, 70)],
    [(0, 69), (0.5, 72), (1, 77), (1.5, 81), (2, 77)],
]
for bar, (bass, fifth, notes) in enumerate(chords):
    at = bar * 2.4

    def b(k):
        return at + 0.6 * k + (0.03 if k % 1 == 0.5 else 0)

    for i, (tick, n) in enumerate(mel[bar]):
        nxt = mel[bar][i + 1][0] if i + 1 < len(mel[bar]) else 4
        hold = min(0.72, (nxt - tick) * 0.57)
        key(b(tick), n, 0.142 if tick % 1 == 0 else 0.112, "marimba", -0.12, hold)
        if tick == 0 or (bar == 11 and tick == 2) or (bar == 5 and tick == 3):
            key(b(tick) + 0.01, n + 12, 0.041, "bell", 0.24, 0.62)
    for beat in (0, 2):
        key(b(beat), bass if beat == 0 or bar == 11 else fifth, 0.135, "bass", 0, 0.45)
        percussion(b(beat), "kick", 0.113)
    for beat in (1, 3) if bar != 11 else (0, 2):
        for j, n in enumerate(notes):
            key(
                b(beat) + j * 0.014,
                n,
                0.042,
                "chord",
                -0.35 + j * 0.22,
                0.34 if bar != 11 else 0.76,
            )
        if bar not in (6, 11):
            percussion(b(beat), "tick", 0.061)
    if bar not in (6, 11):
        for i in range(4):
            percussion(b(i + 0.5), "sh", 0.011 if i % 2 else 0.016)
dry = mix.copy()
for tm, v in ((0.047, 0.12), (0.084, 0.075), (0.159, 0.06), (0.293, 0.034)):
    n = int(tm * sr)
    mix[n:] += dry[:-n, ::-1] * v
mix = np.tanh(mix * 1.72)
mix *= 0.83 / np.max(np.abs(mix))
mix[-12000:] *= np.linspace(1, 0, 12000)[:, None]
with wave.open("build/score.wav", "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(sr)
    w.writeframes(np.int16(mix * 32767).tobytes())
