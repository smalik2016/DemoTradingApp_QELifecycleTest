import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: '.',
  testMatch: '**/*.spec.ts',
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: 'list',
  timeout: 30_000,
  use: {
    baseURL: 'http://localhost:5173',
    browserName: 'chromium',
    headless: false,
    launchOptions: { slowMo: 700 },
    trace: 'retain-on-failure',
  },
})
