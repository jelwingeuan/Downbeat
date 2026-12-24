#!/usr/bin/env python3
"""Makes the 4/4 tutorial track: an original straight rock beat with a bass riff. Needs only Python 3.

    python3 tools/music/tutorial44.py Assets/Downbeat/Resources/Music/Tutorial44.wav

Beat 1 is the first sample. Bars 1-4 are drums and bass. From bar 5, where the player starts to
accent beat 1, a guitar chord and a harder kick mark that beat.
"""
import array
import math
import random
import sys
import wave

RATE = 48000
BPM = 120  # keep in step with Tutorial.Bpm
BARS = 16
ACCENT_FROM_BAR = 5
TAIL_SECONDS = 2.0

BEAT = RATE * 60 // BPM  # samples
RNG = random.Random(44)
TWO_PI = 2 * math.pi


def noise(n):
    return [RNG.uniform(-1, 1) for _ in range(n)]


def lowpass(x, hz):
    a, y, out = 1 - math.exp(-TWO_PI * hz / RATE), 0.0, []
    for v in x:
        y += a * (v - y)
        out.append(y)
    return out


def highpass(x, hz):
    return [v - low for v, low in zip(x, lowpass(x, hz))]


def decay(x, seconds):
    return [v * math.exp(-i / (seconds * RATE)) for i, v in enumerate(x)]


def add(to, x, gain=1.0):
    for i, v in enumerate(x):
        to[i] += v * gain
    return to


def kick():
    n = int(0.35 * RATE)
    body, phase = [], 0.0
    for i in range(n):
        body.append(math.cos(phase))  # cosine: full level on the very first sample
        phase += TWO_PI * (52 + 130 * math.exp(-i / (0.018 * RATE))) / RATE
    out = [math.tanh(1.6 * v) for v in decay(body, 0.10)]
    return add(out, decay(highpass(noise(n), 1800), 0.004), 0.6)


def snare():
    n = int(0.35 * RATE)
    body = [math.sin(TWO_PI * 190 * i / RATE) + 0.6 * math.sin(TWO_PI * 332 * i / RATE) for i in range(n)]
    out = decay(body, 0.055)
    wires = lowpass(highpass(noise(n), 900), 9000)
    add(out, decay(wires, 0.075), 1.5)
    return add(out, decay(highpass(noise(n), 2500), 0.004), 0.9)


def metal(n, hz):
    # Inharmonic square waves: the usual recipe for a cymbal.
    ratios = (1.0, 1.342, 1.505, 1.823, 2.107, 2.634)
    return [sum(1 if (hz * r * i / RATE) % 1 < 0.5 else -1 for r in ratios) / len(ratios) for i in range(n)]


def hat():
    n = int(0.12 * RATE)
    return decay(highpass(add(metal(n, 540), noise(n), 0.8), 7000), 0.022)


def crash():
    n = int(1.8 * RATE)
    return decay(highpass(add(noise(n), metal(n, 410), 0.7), 3500), 0.42)


def tom(hz):
    n = int(0.4 * RATE)
    out, phase = [], 0.0
    for i in range(n):
        out.append(math.cos(phase))
        phase += TWO_PI * hz * (1 + 0.5 * math.exp(-i / (0.03 * RATE))) / RATE
    return add(decay(out, 0.13), decay(highpass(noise(n), 1500), 0.005), 0.35)


def string(hz, seconds, damping, bright):
    """Plucked string (Karplus-Strong)."""
    period = RATE / hz
    size = int(period)
    frac = period - size
    loop = lowpass(noise(size + 1), bright)
    peak = max(map(abs, loop))
    loop = [v / peak for v in loop]
    out, pos = [], 0
    for i in range(int(seconds * RATE)):
        nxt = loop[(pos + 1) % len(loop)]
        v = loop[pos] * (1 - frac) + nxt * frac
        out.append(v)
        loop[pos] = damping * (0.5 * loop[pos] + 0.5 * nxt)
        pos = (pos + 1) % len(loop)
    fade = int(0.012 * RATE)
    for i in range(fade):
        out[-1 - i] *= i / fade
    return out


def amp(x, drive, tone):
    return lowpass([math.tanh(drive * v) for v in x], tone)


def bass_note(hz, seconds):
    return amp(string(hz, seconds, 0.997, 2600), 2.2, 1700)


def chord(hz, seconds):
    n = int(seconds * RATE)
    mix = [0.0] * n
    for ratio in (1, 1.4983, 2):  # root, fifth, octave
        add(mix, string(hz * ratio, seconds, 0.9992, 5000), 0.5)
    return amp(highpass(mix, 90), 7, 3600)


def reverb(x):
    """A small drum room."""
    out = [0.0] * len(x)
    for delay, feedback in ((1423, 0.62), (1777, 0.59), (1931, 0.57), (2203, 0.55)):
        line, pos, damp = [0.0] * delay, 0, 0.0
        for i, v in enumerate(x):
            y = line[pos]
            damp += 0.45 * (y - damp)
            line[pos] = v + feedback * damp
            pos = (pos + 1) % delay
            out[i] += y * 0.25
    return out


def build():
    length = BARS * 4 * BEAT + int(TAIL_SECONDS * RATE)
    drums, cymbals, low, guitar = ([0.0] * length for _ in range(4))

    def put(track, sound, at, gain):
        end = min(length, at + len(sound))
        for i in range(at, end):
            track[i] += sound[i - at] * gain

    k, s, h, c = kick(), snare(), hat(), crash()
    toms = [tom(hz) for hz in (165, 122, 92)]
    e, g, a = 82.41, 98.00, 110.00
    roots = (e, e, g, a)  # one per bar
    eighth = BEAT // 2
    note = {hz: bass_note(hz, 0.24) for hz in (e, g, a, e * 2)}
    ring = {hz: chord(hz, 1.45) for hz in (e, g, a)}

    for bar in range(BARS):
        start = bar * 4 * BEAT
        accent = bar + 1 >= ACCENT_FROM_BAR
        fill = bar % 4 == 3

        put(drums, k, start, 1.15 if accent else 1.0)
        put(drums, k, start + 2 * BEAT, 0.95)
        put(drums, k, start + 5 * eighth, 0.7)
        put(drums, s, start + BEAT, 0.95)
        put(drums, s, start + 3 * BEAT, 0.95)
        for i in range(8):
            put(cymbals, h, start + i * eighth, 0.42 if i % 2 == 0 else 0.26)
        if bar % 4 == 0:
            put(cymbals, c, start, 0.5)
        if fill:
            for i, t in enumerate(toms):
                put(drums, t, start + 3 * BEAT + (i + 1) * BEAT // 4, 0.75)

        root = roots[bar % 4]
        for i in range(8):
            put(low, note[e * 2 if root == e and i == 6 else root], start + i * eighth, 1.0 if i == 0 else 0.72)
        if accent:
            put(guitar, ring[root], start, 1.0)

    # The last hit, on the downbeat after bar 16.
    end = BARS * 4 * BEAT
    put(drums, k, end, 1.15)
    put(cymbals, c, end, 0.55)
    put(low, bass_note(e, 1.6), end, 1.0)
    put(guitar, chord(e, 1.8), end, 1.0)

    room = reverb([d + 0.25 * y for d, y in zip(drums, cymbals)])
    left, right = [], []
    for i in range(length):
        centre = 0.95 * drums[i] + 0.34 * low[i]
        fade = min(1.0, (length - i) / (0.25 * RATE))
        left.append(math.tanh(centre + 0.55 * cymbals[i] + 0.30 * room[i] + 0.17 * guitar[i]) * fade)
        # The guitar's right side is 9 ms late, for width.
        late = guitar[i - 432] if i >= 432 else 0.0
        right.append(math.tanh(centre + 0.80 * cymbals[i] + 0.30 * room[max(0, i - 211)] + 0.17 * late) * fade)
    return left, right


def main(path):
    left, right = build()
    peak = max(max(map(abs, left)), max(map(abs, right)))
    scale = 0.80 * 32767 / peak
    data = array.array("h", (int(v * scale) for pair in zip(left, right) for v in pair))
    if sys.byteorder == "big":
        data.byteswap()
    with wave.open(path, "wb") as f:
        f.setnchannels(2)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(data.tobytes())
    print(f"{path}: {len(left) / RATE:.2f} s, {BARS} bars at {BPM} BPM")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])
