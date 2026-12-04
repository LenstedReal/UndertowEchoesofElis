#!/usr/bin/env python3
"""Rain ambience loops for World/Rain.cs.

Writes Resources/Undertow/Audio/amb_rain.ogg (outdoors) and amb_rain_in.ogg (the same rain heard through
walls and a roof: low-passed, with soft thuds). 24 s, 44.1 kHz stereo, seamless: every component is
circular (noise shaped in the frequency domain of the whole loop, drops wrap around the end, gusts are
whole-cycle sinusoids), so the last sample runs straight into the first.

usage: python3 rain_audio.py [audio_dir]      (needs ffmpeg with libvorbis or the native vorbis encoder)
"""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

SR = 44100
SECONDS = 24
N = SR * SECONDS
SEED = 90210


def shaped_noise(rng, gain_fn):
    """Periodic noise: random phases, magnitude from gain_fn(freqs)."""
    spec = rng.normal(size=N // 2 + 1) + 1j * rng.normal(size=N // 2 + 1)
    f = np.fft.rfftfreq(N, 1.0 / SR)
    spec *= gain_fn(f)
    spec[0] = 0.0
    x = np.fft.irfft(spec, n=N)
    return x / (np.std(x) + 1e-12)


def filt(x, gain_fn):
    """Zero-phase circular filter (keeps the loop seamless)."""
    f = np.fft.rfftfreq(N, 1.0 / SR)
    return np.fft.irfft(np.fft.rfft(x) * gain_fn(f), n=N)


def bandpass(lo, hi, order=2.0):
    def g(f):
        fs = np.maximum(f, 1.0)
        hp = 1.0 / np.sqrt(1.0 + (lo / fs) ** (2 * order))
        lp = 1.0 / np.sqrt(1.0 + (fs / hi) ** (2 * order))
        return hp * lp
    return g


def gusts(rng, depth, cycles):
    """Slow loudness swell made of whole-cycle sinusoids (periodic over the loop)."""
    t = np.arange(N) / N
    m = np.zeros(N)
    for c in cycles:
        m += np.sin(2 * np.pi * (c * t + rng.random())) / len(cycles)
    return 1.0 + depth * m


def add_drops(rng, out, count, amp_lo, amp_hi, pan_width):
    """Single drop impacts: a tiny noise tick plus a short pitched 'plip', wrapped around the loop end."""
    for _ in range(count):
        start = int(rng.integers(0, N))
        amp = rng.uniform(amp_lo, amp_hi) ** 1.6
        dur = int(rng.uniform(0.006, 0.035) * SR)
        t = np.arange(dur) / SR
        tick = rng.normal(size=dur) * np.exp(-t / rng.uniform(0.0008, 0.003))
        freq = rng.uniform(1800, 5200)
        plip = np.sin(2 * np.pi * freq * t * (1 + 0.25 * t / t[-1])) * np.exp(-t / rng.uniform(0.003, 0.012))
        drop = amp * (0.6 * tick + 0.45 * plip * rng.random())
        pan = min(0.97, max(0.03, 0.5 + (rng.random() - 0.5) * pan_width))
        idx = (start + np.arange(dur)) % N
        out[0, idx] += drop * np.sqrt(1 - pan)
        out[1, idx] += drop * np.sqrt(pan)


def outdoor(rng):
    sig = np.zeros((2, N))
    # the wash: broadband hiss with a pink tilt, each ear partly independent
    tilt = lambda f: bandpass(350, 11000, 1.5)(f) / np.sqrt(np.maximum(f, 50.0) / 1000.0) ** 0.5
    shared = shaped_noise(rng, tilt)
    swell = gusts(rng, 0.22, [1, 2, 3, 5])
    for ch in range(2):
        own = shaped_noise(rng, tilt)
        sig[ch] += (0.55 * shared + 0.45 * own) * 0.16 * swell
    # rain drumming on wood and canvas: low body
    body = shaped_noise(rng, bandpass(90, 420, 2.0)) * 0.06
    sig += body * gusts(rng, 0.3, [2, 3, 4])
    # dense far drops and some close ones
    add_drops(rng, sig, 5200, 0.05, 0.22, 1.6)
    add_drops(rng, sig, 260, 0.2, 0.55, 1.2)
    return sig


def indoor_from(sig, rng):
    # walls and a roof: everything above ~700 Hz is gone, the drumming stays
    lp = lambda f: 1.0 / np.sqrt(1.0 + (np.maximum(f, 1.0) / 650.0) ** 6)
    out = np.stack([filt(sig[0], lp), filt(sig[1], lp)])
    # heavier drops on the roof: soft low thuds
    thuds = np.zeros((2, N))
    for _ in range(180):
        start = int(rng.integers(0, N))
        dur = int(0.09 * SR)
        t = np.arange(dur) / SR
        f0 = rng.uniform(70, 160)
        th = np.sin(2 * np.pi * f0 * t) * np.exp(-t / rng.uniform(0.012, 0.03)) * rng.uniform(0.05, 0.16)
        pan = 0.5 + (rng.random() - 0.5) * 0.8
        idx = (start + np.arange(dur)) % N
        thuds[0, idx] += th * np.sqrt(1 - pan)
        thuds[1, idx] += th * np.sqrt(pan)
    return out + thuds


def normalize(sig, rms_db, peak_db):
    rms = np.sqrt(np.mean(sig ** 2))
    sig = sig * (10 ** (rms_db / 20.0) / (rms + 1e-12))
    peak = np.max(np.abs(sig))
    limit = 10 ** (peak_db / 20.0)
    if peak > limit:
        # soft limit only the rare peaks (tanh knee), keeps the loop seamless as it is sample-wise
        sig = limit * np.tanh(sig / limit)
    return sig


def write_ogg(sig, path):
    pcm = (np.clip(sig.T, -1.0, 1.0) * 32767.0).astype(np.int16)
    with tempfile.TemporaryDirectory() as tmp:
        wav_path = os.path.join(tmp, "rain.wav")
        with wave.open(wav_path, "wb") as w:
            w.setnchannels(2)
            w.setsampwidth(2)
            w.setframerate(SR)
            w.writeframes(pcm.tobytes())
        for codec in (["-c:a", "libvorbis", "-q:a", "5"], ["-c:a", "vorbis", "-strict", "-2", "-q:a", "5"]):
            r = subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", wav_path] + codec + [path])
            if r.returncode == 0:
                return
        raise SystemExit("ffmpeg could not encode " + path)


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    default = os.path.join(here, "..", "Assets", "_Project", "Resources", "Undertow", "Audio")
    out_dir = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else default)
    rng = np.random.default_rng(SEED)
    out = outdoor(rng)
    inside = indoor_from(out, rng)
    write_ogg(normalize(out, -20.0, -4.0), os.path.join(out_dir, "amb_rain.ogg"))
    write_ogg(normalize(inside, -22.0, -6.0), os.path.join(out_dir, "amb_rain_in.ogg"))
    print("wrote amb_rain.ogg and amb_rain_in.ogg to", out_dir)


if __name__ == "__main__":
    main()
