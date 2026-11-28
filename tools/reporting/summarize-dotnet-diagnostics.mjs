import { readFile, appendFile } from 'node:fs/promises'

const logPath = process.argv[2] ?? 'artifacts/dotnet-tests/dotnet-test.log'
const summaryPath = process.env.GITHUB_STEP_SUMMARY
const escapeCell = value => String(value ?? '').replaceAll('|', '\\|').replace(/[\r\n]+/g, ' ')
const label = severity => severity === 'error' ? '❌ Error' : '⚠️ Warning'

let lines
try {
  const log = await readFile(logPath, 'utf8')
  const buildFailed = /\b(Build FAILED|Test Run Failed|error\s+MSB\d+|error\s+NU\d+)\b|error\s*:/i.test(log)
  const diagnostics = []
  for (const line of log.split(/\r?\n/)) {
    const match = line.match(/^(.*?):\s*(warning|error)\s+((?:CA|IDE)\d+):\s*(.*?)(?:\s*\[[^\]]+\])?$/i)
    if (match) diagnostics.push({ location: match[1], severity: match[2].toLowerCase(), id: match[3], message: match[4] })
  }
  const warnings = diagnostics.filter(item => item.severity === 'warning').length
  const errors = diagnostics.length - warnings
  lines = ['## .NET analyzer results', '', `**Totals:** ❌ ${errors} errors, ⚠️ ${warnings} warnings.`, '']
  if (diagnostics.length) {
    lines.push('| Result | Rule | Location | Message |', '|---|---|---|---|')
    for (const item of diagnostics) lines.push(`| ${label(item.severity)} | ${escapeCell(item.id)} | ${escapeCell(item.location)} | ${escapeCell(item.message)} |`)
  } else if (buildFailed) {
    lines.push('The .NET build or test run failed before analyzer results could be confirmed.', '')
  } else {
    lines.push('No CA/IDE analyzer diagnostics were reported by `dotnet test`.', '')
  }
} catch (error) {
  lines = ['## .NET analyzer results', '', `Could not read the .NET build log: ${escapeCell(error.message)}`, '']
}

const output = `${lines.join('\n')}\n`
if (summaryPath) await appendFile(summaryPath, output, 'utf8')
else process.stdout.write(output)
