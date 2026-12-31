import { readFileSync } from 'node:fs'
import { expect, test } from '@playwright/test'

// Runs after each deployment, against the real address. It never signs in. See playwright.deployment.config.ts.

// CloudFront can serve an older answer for a few seconds.
const patiently = expect.configure({ timeout: 60_000 })

test('the new web app is served', async ({ request }) => {
  const deployed = readFileSync(process.env.INDEX_HTML ?? 'dist/index.html', 'utf8')

  await patiently.poll(async () => (await request.get('/')).text()).toBe(deployed)
})

test('the API is running', async ({ request }) => {
  await patiently
    .poll(async () => (await request.get('/api/v1/health')).text())
    .toBe('{"status":"ok"}')
})

test('the API refuses people who have not signed in', async ({ request }) => {
  await patiently.poll(async () => (await request.get('/api/v1/lists')).status()).toBe(401)
})

test('the sign-in page leads to Google', async ({ page }) => {
  // This is not a visit, so it must not be counted as one.
  await page.route(/\/api\/v1\/(visits|page-loads|browser-errors)$/, (route) => route.abort())
  await page.goto('/')
  await page.getByRole('button', { name: 'Continue with Google' }).click()

  await expect(page).toHaveURL(/^https:\/\/accounts\.google\.com\//, { timeout: 30_000 })
})
