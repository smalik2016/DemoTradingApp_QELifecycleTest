import { readFile, appendFile } from 'node:fs/promises'

const reportPath = process.argv[2] ?? 'artifacts/eslint-results.json'
const summaryPath = process.env.GITHUB_STEP_SUMMARY
const escapeCell = value => String(value ?? '').replaceAll('|', '\\|').replace(/[\r\n]+/g, ' ')

let lines
try {
  const files = JSON.parse(await readFile(reportPath, 'utf8'))
  const findings = files.flatMap(file => [
    ...(file.messages ?? []).map(message => ({ file: file.filePath, ...message })),
    ...(file.suppressedMessages ?? []).map(message => ({ file: file.filePath, ...message, suppressed: true })),
  ])
  const errors = findings.filter(item => item.severity === 2 && !item.suppressed).length
  const warnings = findings.filter(item => item.severity === 1 && !item.suppressed).length
  lines = ['## ESLint results', '', `**Totals:** ❌ ${errors} errors, ⚠️ ${warnings} warnings across ${files.length} files.`, '']
  if (findings.length) {
    lines.push('| Result | File | Line | Rule | Message |', '|---|---|---:|---|---|')
    for (const item of findings) {
      const status = item.suppressed ? '⚪ Suppressed' : item.severity === 2 ? '❌ Error' : '⚠️ Warning'
      lines.push(`| ${status} | ${escapeCell(item.file)} | ${item.line ?? ''} | ${escapeCell(item.ruleId ?? '—')} | ${escapeCell(item.message)} |`)
    }
  } else {
    lines.push('✅ No ESLint findings.', '')
  }
} catch (error) {
  lines = ['## ESLint results', '', `No ESLint JSON report was produced (${escapeCell(error.message)}).`, '']
}

const output = `${lines.join('\n')}\n`
if (summaryPath) await appendFile(summaryPath, output, 'utf8')
else process.stdout.write(output)
