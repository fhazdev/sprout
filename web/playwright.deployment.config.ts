import { defineConfig, devices } from '@playwright/test'

// Checks a deployment from outside. Set ADDRESS to where it is, and INDEX_HTML to the file that was deployed.
export default defineConfig({
  testDir: 'e2e/deployment',
  timeout: 90_000,
  forbidOnly: Boolean(process.env.CI),
  reporter: process.env.CI ? [['github'], ['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    ...devices['Desktop Chrome'],
    baseURL: process.env.ADDRESS,
    channel: 'chrome',
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
  },
})
