"""Render Campus Rush loops and cues (CC0 1.0, no samples). Requires Python and NumPy."""
from pathlib import Path
import hashlib
import wave
import numpy as np

CHECKSUMS = {}
RATE = 22050
OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio"


def save(name, mix):
    samples = np.round(mix / max(.01, np.max(np.abs(mix))) * 24500).astype("<i2")
    path = OUT / (name + ".wav")
    with wave.open(str(path), "wb") as wav:
        wav.setparams((1, 2, RATE, 0, "NONE", ""))
        wav.writeframes(samples.tobytes())
    CHECKSUMS[path.name] = hashlib.sha256(path.read_bytes()).hexdigest()


def note(mix, start, midi, duration, gain, voice):
    n = round(duration * RATE)
    t = np.arange(n) / RATE
    phase = 2 * np.pi * 440 * 2 ** ((midi - 69) / 12) * t
    tone = np.sin(phase) + .28 * np.sin(phase * (3.99 if voice == "mallet" else 2))
    if voice == "kick":
        tone = np.sin(2*np.pi*(47*t + 2*(1-np.exp(-32*t))))
    if voice == "lead":
        tone = sum(np.sin(k*phase)/k for k in range(1, 7))
    if voice == "hat":
        tone = np.random.default_rng(midi).normal(size=n)
        tone = tone - np.roll(tone, 1)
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


def night(name, bpm, fever=False):
    beat = 60 / bpm
    mix = np.zeros(round(16 * beat * RATE))
    for bar, root in enumerate([45, 41, 48, 43]):
        def play(offset, pitch, length, gain, voice):
            note(mix, (4 * bar + offset) * beat, pitch, length * beat, gain, voice)

        for step in range(4):
            play(step, 36, .48, .48, "kick")
            if step % 2:
                play(step, 57, .28, .11, "hat")
                play(step+.025, 46, .16, .04, "hat")
            play(step+.5, 40+step, .14, .06, "hat")
            play(step, root-12, .86, .29, "lead")
            play(step+.5, root, .42, .13, "bass")
        third = 3 if bar == 0 else 4
        for i, interval in enumerate([0, 7, 12, 7, third, 7, 14, 12]):
            play(i/2, root+12+interval, .74, .14, "lead")
            if fever:
                play(i/2+.25, root+24+interval, .5, .24, "mallet")
            else:
                play(i/2+.72, root+12+interval, .55, .04, "keys")
    save(name, mix)


# MIDI notes, spacing and decay in seconds
CUES = {
    "click": ([81], .04, .065), "select": ([72, 79], .052, .13),
    "incoming": ([76, 79, 83], .095, .22), "send": ([62, 69, 74], .055, .14),
    "slingshot_send": ([48, 55, 60, 67, 76, 84], .028, .17),
    "deliver": ([72], .05, .35), "coin_pop": ([88, 95], .05, .18),
    "dash_boost": ([43, 50, 55, 62, 67], .032, .22),
    "bell_scatter": ([91, 86, 91], .065, .38),
    "fever_trigger": ([60, 64, 67, 72, 76, 79, 84], .065, .45),
    "clutch_save": ([79, 83, 86, 91], .066, .24),
    "perk_pick": ([64, 71, 76, 83], .072, .27),
    "late": ([62, 57, 50], .12, .22), "star": ([72, 76, 79, 84], .08, .32),
    "win": ([60, 67, 72, 76, 79, 76, 84], .115, .55),
    "focus_on": ([76, 69], .105, .18), "focus_off": ([69, 76], .105, .18),
    "hazard_alert": ([66, 65, 66], .105, .18),
    "contract_earned": ([67, 71, 74, 79], .105, .18), "countdown_tick": ([84], .105, .09),
}


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    track("MorningDormLoop", 84, [48, 45, 41, 43], False)
    track("LunchRushLoop", 116, [50, 47, 43, 45], True)
    night("DinnerPeakLoop", 128)
    night("FeverRushOverlay", 152, True)
    for name, (pitches, spacing, duration) in CUES.items():
        mix = np.zeros(round(((len(pitches)-1)*spacing+duration+.01)*RATE))
        for i, pitch in enumerate(pitches):
            note(mix, i*spacing, pitch, duration, .4, "lead" if name == "dash_boost" else "mallet")
        if name in ("dash_boost", "slingshot_send"):
            note(mix, 0, 42, .2, .075, "hat")
        save(name, mix)

    manifest = Path(__file__).with_name("shift_audio.sha256")
    manifest.write_text("".join(f"{digest}  {name}\n" for name, digest in sorted(CHECKSUMS.items())),
                        encoding="utf-8", newline="\n")
