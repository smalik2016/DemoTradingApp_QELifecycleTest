import { expect, test, type Page, type TestInfo } from '@playwright/test'
import { randomUUID } from 'node:crypto'
import { mkdir } from 'node:fs/promises'
import { dirname } from 'node:path'

const api = 'http://localhost:8080'

async function captureExpectedResult(page: Page, testInfo: TestInfo) {
  const screenshotPath = testInfo.outputPath('expected-result.png')
  await mkdir(dirname(screenshotPath), { recursive: true })
  await page.screenshot({ path: screenshotPath, fullPage: true })
  await testInfo.attach('expected-result-screenshot', { path: screenshotPath, contentType: 'image/png' })
}

test('trader submits an order and cancels it from the dashboard', async ({ page }, testInfo) => {
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Trading desk' })).toBeVisible()
  await expect(page.getByText('SIMULATION MODE')).toBeVisible()

  const createResponse = page.waitForResponse(response =>
    response.url().endsWith('/api/v1/orders') && response.request().method() === 'POST')
  await page.getByRole('button', { name: 'Place buy order' }).click()
  const order = await (await createResponse).json() as { id: string }
  const row = page.getByRole('row').filter({ hasText: order.id.slice(0, 8) })
  await expect(row).toContainText('Open')

  await row.getByRole('button', { name: 'Cancel' }).click()
  await expect(row).toContainText('Cancelled')
  await captureExpectedResult(page, testInfo)
})

test('partial fills are idempotent and reconcile to positions and audit', async ({ request, page }, testInfo) => {
  const beforeResponse = await request.get(`${api}/api/v1/positions`)
  expect(beforeResponse.ok()).toBeTruthy()
  const before = (await beforeResponse.json() as Array<{ symbol: string; netQuantity: number }>)
    .find(position => position.symbol === 'DEMO')?.netQuantity ?? 0

  const create = await request.post(`${api}/api/v1/orders`, {
    data: { symbol: 'DEMO', side: 'Buy', quantity: 10, limitPrice: 100 },
  })
  expect(create.status()).toBe(200)
  const order = await create.json() as { id: string }
  const key = `e2e-${randomUUID()}`

  const first = await request.post(`${api}/api/v1/orders/${order.id}/fills`, { data: { quantity: 4, idempotencyKey: key } })
  const replay = await request.post(`${api}/api/v1/orders/${order.id}/fills`, { data: { quantity: 4, idempotencyKey: key } })
  expect(first.ok()).toBeTruthy()
  expect(replay.ok()).toBeTruthy()
  expect((await replay.json() as { id: string }).id).toBe((await first.json() as { id: string }).id)
  await expect.poll(async () => (await (await request.get(`${api}/api/v1/orders/${order.id}`)).json()).status).toBe('PartiallyFilled')

  const last = await request.post(`${api}/api/v1/orders/${order.id}/fills`, { data: { quantity: 6, idempotencyKey: `e2e-${randomUUID()}` } })
  expect(last.ok()).toBeTruthy()
  const filled = await (await request.get(`${api}/api/v1/orders/${order.id}`)).json() as { status: string; filledQuantity: number }
  expect(filled.status).toBe('Filled')
  expect(filled.filledQuantity).toBe(10)

  const positions = await (await request.get(`${api}/api/v1/positions`)).json() as Array<{ symbol: string; netQuantity: number }>
  expect(positions.find(position => position.symbol === 'DEMO')?.netQuantity).toBe(before + 10)
  const audit = await (await request.get(`${api}/api/v1/audit?take=100`)).json() as Array<{ entityId: string; action: string }>
  expect(audit.some(event => event.entityId === order.id && event.action === 'order.fill')).toBeTruthy()

  await page.goto('/')
  const filledRow = page.getByRole('row').filter({ hasText: order.id.slice(0, 8) })
  await expect(filledRow).toContainText('Filled')
  await expect(page.locator('.position-row').filter({ hasText: 'DEMO' })).toContainText(String(before + 10))
  await captureExpectedResult(page, testInfo)
})

test('configured quantity limit rejects the order and emits audit evidence', async ({ request, page }, testInfo) => {
  const response = await request.post(`${api}/api/v1/orders`, {
    data: { symbol: 'DEMO', side: 'Buy', quantity: 1001, limitPrice: 100 },
  })
  expect(response.status()).toBe(400)
  expect((await response.json() as { code: string }).code).toBe('business_rule_violation')
  const audit = await (await request.get(`${api}/api/v1/audit?take=100`)).json() as Array<{ outcome: string; action: string }>
  expect(audit.some(event => event.action === 'order.create' && event.outcome === 'Rejected')).toBeTruthy()

  await page.goto('/')
  await expect(page.locator('.audit-row').filter({ hasText: 'order.create' }).first()).toContainText('Rejected')
  await captureExpectedResult(page, testInfo)
})
