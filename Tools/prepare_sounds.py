"""Trims, loops and levels the CC0 Freesound recordings used in the game.

Input: mono 44.1 kHz WAV files decoded from the Freesound HQ previews (see ASSET_CREDITS.md for each
source). Output: the clips in Assets/FirstResponse/Resources. Loops get an equal-power crossfade so the
seam is inaudible; one-shots get short fades. Levels are set by RMS so the mix stays consistent.

Usage: python prepare_sounds.py <decoded wav folder> <Resources folder> [Clip,Clip,...]
"""
import os
import sys

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, resample_poly, sosfiltfilt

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


def swell(data, attack, release):
    """Slow rise and fall, so a breath has no sharp onset."""
    a, r = int(attack * RATE), int(release * RATE)
    data = data.copy()
    data[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    data[-r:] *= np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    return data


def agonal_gasp(rattle, exhale, start, pitch):
    """One slow, deep, snoring inhalation with a faint passive breath out: never a run of short bursts."""
    snore = cut(rattle, start, start + 1.5)
    # Lower and slower: resampling by `pitch` deepens the voice and stretches the breath.
    snore = resample_poly(snore, int(round(100 * pitch)), 100)
    snore = swell(lowpass(highpass(snore, 70), 2400), .45, .55)
    out = lowpass(highpass(exhale, 90), 1800)
    out = swell(out, .35, .6) * .16 * np.sqrt(np.mean(snore ** 2)) / max(np.sqrt(np.mean(out ** 2)), 1e-9)
    return np.concatenate([snore, np.zeros(int(.25 * RATE)), out])


def _save(folder, name, data):
    pcm = np.clip(data, -1, 1)
    wavfile.write(os.path.join(folder, name + '.wav'), RATE, (pcm * 32767).astype(np.int16))
    print(f'{name}: {len(pcm) / RATE:.2f} s, peak {20 * np.log10(np.abs(pcm).max()):.1f} dBFS, '
          f'rms {20 * np.log10(np.sqrt(np.mean(pcm ** 2))):.1f} dBFS')


def main(src, out, only=None):
    def save(folder, name, data):
        if not only or name in only:
            _save(folder, name, data)
    if not only or 'TapWater' in only:
        # Kitchen tap: a steady stretch of the stream, looped.
        tap = highpass(steadiest(load(src, 'tap'), 12), 80)
        save(out, 'TapWater', level(loop(tap, 1.0), -18))
    if not only or 'RinseWater' in only:
        # Laundry: a gentle stream running over a hand. The bright splash on steel is filtered off so it
        # sounds like water on skin, and it sits several dB under the kitchen tap.
        rinse = lowpass(highpass(steadiest(cut(load(src, 'hand_rinse'), 1.2, 10.2), 6), 120), 3200)
        save(out, 'RinseWater', level(loop(rinse, .8), -24))
    if not only or 'RegularAirway' in only:
        # Normal breathing at rest, looped for the breathing check and monitoring.
        calm = highpass(cut(load(src, 'breath_calm'), 2.0, 28.0), 60)
        save(out, 'RegularAirway', level(loop(calm, 1.2), -24))
    if not only or 'AgonalAirway' in only:
        # Agonal breathing: two different slow, snoring gasps 7.2 s and 8.8 s apart (about 7 a minute,
        # irregular), each one long inhalation followed by silence, so nothing repeats like laughter.
        rattle, last = load(src, 'death_rattle'), load(src, 'last_gasp')
        exhale = cut(last, 1.85, 2.9)
        first = agonal_gasp(rattle, exhale, 17.35, 1.18)
        second = agonal_gasp(rattle, exhale, 15.6, 1.24)
        cycle = np.zeros(int(16.0 * RATE))
        cycle[:len(first)] += first
        at = int(7.2 * RATE)
        cycle[at:at + len(second)] += second
        save(out, 'AgonalAirway', level(cycle, -24, -3))
    if only:
        return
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
    # Optional third argument: comma-separated clip names to rebuild (default: all).
    main(sys.argv[1], sys.argv[2], sys.argv[3].split(',') if len(sys.argv) > 3 else None)
