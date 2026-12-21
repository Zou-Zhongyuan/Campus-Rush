"""Audit Campus Rush 2D visual assets, PNG headers, Unity .meta GUIDs, and credits.

Pure Python 3 standard library CLI (no Pillow required). Run from any directory:
    python3 Tools/audit_visual_assets.py [--markdown] [--strict]
"""

import argparse
from pathlib import Path
import re
import struct
import sys

ROOT = Path(__file__).resolve().parents[1]

SCAN_DIRS = (
    "Assets/Resources/UiArt",
    "Assets/Resources/CampusArt",
    "Assets/Sprites/KenneyTinyCity",
    "Assets/Animations",
    "Assets/Prefabs",
)

TRACKED_EXTS = {".png", ".prefab", ".anim", ".controller"}
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})\s*$", re.MULTILINE)


def parse_png_ihdr(path: Path):
    """Return (width, height, bit_depth, color_type) or raise ValueError."""
    with path.open("rb") as fh:
        header = fh.read(33)

    if len(header) < 33 or header[:8] != PNG_SIGNATURE:
        raise ValueError("Invalid PNG magic header")

    chunk_len, chunk_type = struct.unpack(">I4s", header[8:16])
    if chunk_len != 13 or chunk_type != b"IHDR":
        raise ValueError("Missing or malformed IHDR chunk")

    width, height, bit_depth, color_type, comp, filt, interlace = struct.unpack(
        ">IIBBBBB", header[16:29]
    )
    if width <= 0 or height <= 0:
        raise ValueError(f"Non-positive PNG dimensions ({width}x{height})")
    if comp != 0 or filt != 0 or interlace not in (0, 1):
        raise ValueError("Unsupported PNG IHDR compression/filter/interlace flags")

    return width, height, bit_depth, color_type


def read_meta_guid(asset_path: Path):
    meta_path = Path(str(asset_path) + ".meta")
    if not meta_path.is_file():
        return None, "missing .meta"

    text = meta_path.read_text(encoding="utf-8", errors="replace")
    match = GUID_RE.search(text)
    if not match:
        return None, "invalid or missing 32-hex lowercase guid"
    return match.group(1), None


def audit_repository(root: Path):
    dir_rows = []
    errors = []
    warnings = []
    seen_guids = {}
    png_details = []

    credits_path = root / "Assets" / "ASSET_CREDITS.md"
    credits_ok = credits_path.is_file()
    if not credits_ok:
        errors.append("Missing required credits file: Assets/ASSET_CREDITS.md")

    for rel_dir in SCAN_DIRS:
        target = root / rel_dir
        if not target.is_dir():
            warnings.append(f"Directory not present in checkout: {rel_dir}")
            dir_rows.append(
                {
                    "dir": rel_dir,
                    "status": "missing",
                    "assets": 0,
                    "pngs": 0,
                    "bad_pngs": 0,
                    "meta_issues": 0,
                }
            )
            continue

        assets = sorted(
            p
            for p in target.rglob("*")
            if p.is_file() and p.suffix.lower() in TRACKED_EXTS
        )
        png_count = 0
        bad_pngs = 0
        meta_issues = 0

        for asset in assets:
            rel_asset = asset.relative_to(root).as_posix()
            guid, guid_err = read_meta_guid(asset)
            if guid_err:
                meta_issues += 1
                errors.append(f"{rel_asset}: {guid_err}")
            else:
                if guid in seen_guids:
                    meta_issues += 1
                    errors.append(
                        f"{rel_asset}: duplicate guid {guid} (also used by {seen_guids[guid]})"
                    )
                else:
                    seen_guids[guid] = rel_asset

            if asset.suffix.lower() == ".png":
                png_count += 1
                try:
                    w, h, depth, ctype = parse_png_ihdr(asset)
                    png_details.append((rel_asset, w, h, depth, ctype))
                except ValueError as exc:
                    bad_pngs += 1
                    errors.append(f"{rel_asset}: {exc}")

        dir_rows.append(
            {
                "dir": rel_dir,
                "status": "ok",
                "assets": len(assets),
                "pngs": png_count,
                "bad_pngs": bad_pngs,
                "meta_issues": meta_issues,
            }
        )

    return {
        "credits_ok": credits_ok,
        "dirs": dir_rows,
        "png_details": png_details,
        "unique_guids": len(seen_guids),
        "warnings": warnings,
        "errors": errors,
    }


def format_plain(result):
    lines = ["Campus Rush 2D Visual Asset Audit", "=" * 33]
    lines.append(
        f"Assets/ASSET_CREDITS.md: {'OK' if result['credits_ok'] else 'MISSING'}"
    )
    for row in result["dirs"]:
        lines.append(
            f"  {row['dir']:<32} [{row['status']}] assets={row['assets']} "
            f"pngs={row['pngs']} bad_png={row['bad_pngs']} meta_issues={row['meta_issues']}"
        )
    lines.append(f"Total unique GUIDs checked: {result['unique_guids']}")
    if result["png_details"]:
        largest = max(result["png_details"], key=lambda x: x[1] * x[2])
        lines.append(
            f"Largest PNG: {largest[0]} ({largest[1]}x{largest[2]}, {largest[3]}-bit)"
        )
    for w in result["warnings"]:
        lines.append(f"NOTE: {w}")
    return "\n".join(lines)


def format_markdown(result):
    lines = [
        "| Directory | Status | Tracked Assets | PNGs | Bad PNGs | Meta/GUID Issues |",
        "| --- | --- | ---: | ---: | ---: | ---: |",
    ]
    for row in result["dirs"]:
        lines.append(
            f"| `{row['dir']}` | {row['status']} | {row['assets']} | {row['pngs']} | "
            f"{row['bad_pngs']} | {row['meta_issues']} |"
        )
    lines.append("")
    lines.append(
        f"- `Assets/ASSET_CREDITS.md`: **{'OK' if result['credits_ok'] else 'MISSING'}**"
    )
    lines.append(f"- Unique `.meta` GUIDs verified: **{result['unique_guids']}**")
    for w in result["warnings"]:
        lines.append(f"- Note: {w}")
    return "\n".join(lines)


def main(argv=None):
    parser = argparse.ArgumentParser(
        description="Audit 2D visual assets, PNG headers, and Unity .meta GUIDs."
    )
    parser.add_argument(
        "--markdown",
        action="store_true",
        help="Print the audit summary as a Markdown table.",
    )
    parser.add_argument(
        "--strict",
        action="store_true",
        help="Exit non-zero if any PNG, .meta GUID, or credits check fails.",
    )
    args = parser.parse_args(argv)

    result = audit_repository(ROOT)
    if args.markdown:
        print(format_markdown(result))
    else:
        print(format_plain(result))

    if args.strict:
        if result["errors"]:
            for err in result["errors"]:
                print(f"ERROR: {err}", file=sys.stderr)
            return 1
        print("STRICT VISUAL AUDIT PASSED")

    return 0


if __name__ == "__main__":
    sys.exit(main())
