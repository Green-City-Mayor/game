"""Synthesize the UI sound effects (original work, no samples). Overwrites the WAVs in
Assets/_/UI/Sounds in place so their .meta GUIDs and all references stay valid.

Short, low, fast-decaying tones: a long beep or a high tick on every hover/click is harsh.
Button = click, Soft = hover. Channel count and sample rate match the files they replace.
"""
import math
import wave

import numpy as np

D = 'Assets/_/UI/Sounds/'


def envelope(n, sr, attack, decay):
    t = np.arange(n) / sr
    env = np.minimum(1.0, t / max(attack, 1e-4)) * np.exp(-t / decay)
    fade = min(n, int(0.003 * sr))
    env[:fade] *= np.linspace(0, 1, fade)
    env[-fade:] *= np.linspace(1, 0, fade)
    return env


def tone(sr, dur, f0, f1, attack, decay, partials=(1.0,)):
    n = int(sr * dur)
    t = np.arange(n) / sr
    freq = f0 * (f1 / f0) ** (t / max(dur, 1e-6))
    phase = 2 * math.pi * np.cumsum(freq) / sr
    sig = sum(a * np.sin(phase * (i + 1)) for i, a in enumerate(partials))
    return sig * envelope(n, sr, attack, decay)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def notes(sr, freqs, step=0.075, length=0.12):
    out = np.zeros(int(sr * (step * (len(freqs) - 1) + length)))
    for i, f in enumerate(freqs):
        sig = tone(sr, length, f, f * 0.985, 0.004, 0.05, (1.0, 0.18))
        at = int(sr * step * i)
        out[at:at + len(sig)] += sig
    return out


def write(name, sig, sr, channels, peak):
    sig = sig / (np.abs(sig).max() + 1e-9) * peak
    pcm = (sig * 32767).astype(np.int16)
    frames = np.repeat(pcm[:, None], channels, axis=1).tobytes() if channels > 1 else pcm.tobytes()
    with wave.open(D + name, 'wb') as w:
        w.setnchannels(channels)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(frames)


def main():
    # Click: a soft low body plus a quiet higher tick, both gone within ~50 ms.
    click = mix(
        tone(44100, 0.05, 380, 260, 0.001, 0.014, (1.0, 0.25)),
        tone(44100, 0.028, 980, 760, 0.001, 0.007, (1.0,)) * 0.28,
    )
    # Hover: one quiet rising bubble, much shorter than the old 0.4 s drone.
    hover = tone(44100, 0.05, 620, 780, 0.004, 0.016, (1.0,))
    write('Click.wav', click, 44100, 1, 0.42)
    write('Hover.wav', hover, 44100, 2, 0.18)
    write('OpenChime.wav', notes(48000, (523.25, 659.25, 783.99)), 48000, 2, 0.32)
    write('CloseChime.wav', notes(48000, (783.99, 523.25)), 48000, 2, 0.30)
    write('CloseHover.wav', tone(44100, 0.06, 540, 420, 0.003, 0.018, (1.0,)), 44100, 2, 0.16)
    print('wrote 5 sounds')


if __name__ == '__main__':
    main()
