import assert from 'node:assert/strict'
import { Client } from '@modelcontextprotocol/client'
import { StdioClientTransport } from '@modelcontextprotocol/client/stdio'
import { resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = resolve(fileURLToPath(new URL('.', import.meta.url)), '../..')
const client = new Client({ name: 'trading-investigation-smoke-test', version: '1.0.0' })
const transport = new StdioClientTransport({
  command: process.execPath,
  args: [resolve(root, 'tools/investigation-mcp/index.mjs')],
  cwd: root,
})

try {
  await client.connect(transport)
  const { tools } = await client.listTools()
  const names = new Set(tools.map(tool => tool.name))
  for (const expected of ['list_orders', 'get_order', 'list_fills', 'list_positions', 'list_audit', 'list_demo_limits', 'read_application_logs'])
    assert(names.has(expected), `Missing MCP tool: ${expected}`)
  const logs = await client.callTool({ name: 'read_application_logs', arguments: { take: 5 } })
  assert(!logs.isError, 'Development log reader failed against the local API.')
  console.log(`MCP server exposes ${tools.length} read-only tools; log tool call succeeded.`)
} finally {
  await client.close()
}
