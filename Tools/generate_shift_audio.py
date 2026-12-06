"""Render the original Campus Rush M3 score and cues. Requires Python and NumPy."""
from pathlib import Path
import wave
import numpy as np

RATE = 22050
OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio"


def save(name, mix):
    samples = np.round(mix / max(.01, np.max(np.abs(mix))) * 24500).astype("<i2")
    with wave.open(str(OUT / (name + ".wav")), "wb") as wav:
        wav.setparams((1, 2, RATE, 0, "NONE", ""))
        wav.writeframes(samples.tobytes())


def note(mix, start, midi, duration, gain, voice):
    n = round(duration * RATE)
    t = np.arange(n) / RATE
    phase = 2 * np.pi * 440 * 2 ** ((midi - 69) / 12) * t
    tone = np.sin(phase) + .28 * np.sin(phase * (3.99 if voice == "mallet" else 2))
    if voice == "kick":
        tone = np.sin(2*np.pi*(47*t + 2*(1-np.exp(-32*t))))
    envelope = np.minimum(1, t/.006) * np.exp(-4*t/duration) * np.minimum(1, (duration-t)/.02)
    # Wrap release tails into the first bar to make the loop periodic.
    mix[(round(start*RATE) + np.arange(n)) % len(mix)] += gain * envelope * tone


def track(name, bpm, roots, lunch):
    beat = 60/bpm
    mix = np.zeros(round(16*beat*RATE))
    for bar, root in enumerate(roots):
        for offset in ([.5, 1.75, 2.5, 3.5] if lunch else [0, 2.5]):
            for interval in [0, 4 if bar % 2 == 0 else 3, 7, 11 if bar % 2 == 0 else 10]:
                note(mix, (bar*4+offset)*beat, root+12+interval, beat*(.65 if lunch else 2), .10, "keys")
        for step, interval in enumerate([0, 7, 0, 5]):
            note(mix, (bar*4+step)*beat, root+interval, beat*.85, .35, "bass")
        for offset in [0, 2, 2.75] if lunch else [0, 2]:
            note(mix, (bar*4+offset)*beat, 36, .18, .43, "kick")
        for offset, interval in zip([.75, 1.5, 3.25], [7, 14, 12] if bar%2 else [16, 14, 7]):
            note(mix, (bar*4+offset)*beat, root+12+interval, beat*.85, .22, "mallet")
    save(name, mix)


if __name__ == "__main__":
    track("MorningDormLoop", 84, [48, 45, 41, 43], False)
    track("LunchRushLoop", 116, [50, 47, 43, 45], True)
    cues = {"focus_on": [76, 69], "focus_off": [69, 76], "hazard_alert": [66, 65, 66],
            "contract_earned": [67, 71, 74, 79], "countdown_tick": [84]}
    for name, pitches in cues.items():
        duration = .09 if name == "countdown_tick" else .18
        mix = np.zeros(round(((len(pitches)-1)*.105+duration)*RATE))
        for i, pitch in enumerate(pitches):
            note(mix, i*.105, pitch, duration, .4, "mallet")
        save(name, mix)
