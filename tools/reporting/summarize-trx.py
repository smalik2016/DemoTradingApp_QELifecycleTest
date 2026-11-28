"""Append individual .NET TRX test results to the GitHub Actions job summary."""

from pathlib import Path
import os
import sys
import xml.etree.ElementTree as ET

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")


def markdown_cell(value: str) -> str:
    return value.replace("|", "\\|").replace("\r", " ").replace("\n", " ")


def status_label(value: str) -> str:
    normalized = value.lower()
    if normalized == "passed":
        return "✅ Passed"
    if normalized in {"failed", "error", "timeout", "aborted"}:
        return f"❌ {value}"
    if normalized in {"notexecuted", "inconclusive", "notrunnable"}:
        return f"⚪ {value}"
    return value


def main() -> int:
    result_dir = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("artifacts/dotnet-tests")
    files = sorted(result_dir.glob("*.trx"))
    lines = ["## .NET unit test results", ""]

    if not files:
        lines.extend(["No TRX result file was produced.", ""])
    else:
        for result_file in files:
            root = ET.parse(result_file).getroot()
            counters = root.find(".//{*}Counters")
            if counters is not None:
                lines.append(
                    f"**Totals:** ✅ {counters.get('passed', '0')} passed, "
                    f"❌ {counters.get('failed', '0')} failed, "
                    f"⚪ {counters.get('notExecuted', '0')} skipped."
                )
                lines.append("")
            lines.extend(["| Result | Test | Duration |", "|---|---|---:|"])
            results = root.findall(".//{*}UnitTestResult")
            if not results:
                lines.append("| — | No individual test results found | — |")
            for result in results:
                lines.append(
                    f"| {markdown_cell(status_label(result.get('outcome', 'Unknown')))} "
                    f"| {markdown_cell(result.get('testName', 'Unnamed test'))} "
                    f"| {markdown_cell(result.get('duration', ''))} |"
                )
            lines.append("")

    summary_path = os.environ.get("GITHUB_STEP_SUMMARY")
    output = "\n".join(lines) + "\n"
    if summary_path:
        with Path(summary_path).open("a", encoding="utf-8") as summary:
            summary.write(output)
    else:
        print(output, end="")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
