"""Generate the game's original, deterministic, dependency-free candidate audio pack.

Run with Python 3. Every source WAV is mono signed 16-bit PCM at 22050 Hz.
No recordings, samples, or third-party music are used.
"""
from array import array
from math import exp, pi, sin
from pathlib import Path
import random
import sys
import wave

RATE = 22050
OUT = Path(__file__).resolve().parents[3] / "output" / "generated-stickfighter-audio"


def tone(buffer, start, length, frequency, gain, end_frequency=None):
    first = round(start * RATE)
    count = round(length * RATE)
    for i in range(count):
        index = first + i
        if index >= len(buffer):
            break
        t = i / RATE
        envelope = min(1, t / 0.006) * min(1, (length - t) / 0.025) * exp(-t / (length * 0.65))
        slope = 0 if end_frequency is None else (end_frequency - frequency) / length
        phase = 2 * pi * (frequency * t + 0.5 * slope * t * t)
        buffer[index] += gain * envelope * (sin(phase) + 0.16 * sin(2 * phase))


def noise(buffer, length, gain):
    rng = random.Random(4567)
    previous = 0
    for i in range(min(round(length * RATE), len(buffer))):
        t = i / RATE
        current = rng.uniform(-1, 1)
        previous = previous * 0.72 + current * 0.28
        buffer[i] += previous * gain * min(1, t / 0.005) * max(0, 1 - t / length) ** 2


def write(name, samples):
    peak = max(abs(value) for value in samples)
    scale = min(1, 0.32 / peak) if peak else 1
    samples[0] = samples[-1] = 0
    data = array("h", (round(value * scale * 32767) for value in samples))
    if sys.byteorder != "little":
        data.byteswap()
    path = OUT / (name + ".wav")
    with wave.open(str(path), "wb") as wav:
        wav.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        wav.writeframes(data.tobytes())
    with wave.open(str(path), "rb") as wav:
        assert wav.getparams()[:3] == (1, 2, RATE)
        assert wav.getnframes() == len(samples)
    assert peak == 0 or max(abs(value) for value in data) <= 10486
    assert samples[0] == samples[-1] == 0


def cue(name, frequencies, duration=0.3):
    samples = [0.0] * round(duration * RATE)
    for i, frequency in enumerate(frequencies):
        tone(samples, i * 0.055, min(0.2, duration - i * 0.055), frequency, 0.22)
    write(name, samples)


def music(name, energetic):
    samples = [0.0] * (RATE * 8)
    chords = ((261.63, 329.63, 392), (220, 261.63, 329.63),
              (174.61, 220, 261.63), (196, 246.94, 293.66))
    for beat in range(16):
        chord = chords[beat // 4]
        start = beat * 0.5
        tone(samples, start, 0.32, chord[0] * 0.5, 0.055)
        tone(samples, start + 0.06, 0.24, chord[beat % 3] * 2, 0.045)
        if energetic:
            tone(samples, start + 0.25, 0.17, chord[(beat + 1) % 3] * 2, 0.035)
            tone(samples, start, 0.13, 125, 0.07, 48)
        else:
            tone(samples, start + 0.1, 0.28, chord[(beat + 1) % 3], 0.035)
    assert all(value == 0 for value in samples[-round(RATE * 0.05):])
    write(name, samples)


def combat_cues():
    for name, length, body, end, crack in (
        ("land", 0.10, 88, 43, 0.22),
        ("swing", 0.11, 360, 115, 0.48),
        ("hit", 0.14, 132, 51, 0.62),
        ("dummy", 0.15, 185, 71, 0.45),
        ("ko", 0.32, 105, 37, 0.56),
    ):
        samples = [0.0] * round(length * RATE)
        noise(samples, length * (0.83 if name == "swing" else 0.52), crack)
        tone(samples, 0, length * 0.93, body, 0.10 if name == "swing" else 0.23, end)
        tone(samples, 0, min(0.035, length), body * 5, 0.13, body * 2)
        if name == "ko":
            tone(samples, 0.03, 0.24, 87, 0.12, 38)
        write(name, samples)


def main(combat_only=False):
    OUT.mkdir(parents=True, exist_ok=True)
    combat_cues()
    if combat_only:
        return
    cue("select", [650], 0.14)
    cue("back", [520, 390], 0.22)
    cue("confirm", [523, 659, 784], 0.32)
    cue("error", [220, 196], 0.3)
    cue("frame", [880], 0.1)
    cue("play", [392, 523], 0.24)
    cue("save", [659, 784, 1047], 0.36)
    cue("equip", [523, 784], 0.28)
    cue("jump", [330, 495], 0.24)
    cue("victory", [523, 659, 784, 1047], 0.65)
    cue("defeat", [392, 330, 262], 0.6)
    music("menu_loop", False)
    music("battle_loop", True)
    assert len(tuple(OUT.glob("*.wav"))) == 18
    print("Generated and checked 18 mono PCM WAVs; playback quality has not been evaluated.")


if __name__ == "__main__":
    main(combat_only="--combat-only" in sys.argv[1:])
