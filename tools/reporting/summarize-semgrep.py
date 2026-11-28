"""Append Semgrep JSON findings to the GitHub Actions job summary."""

import json
import os
import sys
from pathlib import Path

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")


def cell(value: object) -> str:
    return str(value or "").replace("|", "\\|").replace("\r", " ").replace("\n", " ")


def main() -> int:
    report_path = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("artifacts/semgrep-results.json")
    try:
        report = json.loads(report_path.read_text(encoding="utf-8"))
        findings = report.get("results", [])
        errors = sum(item.get("extra", {}).get("severity", "").upper() == "ERROR" for item in findings)
        warnings = sum(item.get("extra", {}).get("severity", "").upper() == "WARNING" for item in findings)
        lines = [
            "## Semgrep static analysis results",
            "",
            f"**Totals:** {'✅' if not findings else '❌'} {len(findings)} findings ({errors} errors, {warnings} warnings).",
            "",
        ]
        if findings:
            lines.extend(["| Severity | Rule | Location | Finding |", "|---|---|---|---|"])
            for item in findings:
                severity = item.get("extra", {}).get("severity", "INFO").upper()
                icon = "❌" if severity == "ERROR" else "⚠️" if severity == "WARNING" else "ℹ️"
                location = f"{item.get('path', '')}:{item.get('start', {}).get('line', '')}"
                lines.append(
                    f"| {icon} {cell(severity)} | {cell(item.get('check_id'))} | "
                    f"{cell(location)} | {cell(item.get('extra', {}).get('message'))} |"
                )
        else:
            lines.extend(["✅ No Semgrep findings.", ""])
    except (OSError, json.JSONDecodeError) as error:
        lines = ["## Semgrep static analysis results", "", f"No Semgrep JSON report was produced ({cell(error)}).", ""]

    output = "\n".join(lines) + "\n"
    summary_path = os.environ.get("GITHUB_STEP_SUMMARY")
    if summary_path:
        with Path(summary_path).open("a", encoding="utf-8") as summary:
            summary.write(output)
    else:
        print(output, end="")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
