"""Synthesises every Demolition sound (original, no samples). Run: python Tools/make_sounds.py [output folder]"""
import sys, wave
from pathlib import Path
import numpy as np

SR = 44100
OUT = Path(sys.argv[1] if len(sys.argv) > 1 else Path(__file__).parent.parent / "Assets/Demolition/Audio")
rng = np.random.default_rng(11)


def T(d): return np.arange(int(SR * d)) / SR
def noise(d): return rng.uniform(-1, 1, int(SR * d))
def decay(d, k): return np.exp(-T(d) * k)


def band(x, lo, hi):
    """Smooth band-pass in the frequency domain."""
    f = np.fft.rfftfreq(len(x), 1 / SR)
    g = 1 / np.sqrt(1 + (f / hi) ** 6)
    if lo > 0: g *= 1 - 1 / np.sqrt(1 + (f / lo) ** 6)
    return np.fft.irfft(np.fft.rfft(x) * g, len(x))


def tone(f, d, k=5, harm=(1,), vib=0):
    t = T(d); ph = 2 * np.pi * f * t + vib * np.sin(2 * np.pi * 5 * t)
    return sum(a * np.sin(ph * (i + 1)) for i, a in enumerate(harm)) * np.exp(-t * k) * np.minimum(1, t / .004)


def sweep(f0, f1, d, k): return np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-T(d) * 9)) / SR) * decay(d, k)


def mix(d, *parts):
    out = np.zeros(int(SR * d))
    for at, x in parts:
        i = int(at * SR); n = min(len(x), len(out) - i)
        if n > 0: out[i:i + n] += x[:n]
    return out


def save(name, x, peak=.9, fade=.03, loop=False):
    x = x - x.mean(); x = x / np.abs(x).max() * peak
    if not loop:
        n = int(SR * fade); x[-n:] *= np.linspace(1, 0, n); m = 60; x[:m] *= np.linspace(0, 1, m)
    OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / f"{name}.wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())
    print(f"{name:12} {len(x) / SR:5.2f}s rms {np.sqrt((x ** 2).mean()):.3f}")


def rubble(d, count, lo=180, hi=2600):
    """Many short filtered knocks, denser at the start."""
    parts = []
    for _ in range(count):
        at = d * .9 * rng.random() ** 1.7; k = .04 + .1 * rng.random(); f = lo * (hi / lo) ** rng.random()
        parts.append((at, band(noise(k), f * .6, f * 1.5) * decay(k, 45) * rng.uniform(.25, 1) * (1 - at / d)))
    return mix(d, *parts)


def effects():
    for v in range(2):
        body = np.tanh(3.2 * band(noise(2.4), 25, 420) * decay(2.4, 2.6) * 4)
        crack = band(noise(.25), 900, 9000) * decay(.25, 28)
        x = mix(2.4, (0, body * .8), (0, sweep(130 - v * 15, 32, 1.4, 3.2) * 1.1), (0, crack * 1.6), (.12, rubble(2.2, 90) * .9), (0, band(noise(2.4), 300, 1800) * decay(2.4, 3.5) * .5))
        save(f"boom{v + 1}", np.tanh(1.5 * x), .97, .3)
    save("collapse", mix(3.2, (0, band(noise(3.2), 30, 240) * np.sin(np.pi * np.minimum(1, T(3.2) / 3.2) ** .6) * 2.4), (0, rubble(3.2, 260) * 1.1)), .85, .5)
    save("thud", mix(.45, (0, sweep(120, 45, .45, 12)), (0, band(noise(.3), 60, 900) * decay(.3, 22) * 1.3)))
    save("glass", mix(.9, *[(rng.random() ** 2 * .4, tone(rng.uniform(2300, 7200), .3, rng.uniform(14, 30), (1, .4)) * rng.uniform(.2, .7)) for _ in range(26)], (0, band(noise(.2), 3500, 14000) * decay(.2, 30))), .7)
    save("plant", mix(.22, (0, band(noise(.05), 500, 4000) * decay(.05, 80)), (.045, tone(520, .15, 28, (1, .5))), (.09, tone(780, .13, 30, (1, .4)))), .7)
    save("unplant", mix(.2, (0, tone(560, .12, 30, (1, .4))), (.06, tone(380, .14, 28, (1, .4)))), .6)
    save("refuse", mix(.32, (0, tone(170, .14, 14, (1, .6, .5, .3))), (.13, tone(140, .18, 14, (1, .6, .5, .3)))), .7)
    save("button", mix(.12, (0, tone(680, .1, 45, (1, .3))), (0, band(noise(.03), 1200, 7000) * decay(.03, 120) * .6)), .55)
    save("beep", tone(740, .2, 10, (1, .35, .15)), .6)
    save("go", mix(.4, (0, tone(1110, .4, 7, (1, .4, .2))), (0, tone(1480, .4, 8, (1, .2)) * .5)), .7)
    save("star", mix(.8, (0, tone(1318, .8, 6, (1, .25, .3))), (.06, tone(1976, .7, 6, (1, .2)) * .7)), .6)
    bell = lambda f, d=.9: tone(f, d, 4, (1, .5, .25, .12))
    save("win", mix(2.0, (0, bell(523)), (.12, bell(659)), (.24, bell(784)), (.4, bell(1047, 1.5)), (.4, bell(659, 1.5) * .6), (.4, bell(784, 1.5) * .6), (.4, tone(131, 1.4, 3, (1, .5)) * .8)), .75, .2)
    save("lose", mix(1.3, (0, bell(392, .5)), (.2, bell(349, .5)), (.4, tone(294, .9, 3.5, (1, .5, .3), 1.2)), (.4, tone(147, .9, 3.5, (1, .5)) * .7)), .65, .2)
    # crowd: clapping plus many voices with vowel-like resonances
    d = 2.6; t = T(d); swell = np.minimum(1, t / .25) * np.minimum(1, (d - t) / 1.2); voices = np.zeros(len(t))
    for _ in range(28):
        f = rng.uniform(170, 480); glide = f * (1 + .25 * np.sin(np.pi * np.minimum(1, t / rng.uniform(.6, 1.6)))) * (1 + .012 * np.sin(2 * np.pi * rng.uniform(4, 7) * t + rng.uniform(0, 6)))
        ph = 2 * np.pi * np.cumsum(glide) / SR; voices += sum(np.sin(ph * h) / h for h in range(1, 7)) * rng.uniform(.4, 1)
    voices = band(voices, 500, 1100) + .5 * band(voices, 1800, 2900)
    claps = mix(d, *[(rng.random() * (d - .1), band(noise(.05), 800, 4500) * decay(.05, 90) * rng.uniform(.3, 1)) for _ in range(240)])
    save("cheer", (voices / np.abs(voices).max() + claps * .8 / np.abs(claps).max() + band(noise(d), 500, 2500) * .25) * swell, .75, .3)


def music(name, bpm, chords, bass, melody, drums):
    """Sixteenth-note patterns, one bar per chord. Tails wrap round so the loop has no seam."""
    step = 60 / bpm / 4; n = int(round(step * 16 * len(chords) * SR)); out = np.zeros(n)
    hz = lambda m: 440 * 2 ** ((m - 69) / 12)
    def add(at, x): out[(int(at * SR) + np.arange(len(x))) % n] += x
    pluck = lambda m, g: tone(hz(m), .7, 7, (1, .35, .12, .2)) * g
    for b, ch in enumerate(chords):
        t0 = b * 16 * step
        for m in ch:
            pad = tone(hz(m), 16 * step + .4, .35, (1, .3, .12)); pad *= np.minimum(1, T(16 * step + .4)[:len(pad)] / .3); pad[-int(.4 * SR):] *= np.linspace(1, 0, int(.4 * SR)); add(t0, pad * .07)
        for s in range(16):
            at = t0 + (s + (.12 if s % 2 else 0)) * step
            if bass[s] is not None: add(at, tone(hz(ch[0] - 24 + bass[s]), .34, 7, (1, .55, .25)) * .42)
            k = melody[b % len(melody)][s]
            if k is not None: add(at, pluck(ch[k % len(ch)] + 12 * (1 + k // len(ch)), .2))
            if drums[0][s] == "x": add(at, sweep(125, 48, .25, 16) * .62)
            if drums[1][s] == "x": add(at, band(noise(.16), 900, 6500) * decay(.16, 26) * .3)
            if drums[2][s] == "x": add(at, band(noise(.05), 6000, 15000) * decay(.05, 75) * (.2 if s % 4 == 2 else .11))
    save(name, np.tanh(out * 1.15), .7, loop=True)


def tracks():
    _ = None
    am, f, c, g, dm, e = (57, 60, 64), (53, 57, 60), (55, 60, 64), (55, 59, 62), (57, 62, 65), (56, 59, 64)
    mel = [[2, _, _, 1, _, _, 2, _, 3, _, _, 2, _, 1, _, _], [1, _, _, 2, _, _, 1, _, 0, _, _, 1, _, _, 2, _],
           [3, _, _, 2, _, _, 4, _, 3, _, 2, _, 1, _, _, _], [2, _, _, 1, _, _, 2, _, _, _, 3, _, 4, _, 3, _]]
    music("music_menu", 108, [am, f, c, g, am, f, dm, e], [0, _, _, 0, _, _, 12, _, 0, _, _, 0, _, 7, _, _], mel, ["x.....x.x.......", "....x.......x..x", "x.x.x.x.x.x.x.x."])
    soft = [[_, _, 2, _, _, _, _, _, 1, _, _, _, _, _, _, _], [_, _, _, _, 3, _, _, _, _, _, 2, _, _, _, _, _], [_, _, 1, _, _, _, _, _, 2, _, _, _, 3, _, _, _], [_] * 16]
    music("music_game", 88, [am, am, f, f, dm, dm, e, e], [0, _, _, _, _, _, 0, _, _, _, 7, _, _, _, _, _], soft, ["x.........x.....", "....x.......x...", "..x...x...x...x."])


effects(); tracks()
