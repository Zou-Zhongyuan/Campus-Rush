"""Audit Campus Rush 2D visual assets, PNG headers, Unity .meta GUIDs, and credits.

Pure Python 3 standard library CLI (no Pillow required). Run from any directory:
    python3 Tools/audit_visual_assets.py [--markdown] [--strict]
"""

import argparse
import json
from pathlib import Path
import re
import struct
import sys

ROOT = Path(__file__).resolve().parents[1]
CAMPUS_DIR = "Assets/Art/Campus"

SCAN_DIRS = (
    CAMPUS_DIR,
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


def audit_placement(campus: Path, png_sizes, errors):
    """Match Placement.json to the sprites and half-open crops used by CampusPrefabs."""
    label = f"{CAMPUS_DIR}/Placement.json"
    try:
        data = json.loads((campus / "Placement.json").read_text(encoding="utf-8"))
    except (OSError, ValueError) as exc:
        errors.append(f"{label}: {exc}")
        return 0

    parts = data.get("parts") if isinstance(data, dict) else None
    if not isinstance(parts, list) or not parts:
        errors.append(f"{label}: expected a non-empty parts array")
        return 0
    width, height = data.get("width"), data.get("height")
    if any(type(n) is not int or n <= 0 for n in (width, height)):
        errors.append(f"{label}: invalid canvas dimensions")
        return 0

    remaining = png_sizes.copy()
    for i, part in enumerate(parts):
        name = part.get("file") if isinstance(part, dict) else None
        if not isinstance(name, str) or name not in remaining:
            errors.append(f"{label}: parts[{i}] missing, invalid or duplicate PNG: {name!r}")
            continue
        size = remaining.pop(name)
        bounds = [part.get(k) for k in ("x0", "y0", "x1", "y1")]
        x0, y0, x1, y1 = bounds
        if not (
            all(type(n) is int for n in bounds)
            and 0 <= x0 < x1 <= width and 0 <= y0 < y1 <= height
            and size == (x1 - x0, y1 - y0)
            and part.get("ax") == (x0 + x1) / 2 and part.get("ay") == y1
        ):
            errors.append(f"{label}: invalid crop or bottom-center anchor for {name}")
    for name in remaining:
        errors.append(f"{label}: unlisted PNG: {name}")
    return len(parts)


def audit_repository(root: Path):
    dir_rows = []
    errors = []
    warnings = []
    seen_guids = {}
    png_details = []
    placement_count = 0

    credits_path = root / "Assets" / "ASSET_CREDITS.md"
    credits_ok = credits_path.is_file()
    if not credits_ok:
        errors.append("Missing required credits file: Assets/ASSET_CREDITS.md")

    for rel_dir in SCAN_DIRS:
        target = root / rel_dir
        if not target.is_dir():
            issues = errors if rel_dir == CAMPUS_DIR else warnings
            issues.append(f"Directory not present in checkout: {rel_dir}")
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

        previous_errors = len(errors)
        png_count = 0
        bad_pngs = 0
        meta_issues = 0
        paths = list(target.rglob("*"))
        assets = {p for p in paths if p.is_file() and p.suffix.lower() in TRACKED_EXTS}
        if rel_dir == CAMPUS_DIR:
            # Unity assigns GUIDs to the folders and Placement.json as well as sprites.
            assets.update((target, target / "Placement.json"))
            assets.update(p for p in paths if p.is_dir())
            for meta in (p for p in paths if p.suffix == ".meta"):
                owner = meta.with_suffix("")
                if owner.exists():
                    assets.add(owner)
                else:
                    meta_issues += 1
                    errors.append(f"{meta.relative_to(root)}: orphan .meta")
            png_sizes = {}

        for asset in sorted(assets):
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
                    if rel_dir == CAMPUS_DIR:
                        if ctype != 6:
                            raise ValueError("Expected an RGBA campus sprite")
                        png_sizes[asset.relative_to(target).as_posix()] = (w, h)
                    png_details.append((rel_asset, w, h, depth, ctype))
                except (OSError, ValueError) as exc:
                    bad_pngs += 1
                    errors.append(f"{rel_asset}: {exc}")

        if rel_dir == CAMPUS_DIR:
            placement_count = audit_placement(target, png_sizes, errors)

        dir_rows.append(
            {
                "dir": rel_dir,
                "status": "ok" if len(errors) == previous_errors else "failed",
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
        "placement_count": placement_count,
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
    lines.append(f"Campus Placement.json entries: {result['placement_count']}")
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
    lines.append(f"- Campus `Placement.json` entries: **{result['placement_count']}**")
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
        help="Exit non-zero if any PNG, placement, .meta GUID, or credits check fails.",
    )
    args = parser.parse_args(argv)

    result = audit_repository(ROOT)
    if args.markdown:
        print(format_markdown(result))
    else:
        print(format_plain(result))

    for err in result["errors"]:
        print(f"ERROR: {err}", file=sys.stderr)
    if args.strict:
        if result["errors"]:
            return 1
        print("STRICT VISUAL AUDIT PASSED")

    return 0


if __name__ == "__main__":
    sys.exit(main())
