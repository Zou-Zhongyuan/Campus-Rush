#!/usr/bin/env python3
"""Audit Campus Rush EN/ZH localization mirror, keys, placeholders, and length ratios."""

from __future__ import annotations

import argparse
import json
import re
import sys
from dataclasses import dataclass, field
from pathlib import Path
from typing import Dict, List, Optional, Set, Tuple

PLACEHOLDER_RE = re.compile(r"\{(\d+)(?:[^}]*)\}")


@dataclass
class AuditResult:
    total_en: int = 0
    total_zh: int = 0
    placeholder_keys: int = 0
    mirror_identical: bool = False
    errors: List[str] = field(default_factory=list)
    warnings: List[str] = field(default_factory=list)
    ratios: List[Tuple[float, str, int, int]] = field(default_factory=list)

    @property
    def ok(self) -> bool:
        return not self.errors


def check_braces_balanced(text: str) -> Optional[str]:
    stripped = text.replace("{{", "").replace("}}", "")
    depth = 0
    for ch in stripped:
        if ch == "{":
            depth += 1
            if depth > 1:
                return "nested '{'"
        elif ch == "}":
            depth -= 1
            if depth < 0:
                return "unmatched '}'"
    if depth != 0:
        return "unclosed '{'"
    return None


def extract_placeholder_indices(text: str) -> Set[int]:
    stripped = text.replace("{{", "").replace("}}", "")
    return {int(match.group(1)) for match in PLACEHOLDER_RE.finditer(stripped)}


def parse_language_table(
    lang: str, entries: object, errors: List[str]
) -> Dict[str, str]:
    if not isinstance(entries, list) or not entries:
        errors.append(f"Language table '{lang}' is missing or empty.")
        return {}

    table: Dict[str, str] = {}
    for idx, item in enumerate(entries):
        if not isinstance(item, dict):
            errors.append(f"Entry #{idx} in '{lang}' is not a JSON object.")
            continue
        key = item.get("key")
        value = item.get("value")
        if not isinstance(key, str) or not key.strip():
            errors.append(f"Empty or non-string key in '{lang}' at index {idx}.")
            continue
        if not isinstance(value, str) or not value.strip():
            errors.append(f"Empty or non-string value in '{lang}' for key '{key}'.")
            continue
        if key in table:
            errors.append(f"Duplicate key in '{lang}': '{key}'.")
            continue
        table[key] = value
    return table


def run_audit(repo_root: Path) -> AuditResult:
    result = AuditResult()
    data_path = repo_root / "Assets" / "Data" / "Localization_EN_ZH.json"
    res_path = repo_root / "Assets" / "Resources" / "Localization_EN_ZH.json"

    if not data_path.is_file():
        result.errors.append(f"Missing source catalog: {data_path}")
        return result
    if not res_path.is_file():
        result.errors.append(f"Missing runtime mirror: {res_path}")
        return result

    data_bytes = data_path.read_bytes()
    res_bytes = res_path.read_bytes()
    result.mirror_identical = data_bytes == res_bytes
    if not result.mirror_identical:
        result.errors.append(
            "Byte mismatch between Assets/Data/Localization_EN_ZH.json and "
            "Assets/Resources/Localization_EN_ZH.json."
        )

    try:
        catalog = json.loads(data_bytes.decode("utf-8"))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        result.errors.append(f"Invalid UTF-8/JSON in source catalog: {exc}")
        return result

    if not isinstance(catalog, dict):
        result.errors.append("Root JSON value must be an object with 'en' and 'zh' arrays.")
        return result

    en_table = parse_language_table("en", catalog.get("en"), result.errors)
    zh_table = parse_language_table("zh", catalog.get("zh"), result.errors)
    result.total_en = len(en_table)
    result.total_zh = len(zh_table)

    en_keys = set(en_table.keys())
    zh_keys = set(zh_table.keys())
    missing_in_zh = sorted(en_keys - zh_keys)
    missing_in_en = sorted(zh_keys - en_keys)
    for key in missing_in_zh:
        result.errors.append(f"Key missing in 'zh': '{key}'.")
    for key in missing_in_en:
        result.errors.append(f"Key missing in 'en': '{key}'.")

    common_keys = sorted(en_keys & zh_keys)
    for key in common_keys:
        en_val = en_table[key]
        zh_val = zh_table[key]

        en_brace_err = check_braces_balanced(en_val)
        if en_brace_err:
            result.errors.append(f"Unbalanced braces in 'en' for key '{key}': {en_brace_err}.")
        zh_brace_err = check_braces_balanced(zh_val)
        if zh_brace_err:
            result.errors.append(f"Unbalanced braces in 'zh' for key '{key}': {zh_brace_err}.")

        if not en_brace_err and not zh_brace_err:
            en_idx = extract_placeholder_indices(en_val)
            zh_idx = extract_placeholder_indices(zh_val)
            if en_idx or zh_idx:
                result.placeholder_keys += 1
            if en_idx != zh_idx:
                result.errors.append(
                    f"Placeholder index mismatch for key '{key}': "
                    f"en={sorted(en_idx)} vs zh={sorted(zh_idx)}."
                )

        en_len = len(en_val.strip())
        zh_len = len(zh_val.strip())
        if en_len > 0:
            ratio = zh_len / en_len
            result.ratios.append((ratio, key, en_len, zh_len))
            if (en_len >= 12 and ratio > 1.35) or (en_len >= 6 and ratio > 2.0):
                result.warnings.append(
                    f"Length outlier (zh/en={ratio:.2f}, en={en_len}, zh={zh_len}): '{key}'"
                )

    return result


def format_plain(result: AuditResult) -> str:
    lines: List[str] = []
    status = "PASS" if result.ok else "FAIL"
    lines.append(f"Localization Audit: {status}")
    lines.append(f"  Mirror byte-identical : {'yes' if result.mirror_identical else 'no'}")
    lines.append(f"  EN / ZH entry counts  : {result.total_en} / {result.total_zh}")
    lines.append(f"  Keys with placeholders: {result.placeholder_keys}")

    if result.ratios:
        vals = [r[0] for r in result.ratios]
        avg_ratio = sum(vals) / len(vals)
        max_entry = max(result.ratios, key=lambda x: x[0])
        min_entry = min(result.ratios, key=lambda x: x[0])
        lines.append(
            f"  ZH/EN length ratio    : avg={avg_ratio:.2f}, "
            f"min={min_entry[0]:.2f}, max={max_entry[0]:.2f}"
        )

    lines.append(f"  Errors                : {len(result.errors)}")
    lines.append(f"  Length warnings       : {len(result.warnings)}")

    if result.errors:
        lines.append("\nErrors:")
        for err in result.errors:
            lines.append(f"  - {err}")

    if result.warnings:
        lines.append("\nLength warnings (informational):")
        for warn in result.warnings:
            lines.append(f"  - {warn}")

    return "\n".join(lines)


def format_markdown(result: AuditResult) -> str:
    status = "PASS" if result.ok else "FAIL"
    avg_str = "n/a"
    range_str = "n/a"
    if result.ratios:
        vals = [r[0] for r in result.ratios]
        avg_str = f"{sum(vals) / len(vals):.2f}"
        range_str = f"{min(vals):.2f} - {max(vals):.2f}"

    lines = [
        "## Localization Placeholder & Mirror Audit",
        "",
        "| Metric | Value |",
        "| --- | --- |",
        f"| Status | **{status}** |",
        f"| Data/Resources Mirror | {'Byte-identical' if result.mirror_identical else 'Mismatch'} |",
        f"| EN / ZH Keys | {result.total_en} / {result.total_zh} |",
        f"| Keys with C# Placeholders | {result.placeholder_keys} |",
        f"| ZH/EN Length Ratio (avg / range) | {avg_str} / {range_str} |",
        f"| Errors | {len(result.errors)} |",
        f"| Length Warnings | {len(result.warnings)} |",
    ]

    if result.errors:
        lines.append("")
        lines.append("### Errors")
        for err in result.errors:
            lines.append(f"- {err}")

    if result.warnings:
        lines.append("")
        lines.append("### Length Ratio Warnings (Informational)")
        for warn in result.warnings:
            lines.append(f"- {warn}")

    return "\n".join(lines)


def main(argv: Optional[List[str]] = None) -> int:
    parser = argparse.ArgumentParser(
        description="Validate Campus Rush EN/ZH localization catalog and placeholder consistency."
    )
    parser.add_argument(
        "--markdown",
        action="store_true",
        help="Output the audit report as a Markdown table.",
    )
    parser.add_argument(
        "--strict",
        action="store_true",
        help="Exit with non-zero status if any mirror, key, brace, or placeholder error is found.",
    )
    parser.add_argument(
        "--root",
        type=Path,
        default=None,
        help="Optional repository root override (defaults to parent of Tools/).",
    )
    args = parser.parse_args(argv)

    repo_root = args.root.resolve() if args.root else Path(__file__).resolve().parents[1]
    result = run_audit(repo_root)

    if args.markdown:
        print(format_markdown(result))
    else:
        print(format_plain(result))

    if args.strict and not result.ok:
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
