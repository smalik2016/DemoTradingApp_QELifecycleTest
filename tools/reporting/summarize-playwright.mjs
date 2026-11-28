import { readFile, appendFile } from 'node:fs/promises'

const resultPath = process.argv[2] ?? 'artifacts/playwright-results.json'
const outputPath = process.env.GITHUB_STEP_SUMMARY
const runUrl = process.env.GITHUB_REPOSITORY && process.env.GITHUB_RUN_ID
  ? `${process.env.GITHUB_SERVER_URL ?? 'https://github.com'}/${process.env.GITHUB_REPOSITORY}/actions/runs/${process.env.GITHUB_RUN_ID}`
  : null

function escapeCell(value) {
  return String(value ?? '').replaceAll('|', '\\|').replace(/[\r\n]+/g, ' ')
}

function statusLabel(status) {
  if (status === 'passed') return '✅ Passed'
  if (status === 'failed') return '❌ Failed'
  if (status === 'skipped') return '⚪ Skipped'
  if (status === 'flaky') return '🟡 Flaky'
  return status
}

function collectSuites(suites, rows) {
  for (const suite of suites ?? []) {
    for (const spec of suite.specs ?? []) {
      for (const test of spec.tests ?? []) {
        const latest = test.results?.at(-1)
        const rawStatus = test.status ?? latest?.status ?? 'unknown'
        const status = rawStatus === 'expected' ? 'passed' : rawStatus === 'unexpected' ? 'failed' : rawStatus
        const duration = latest?.duration == null ? '' : `${(latest.duration / 1000).toFixed(2)}s`
        const title = [suite.title, spec.title].filter(Boolean).join(' › ')
        const location = spec.file ? `${spec.file}:${spec.line ?? ''}` : ''
        const hasScreenshot = latest?.attachments?.some(attachment => attachment.name === 'expected-result-screenshot')
        const evidence = hasScreenshot && runUrl ? `[📸 Screenshot artifact](${runUrl})` : hasScreenshot ? '📸 Captured in report artifact' : '—'
        rows.push(`| ${escapeCell(statusLabel(status))} | ${escapeCell(title)} | ${escapeCell(location)} | ${duration} | ${evidence} |`)
      }
    }
    collectSuites(suite.suites, rows)
  }
}

let report
try {
  report = JSON.parse(await readFile(resultPath, 'utf8'))
} catch (error) {
  const message = `## Playwright test results\n\nNo Playwright JSON report was produced (${escapeCell(error.message)}).\n`
  if (outputPath) await appendFile(outputPath, message, 'utf8')
  else process.stdout.write(message)
  process.exitCode = 0
  process.exit()
}

const stats = report.stats ?? {}
const rows = []
collectSuites(report.suites, rows)
const lines = [
  '## Playwright test results',
  '',
  `**Totals:** ✅ ${stats.expected ?? 0} passed, ❌ ${stats.unexpected ?? 0} failed, 🟡 ${stats.flaky ?? 0} flaky, ⚪ ${stats.skipped ?? 0} skipped.`,
  '',
  '| Result | Test | Location | Duration | Evidence |',
  '|---|---|---|---:|---|',
  ...(rows.length ? rows : ['| — | No individual test results found | — | — | — |']),
  '',
  runUrl ? `Download the screenshots and HTML report from the **Artifacts** section of the [workflow run](${runUrl}).` : 'Screenshots are attached to the downloadable Playwright HTML report artifact.',
  '',
]
const output = `${lines.join('\n')}\n`
if (outputPath) await appendFile(outputPath, output, 'utf8')
else process.stdout.write(output)
