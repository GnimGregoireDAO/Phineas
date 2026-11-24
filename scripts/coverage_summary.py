#!/usr/bin/env python3
"""Summarizes Cobertura coverage for the given assemblies (by package name).

Usage:
    python3 scripts/coverage_summary.py TestResults Phineas.Application Phineas.Domain [--fail-under 70]

Without --fail-under the exit code is always 0 and a shortfall is only reported.
With --fail-under N the script exits with 1 when the combined line coverage is below N.
"""

from __future__ import annotations

import glob
import os
import sys
import xml.etree.ElementTree as ET

TARGET_FALLBACK = 70.0


def find_latest_report(results_directory: str) -> str | None:
    reports = sorted(
        glob.glob(f"{results_directory}/**/coverage.cobertura.xml", recursive=True),
        key=os.path.getmtime,
        reverse=True,
    )

    return reports[0] if reports else None


def assembly_coverage(report: ET.Element, package_name: str) -> tuple[int, int]:
    packages = report.find("packages")
    if packages is None:
        return 0, 0

    for package in packages:
        if package.get("name") != package_name:
            continue

        total = 0
        covered = 0

        classes = package.find("classes")
        for class_entry in classes if classes is not None else []:
            lines = class_entry.find("lines")
            for line in lines if lines is not None else []:
                total += 1
                if int(line.get("hits", "0")) > 0:
                    covered += 1

        return covered, total

    return 0, 0


def parse_arguments(arguments: list[str]) -> tuple[list[str], float | None]:
    remaining: list[str] = []
    fail_under: float | None = None
    index = 0

    while index < len(arguments):
        if arguments[index] == "--fail-under" and index + 1 < len(arguments):
            fail_under = float(arguments[index + 1])
            index += 2
            continue

        remaining.append(arguments[index])
        index += 1

    return remaining, fail_under


def main() -> int:
    arguments, fail_under = parse_arguments(sys.argv[1:])

    if len(arguments) < 2:
        print(__doc__)
        return 0

    results_directory = arguments[0]
    packages = arguments[1:]
    report_path = find_latest_report(results_directory)

    if report_path is None:
        print(f"No coverage.cobertura.xml found under {results_directory}")
        return 1 if fail_under is not None else 0

    report = ET.parse(report_path).getroot()
    minimum = fail_under if fail_under is not None else TARGET_FALLBACK
    covered_total = 0
    line_total = 0

    for package in packages:
        covered, total = assembly_coverage(report, package)
        covered_total += covered
        line_total += total
        percentage = (covered / total * 100) if total else 0.0
        print(f"{package}: {percentage:.1f}% ({covered}/{total} lines)")

    overall = (covered_total / line_total * 100) if line_total else 0.0
    print(f"combined: {overall:.1f}% ({covered_total}/{line_total} lines)")
    print(f"target: {minimum:.0f}%")

    if overall + 0.0001 < minimum:
        if fail_under is not None:
            print(f"ERROR: coverage is below the {minimum:.0f}% threshold.")
            return 1

        print(
            f"WARNING: coverage is below the {minimum:.0f}% target - "
            "record the gap and open a follow-up issue."
        )

    return 0


if __name__ == "__main__":
    sys.exit(main())