"""Verify Campus Rush PCM WAV audio assets, SHA-256 checksums, and loudness floors.

Pure Python 3 standard library CLI (wave, struct, math, hashlib). Run from any directory:
    python3 Tools/verify_audio_quality.py [--markdown] [--strict]
"""

import argparse
import hashlib
import math
from pathlib import Path
import struct
import sys
import wave

ROOT = Path(__file__).resolve().parents[1]
EXPECTED_COUNT = 24
MIN_RMS_DBFS = -60.0


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as fh:
        for chunk in iter(lambda: fh.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def analyze_wav(path: Path):
    """Return WAV PCM metadata, peak dBFS, and RMS dBFS, or raise ValueError."""
    try:
        with wave.open(str(path), "rb") as wf:
            comptype = wf.getcomptype()
            channels = wf.getnchannels()
            sampwidth = wf.getsampwidth()
            framerate = wf.getframerate()
            nframes = wf.getnframes()
            raw = wf.readframes(nframes)
    except wave.Error as exc:
        raise ValueError(f"Unreadable WAV file: {exc}")

    if comptype != "NONE":
        raise ValueError(f"Unsupported WAV compression type: {comptype}")
    if channels <= 0 or framerate <= 0 or nframes <= 0:
        raise ValueError("Invalid WAV channel count, sample rate, or empty frame data")

    total_samples = nframes * channels
    if sampwidth == 1:
        max_val = 128.0
        samples = [b - 128 for b in raw]
    elif sampwidth == 2:
        max_val = 32768.0
        samples = struct.unpack(f"<{total_samples}h", raw)
    elif sampwidth == 3:
        max_val = 8388608.0
        samples = []
        for i in range(0, len(raw), 3):
            b0, b1, b2 = raw[i], raw[i + 1], raw[i + 2]
            val = b0 | (b1 << 8) | (b2 << 16)
            if val & 0x800000:
                val -= 0x1000000
            samples.append(val)
    elif sampwidth == 4:
        max_val = 2147483648.0
        samples = struct.unpack(f"<{total_samples}i", raw)
    else:
        raise ValueError(f"Unsupported PCM sample width: {sampwidth * 8}-bit")

    peak = 0
    sum_sq = 0.0
    for s in samples:
        a = abs(s)
        if a > peak:
            peak = a
        norm = s / max_val
        sum_sq += norm * norm

    peak_norm = peak / max_val
    rms_norm = math.sqrt(sum_sq / max(1, len(samples)))
    peak_db = 20.0 * math.log10(peak_norm) if peak_norm > 0 else float("-inf")
    rms_db = 20.0 * math.log10(rms_norm) if rms_norm > 0 else float("-inf")
    duration = nframes / float(framerate)

    return {
        "rate": framerate,
        "channels": channels,
        "bits": sampwidth * 8,
        "duration": duration,
        "peak_db": peak_db,
        "rms_db": rms_db,
    }


def audit_audio(root: Path):
    manifest_path = root / "Tools" / "shift_audio.sha256"
    audio_dir = root / "Assets" / "Resources" / "Audio"
    errors = []
    rows = []

    if not manifest_path.is_file():
        return {"rows": [], "errors": [f"Missing manifest: {manifest_path}"]}
    if not audio_dir.is_dir():
        return {"rows": [], "errors": [f"Missing audio directory: {audio_dir}"]}

    manifest_entries = {}
    for line_no, line in enumerate(manifest_path.read_text(encoding="utf-8").splitlines(), 1):
        stripped = line.strip()
        if not stripped:
            continue
        parts = stripped.split(maxsplit=1)
        if len(parts) != 2:
            errors.append(f"Malformed manifest line {line_no}: {stripped}")
            continue
        digest, filename = parts[0].lower(), parts[1].strip()
        if filename in manifest_entries:
            errors.append(f"Duplicate manifest entry: {filename}")
        manifest_entries[filename] = digest

    if len(manifest_entries) != EXPECTED_COUNT:
        errors.append(
            f"Expected {EXPECTED_COUNT} manifest entries, found {len(manifest_entries)}."
        )

    actual_wavs = sorted(p.name for p in audio_dir.glob("*.wav"))
    extra_wavs = sorted(set(actual_wavs) - set(manifest_entries))
    for extra in extra_wavs:
        errors.append(f"Unlisted WAV file in Assets/Resources/Audio: {extra}")

    for filename in sorted(manifest_entries):
        expected_sha = manifest_entries[filename]
        wav_path = audio_dir / filename
        if not wav_path.is_file():
            errors.append(f"Missing WAV file listed in manifest: {filename}")
            rows.append(
                {
                    "file": filename,
                    "sha_ok": False,
                    "rate": 0,
                    "channels": 0,
                    "bits": 0,
                    "duration": 0.0,
                    "peak_db": float("-inf"),
                    "rms_db": float("-inf"),
                    "status": "MISSING",
                }
            )
            continue

        actual_sha = sha256_file(wav_path)
        sha_ok = actual_sha == expected_sha
        if not sha_ok:
            errors.append(f"{filename}: SHA-256 mismatch (expected {expected_sha[:12]}..., got {actual_sha[:12]}...)")

        try:
            info = analyze_wav(wav_path)
        except ValueError as exc:
            errors.append(f"{filename}: {exc}")
            rows.append(
                {
                    "file": filename,
                    "sha_ok": sha_ok,
                    "rate": 0,
                    "channels": 0,
                    "bits": 0,
                    "duration": 0.0,
                    "peak_db": float("-inf"),
                    "rms_db": float("-inf"),
                    "status": "INVALID",
                }
            )
            continue

        silent = info["rms_db"] <= MIN_RMS_DBFS
        if silent:
            errors.append(f"{filename}: RMS {info['rms_db']:.1f} dBFS is at or below silence floor ({MIN_RMS_DBFS} dBFS)")

        status = "OK" if (sha_ok and not silent) else "FAIL"
        rows.append(
            {
                "file": filename,
                "sha_ok": sha_ok,
                "rate": info["rate"],
                "channels": info["channels"],
                "bits": info["bits"],
                "duration": info["duration"],
                "peak_db": info["peak_db"],
                "rms_db": info["rms_db"],
                "status": status,
            }
        )

    return {"rows": rows, "errors": errors}


def fmt_db(val: float) -> str:
    return "-inf" if math.isinf(val) else f"{val:.1f}"


def format_plain(result):
    lines = ["Campus Rush Audio Quality & Checksum Audit", "=" * 42]
    for r in result["rows"]:
        lines.append(
            f"  {r['file']:<22} {r['rate']:>5}Hz {r['channels']}ch {r['bits']:>2}b "
            f"{r['duration']:>6.2f}s  peak={fmt_db(r['peak_db']):>6}dB  "
            f"rms={fmt_db(r['rms_db']):>6}dB  sha={'OK' if r['sha_ok'] else 'BAD'}  [{r['status']}]"
        )
    lines.append(f"Total WAV clips audited: {len(result['rows'])} | Errors: {len(result['errors'])}")
    return "\n".join(lines)


def format_markdown(result):
    lines = [
        "| File | Rate (Hz) | Ch | Bits | Duration (s) | Peak (dBFS) | RMS (dBFS) | SHA-256 | Status |",
        "| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |",
    ]
    for r in result["rows"]:
        lines.append(
            f"| `{r['file']}` | {r['rate']} | {r['channels']} | {r['bits']} | "
            f"{r['duration']:.2f} | {fmt_db(r['peak_db'])} | {fmt_db(r['rms_db'])} | "
            f"{'OK' if r['sha_ok'] else 'BAD'} | {r['status']} |"
        )
    return "\n".join(lines)


def main(argv=None):
    parser = argparse.ArgumentParser(
        description="Verify Campus Rush WAV checksums, PCM format, and loudness."
    )
    parser.add_argument(
        "--markdown",
        action="store_true",
        help="Print the audit summary as a Markdown table.",
    )
    parser.add_argument(
        "--strict",
        action="store_true",
        help="Exit non-zero if any checksum, format, or loudness check fails.",
    )
    args = parser.parse_args(argv)

    result = audit_audio(ROOT)
    if args.markdown:
        print(format_markdown(result))
    else:
        print(format_plain(result))

    if args.strict:
        if result["errors"]:
            for err in result["errors"]:
                print(f"ERROR: {err}", file=sys.stderr)
            return 1
        print("STRICT AUDIO AUDIT PASSED")

    return 0


if __name__ == "__main__":
    sys.exit(main())
