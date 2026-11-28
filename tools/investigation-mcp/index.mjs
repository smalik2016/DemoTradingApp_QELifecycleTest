import { McpServer } from '@modelcontextprotocol/server'
import { serveStdio } from '@modelcontextprotocol/server/stdio'
import dotenv from 'dotenv'
import sql from 'mssql'
import { resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import * as z from 'zod/v4'

const here = fileURLToPath(new URL('.', import.meta.url))
dotenv.config({ path: resolve(here, '../../.env'), quiet: true })

const readerPassword = process.env.MSSQL_READONLY_PASSWORD
const connectionString = process.env.TRADING_READONLY_SQL_CONNECTION_STRING ??
  (readerPassword
    ? `Server=127.0.0.1,1433;Database=DemoTrading;User Id=trading_reader;Password=${readerPassword};Encrypt=false;TrustServerCertificate=true;Connect Timeout=5;Application Name=DemoTradingReadOnlyMcp`
    : '')
let poolPromise

function getPool() {
  if (!connectionString) throw new Error('MSSQL_READONLY_PASSWORD is missing from the ignored workspace .env file.')
  poolPromise ??= new sql.ConnectionPool(connectionString).connect()
  return poolPromise
}

function jsonResult(data) {
  const text = JSON.stringify(data, null, 2)
  return { content: [{ type: 'text', text }], structuredContent: { data } }
}

async function query(statement, bind) {
  const pool = await getPool()
  const request = pool.request()
  bind?.(request)
  const result = await request.query(statement) // nosemgrep: javascript.lang.security.audit.sqli.node-mssql-sqli.node-mssql-sqli -- SQL literals are fixed at call sites; values are bound with request.input.
  return result.recordset
}

function boundedTake(value = 50) { return Math.min(Math.max(value, 1), 100) }

function createServer() {
  const server = new McpServer({ name: 'demo-trading-investigation', version: '1.0.0' })

  server.registerTool('list_orders', {
    description: 'Read recent demo orders. This tool executes a fixed SELECT query and cannot change state.',
    inputSchema: z.object({ symbol: z.string().max(16).optional(), status: z.string().max(24).optional(), take: z.number().int().min(1).max(100).optional() }),
  }, async ({ symbol, status, take }) => jsonResult(await query(
    `SELECT TOP (@take) Id, AccountId, Symbol, Side, Quantity, FilledQuantity,
      Quantity - FilledQuantity AS RemainingQuantity, LimitPrice, Status, CreatedAt, UpdatedAt
     FROM dbo.Orders WHERE (@symbol IS NULL OR Symbol = @symbol) AND (@status IS NULL OR Status = @status)
     ORDER BY CreatedAt DESC`,
    request => request.input('take', sql.Int, boundedTake(take)).input('symbol', sql.NVarChar(16), symbol?.toUpperCase() ?? null).input('status', sql.NVarChar(24), status ?? null),
  )))

  server.registerTool('get_order', {
    description: 'Read one demo order by its GUID using a parameterized SELECT query.',
    inputSchema: z.object({ orderId: z.string().uuid() }),
  }, async ({ orderId }) => jsonResult(await query(
    `SELECT Id, AccountId, Symbol, Side, Quantity, FilledQuantity, Quantity - FilledQuantity AS RemainingQuantity,
      LimitPrice, Status, CreatedAt, UpdatedAt FROM dbo.Orders WHERE Id = @id AND AccountId = N'demo'`,
    request => request.input('id', sql.UniqueIdentifier, orderId),
  )))

  server.registerTool('list_fills', {
    description: 'Read recent simulated fills; idempotency keys are omitted.',
    inputSchema: z.object({ symbol: z.string().max(16).optional(), take: z.number().int().min(1).max(100).optional() }),
  }, async ({ symbol, take }) => jsonResult(await query(
    `SELECT TOP (@take) Id, OrderId, AccountId, Symbol, Side, Quantity, Price, OccurredAt
     FROM dbo.Fills WHERE (@symbol IS NULL OR Symbol = @symbol) ORDER BY OccurredAt DESC`,
    request => request.input('take', sql.Int, boundedTake(take)).input('symbol', sql.NVarChar(16), symbol?.toUpperCase() ?? null),
  )))

  server.registerTool('list_positions', {
    description: 'Read net demo positions by instrument.',
    inputSchema: z.object({}),
  }, async () => jsonResult(await query(
    'SELECT AccountId, Symbol, NetQuantity, UpdatedAt FROM dbo.Positions ORDER BY Symbol',
  )))

  server.registerTool('list_audit', {
    description: 'Read recent append-only business audit events, including rejected decisions.',
    inputSchema: z.object({ take: z.number().int().min(1).max(100).optional() }),
  }, async ({ take }) => jsonResult(await query(
    `SELECT TOP (@take) Id, AccountId, OccurredAt, Actor, Action, Outcome, EntityType, EntityId, CorrelationId, DetailsJson
     FROM dbo.AuditEvents ORDER BY OccurredAt DESC`,
    request => request.input('take', sql.Int, boundedTake(take)),
  )))

  server.registerTool('list_demo_limits', {
    description: 'Read configured demo trading limits and available instruments.',
    inputSchema: z.object({}),
  }, async () => {
    const [limits, instruments] = await Promise.all([
      query('SELECT AccountId, MaxOrderQuantity, MaxOrderNotional FROM dbo.TradingLimits WHERE AccountId = N\'demo\''),
      query('SELECT Symbol, Enabled, QuantityDecimals, PriceDecimals FROM dbo.Instruments ORDER BY Symbol'),
    ])
    return jsonResult({ limits, instruments })
  })

  server.registerTool('read_application_logs', {
    description: 'Read the bounded in-memory application log buffer from the local development API. Read-only and development-only.',
    inputSchema: z.object({ take: z.number().int().min(1).max(200).optional() }),
  }, async ({ take }) => {
    const response = await fetch(`http://localhost:8080/api/v1/diagnostics/logs?take=${boundedTake(take)}`)
    if (!response.ok) throw new Error(`Development log endpoint returned HTTP ${response.status}.`)
    return jsonResult(await response.json())
  })

  return server
}

void serveStdio(createServer)
