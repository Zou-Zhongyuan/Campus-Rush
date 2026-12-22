"""Analyze Campus Rush shift pacing, wave distribution, and hazard overlaps.

Run from any working directory inside or outside the repository:
    python3 Tools/analyze_level_pacing.py [--markdown] [--strict]
"""

import argparse
from collections import Counter
import csv
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
DATA_DIR = ROOT / "Assets" / "Data"

HAZARD_WINDOWS = {
    "2": ("Class-Change Crowd", 28, 48),
    "3": ("Lake Bridge Congestion", 56, 78),
}


def load_data(data_dir: Path):
    config_path = data_dir / "ShiftsConfig.json"
    schedule_path = data_dir / "OrderSchedule.csv"

    with config_path.open("r", encoding="utf-8") as fh:
        shifts = json.load(fh)["shifts"]

    orders_by_shift = {}
    with schedule_path.open("r", encoding="utf-8", newline="") as fh:
        for row in csv.DictReader(fh):
            level_id = row["Level"].strip()
            orders_by_shift.setdefault(level_id, []).append(
                {
                    "order": int(row["Order"]),
                    "release": int(row["Release (s)"]),
                    "pickup": row["Pickup"].strip(),
                    "dropoff": row["Drop-off"].strip(),
                    "fee": int(row["Fee (RM)"]),
                    "deadline": int(row["Deadline (s)"]),
                }
            )

    return shifts, orders_by_shift


def analyze_shifts(shifts, orders_by_shift):
    metrics = []
    for shift in shifts:
        sid = shift["id"]
        rows = orders_by_shift.get(sid, [])
        windows = [r["deadline"] - r["release"] for r in rows]
        total_fee = sum(r["fee"] for r in rows)
        limit_sec = int(shift["limit"])
        rm_per_min = total_fee / (limit_sec / 60.0) if limit_sec > 0 else 0.0
        min_window = min(windows) if windows else 0
        avg_window = (sum(windows) / len(windows)) if windows else 0.0

        wave_counts = Counter(r["release"] for r in rows)
        wave_dist = ", ".join(
            f"{t}s:{wave_counts[t]}" for t in sorted(wave_counts)
        )

        hazard_label = "-"
        hazard_overlaps = 0
        if sid in HAZARD_WINDOWS:
            h_name, h_start, h_end = HAZARD_WINDOWS[sid]
            hazard_overlaps = sum(
                1 for r in rows if r["release"] < h_end and r["deadline"] > h_start
            )
            hazard_label = f"{h_name} ({h_start}-{h_end}s): {hazard_overlaps}"

        metrics.append(
            {
                "id": sid,
                "name": shift["name"],
                "count": len(rows),
                "expected_count": int(shift["count"]),
                "limit": limit_sec,
                "stars": [int(s) for s in shift["stars"]],
                "total_fee": total_fee,
                "rm_per_min": rm_per_min,
                "min_window": min_window,
                "avg_window": avg_window,
                "wave_dist": wave_dist,
                "hazard_overlaps": hazard_overlaps,
                "hazard_label": hazard_label,
                "rows": rows,
            }
        )
    return metrics


def validate_strict(metrics):
    errors = []
    by_id = {m["id"]: m for m in metrics}

    for expected_id in ("1", "2", "3", "S1", "S2"):
        if expected_id not in by_id:
            errors.append(f"Missing required shift '{expected_id}'.")

    for m in metrics:
        sid = m["id"]
        if m["count"] != m["expected_count"]:
            errors.append(
                f"Shift {sid}: order count {m['count']} != config count {m['expected_count']}."
            )

        stars = m["stars"]
        if len(stars) != 3 or not (0 < stars[0] < stars[1] < stars[2] <= m["total_fee"]):
            errors.append(
                f"Shift {sid}: invalid star thresholds {stars} for total fee RM {m['total_fee']}."
            )

        order_ids = [r["order"] for r in m["rows"]]
        if order_ids != list(range(1, m["count"] + 1)):
            errors.append(f"Shift {sid}: order numbers are not sequential 1..{m['count']}.")

        for r in m["rows"]:
            if not (0 <= r["release"] < r["deadline"] <= m["limit"]):
                errors.append(
                    f"Shift {sid} order #{r['order']}: invalid window {r['release']}..{r['deadline']} (limit {m['limit']})."
                )
            if r["pickup"] == r["dropoff"]:
                errors.append(
                    f"Shift {sid} order #{r['order']}: pickup equals drop-off ({r['pickup']})."
                )

    if all(k in by_id for k in ("1", "2", "3")):
        s1, s2, s3 = by_id["1"], by_id["2"], by_id["3"]
        if not (s1["limit"] < s2["limit"] < s3["limit"]):
            errors.append(
                f"Main shift time limits should progress L1 < L2 < L3 (got {s1['limit']}, {s2['limit']}, {s3['limit']})."
            )
        if not (s1["stars"][2] < s2["stars"][2] < s3["stars"][2]):
            errors.append(
                f"Main shift 3-star targets should progress L1 < L2 < L3 (got {s1['stars'][2]}, {s2['stars'][2]}, {s3['stars'][2]})."
            )
        if not (s1["total_fee"] < s2["total_fee"] < s3["total_fee"]):
            errors.append(
                f"Main shift total fees should progress L1 < L2 < L3 (got {s1['total_fee']}, {s2['total_fee']}, {s3['total_fee']})."
            )
        if s2["hazard_overlaps"] == 0:
            errors.append("Shift 2 should have orders overlapping the 28-48s crowd window.")
        if s3["hazard_overlaps"] == 0:
            errors.append("Shift 3 should have orders overlapping the 56-78s bridge window.")

    return errors


def format_plain(metrics):
    lines = ["Campus Rush Level Pacing Summary", "=" * 34]
    for m in metrics:
        stars_str = "/".join(str(s) for s in m["stars"])
        lines.append(
            f"[{m['id']}] {m['name']} | {m['count']} orders | {m['limit']}s | "
            f"RM {m['total_fee']} (stars {stars_str}) | {m['rm_per_min']:.1f} RM/min | "
            f"window min/avg {m['min_window']}s/{m['avg_window']:.1f}s"
        )
        lines.append(f"    Waves: {m['wave_dist']} | Hazard overlap: {m['hazard_label']}")
    return "\n".join(lines)


def format_markdown(metrics):
    lines = [
        "| Shift | Name | Orders | Limit (s) | Total (RM) | Stars (1/2/3) | RM/min | Min/Avg Window (s) | Waves (release:count) | Hazard Overlap |",
        "| --- | --- | ---: | ---: | ---: | --- | ---: | --- | --- | --- |",
    ]
    for m in metrics:
        stars_str = "/".join(str(s) for s in m["stars"])
        lines.append(
            f"| {m['id']} | {m['name']} | {m['count']} | {m['limit']} | {m['total_fee']} | "
            f"{stars_str} | {m['rm_per_min']:.1f} | {m['min_window']} / {m['avg_window']:.1f} | "
            f"{m['wave_dist']} | {m['hazard_label']} |"
        )
    return "\n".join(lines)


def main(argv=None):
    parser = argparse.ArgumentParser(
        description="Analyze Campus Rush shift pacing and dynamic hazard overlaps."
    )
    parser.add_argument(
        "--markdown",
        action="store_true",
        help="Print the pacing summary as a Markdown table.",
    )
    parser.add_argument(
        "--strict",
        action="store_true",
        help="Exit non-zero if shift progression or threshold contracts fail.",
    )
    args = parser.parse_args(argv)

    shifts, orders_by_shift = load_data(DATA_DIR)
    metrics = analyze_shifts(shifts, orders_by_shift)

    if args.markdown:
        print(format_markdown(metrics))
    else:
        print(format_plain(metrics))

    if args.strict:
        errors = validate_strict(metrics)
        if errors:
            for err in errors:
                print(f"ERROR: {err}", file=sys.stderr)
            return 1
        print("STRICT CHECK PASSED")

    return 0


if __name__ == "__main__":
    sys.exit(main())
