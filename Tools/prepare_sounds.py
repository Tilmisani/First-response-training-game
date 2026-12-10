"""Trims, loops and levels the CC0 Freesound recordings used in the game.

Input: mono 44.1 kHz WAV files decoded from the Freesound HQ previews (see ASSET_CREDITS.md for each
source). Output: the clips in Assets/FirstResponse/Resources. Loops get an equal-power crossfade so the
seam is inaudible; one-shots get short fades. Levels are set by RMS so the mix stays consistent.

Usage: python prepare_sounds.py <decoded wav folder> <Resources folder>
"""
import os
import sys

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt

RATE = 44100


def load(folder, name):
    rate, data = wavfile.read(os.path.join(folder, name + '.wav'))
    assert rate == RATE, (name, rate)
    data = data.astype(np.float64) / 32768
    if data.ndim == 2:
        data = data.mean(axis=1)
    return data - data.mean()


def cut(data, start, end):
    return data[int(start * RATE):int(end * RATE)].copy()


def highpass(data, hz):
    return sosfiltfilt(butter(2, hz, 'highpass', fs=RATE, output='sos'), data)


def lowpass(data, hz):
    return sosfiltfilt(butter(2, hz, 'lowpass', fs=RATE, output='sos'), data)


def loop(data, fade):
    """Equal-power crossfade of the tail into the head; the result repeats seamlessly."""
    n = int(fade * RATE)
    t = np.linspace(0, np.pi / 2, n)
    head, tail = data[:n], data[-n:]
    body = data[n:-n].copy()
    seam = tail * np.cos(t) + head * np.sin(t)
    return np.concatenate([body, seam])


def fades(data, attack=.01, release=.08):
    a, r = int(attack * RATE), int(release * RATE)
    data = data.copy()
    data[:a] *= np.linspace(0, 1, a)
    data[-r:] *= np.linspace(1, 0, r)
    return data


def level(data, rms_db, ceiling_db=-1.0):
    rms = np.sqrt(np.mean(data ** 2))
    gain = 10 ** (rms_db / 20) / max(rms, 1e-9)
    ceiling = 10 ** (ceiling_db / 20)
    data = data * gain
    # Soft limiter: transients such as lip clicks pass through tanh instead of setting the gain.
    knee = ceiling * .5
    over = np.abs(data) > knee
    data[over] = np.sign(data[over]) * (knee + (ceiling - knee) * np.tanh((np.abs(data[over]) - knee) / (ceiling - knee)))
    return data


def loudest(data, seconds):
    n = int(seconds * RATE)
    power = np.concatenate([[0], np.cumsum(data ** 2)])
    start = int(np.argmax(power[n:] - power[:-n]))
    return data[start:start + n]


def steadiest(data, seconds):
    """The stretch whose loudness varies least (a steady stream loops without pumping)."""
    hop = RATE // 10
    env = np.array([np.sqrt(np.mean(data[i:i + hop] ** 2)) for i in range(0, len(data) - hop, hop)])
    db = 20 * np.log10(env + 1e-6)
    n = int(seconds * 10)
    best = min(range(len(db) - n), key=lambda i: np.std(db[i:i + n]) - .02 * np.mean(db[i:i + n]))
    return data[best * hop:best * hop + int(seconds * RATE)]


def save(folder, name, data):
    pcm = np.clip(data, -1, 1)
    wavfile.write(os.path.join(folder, name + '.wav'), RATE, (pcm * 32767).astype(np.int16))
    print(f'{name}: {len(pcm) / RATE:.2f} s, peak {20 * np.log10(np.abs(pcm).max()):.1f} dBFS, '
          f'rms {20 * np.log10(np.sqrt(np.mean(pcm ** 2))):.1f} dBFS')


def main(src, out):
    # Kitchen tap: a steady stretch of the stream, looped.
    tap = highpass(steadiest(load(src, 'tap'), 12), 80)
    save(out, 'TapWater', level(loop(tap, 1.0), -18))
    # Jug pour in the laundry: the steady middle of the pour, looped while the rinse is held.
    pour = highpass(steadiest(load(src, 'pour'), 4), 90)
    save(out, 'PourWater', level(loop(pour, .6), -20))
    # Normal breathing at rest, looped for the breathing check and monitoring.
    calm = highpass(cut(load(src, 'breath_calm'), 2.0, 28.0), 60)
    save(out, 'RegularAirway', level(loop(calm, 1.2), -24))
    # Agonal breathing: a single isolated gasp; the casualty plays one every 6.5 to 8.5 s.
    gasp = highpass(loudest(load(src, 'gasping'), 2.6), 70)
    # One gasp, then near silence: 7.5 s per cycle (about 8 a minute), so the loop and one-shots both read as agonal.
    gasp = level(fades(gasp, .02, .35), -16)
    save(out, 'AgonalAirway', np.concatenate([gasp, np.zeros(int(4.9 * RATE))]))
    # Anaphylaxis wheeze: laboured breathing with an audible expiratory wheeze, looped.
    wheeze = highpass(cut(load(src, 'wheeze_b'), 0, 24), 90)
    save(out, 'Wheeze', level(loop(wheeze, 1.0), -22))
    # Cough: a short burst for choking and the hoarse anaphylaxis cough.
    cough = highpass(loudest(load(src, 'cough_c'), 1.6), 90)
    save(out, 'Cough', level(fades(cough, .005, .12), -15))
    # Faulty washer: 60 Hz mains hum (Saudi Arabia's mains frequency), looped.
    hum = cut(load(src, 'hum'), .2, 5.2)
    save(out, 'MainsHum', level(loop(hum, .4), -22))
    # Arc at the damaged lead: the most intense second of a sparking bed, with fades.
    spark = highpass(loudest(load(src, 'spark'), 1.4), 200)
    save(out, 'ElectricCrackle', level(fades(spark, .005, .25), -17))


if __name__ == '__main__':
    main(*sys.argv[1:3])
