import { defineConfig, devices } from '@playwright/test'
import { API, SIGN_IN, WEB } from './e2e/support/settings.ts'

// The main journeys, through the real web app, API and Postgres. Only signing in is replaced.
export default defineConfig({
  testDir: 'e2e/journeys',
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  reporter: process.env.CI ? [['github'], ['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: WEB,
    // Already on most computers and on GitHub's, so there is no browser to download.
    channel: 'chrome',
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'], channel: 'chrome' } },
    { name: 'phone', use: { ...devices['Pixel 7'], channel: 'chrome' } },
  ],
  webServer: [
    { command: 'node e2e/support/signInProvider.ts', url: `${SIGN_IN}/keys` },
    // It builds the API first.
    {
      command: 'node e2e/support/startApi.ts',
      url: `${API}/api/v1/health`,
      timeout: 5 * 60_000,
    },
    {
      command: `npm run build && npm run preview -- --port ${new URL(WEB).port} --strictPort`,
      url: WEB,
      env: { API_ADDRESS: API },
    },
  ],
})
