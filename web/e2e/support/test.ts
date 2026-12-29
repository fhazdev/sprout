import { randomUUID } from 'node:crypto'
import {
  type APIRequestContext,
  type BrowserContext,
  test as base,
  type Page,
} from '@playwright/test'
import { API, CLIENT_ID, OWNER, SIGN_IN } from './settings.ts'

// Amplify only uses https, so the browser's requests to this address are passed on to the stand-in.
const SIGN_IN_HOST = 'sign-in.test'

async function replaceSignIn(context: BrowserContext) {
  await context.route('**/config.json', (route) =>
    route.fulfill({
      json: {
        environment: 'test',
        signInHost: SIGN_IN_HOST,
        userPoolClientId: CLIENT_ID,
        userPoolId: 'us-west-2_test',
      },
    }),
  )
  await context.route(`https://${SIGN_IN_HOST}/**`, async (route) => {
    const url = route.request().url().replace(`https://${SIGN_IN_HOST}`, SIGN_IN)
    await route.fulfill({ response: await route.fetch({ url }) })
  })
  // The tests do not depend on Google's servers.
  await context.route(/^https:\/\/fonts\./, (route) => route.abort())
}

/** Invites someone as the app owner, which also approves them. */
async function approve(request: APIRequestContext, email: string) {
  const tokens = await request.post(`${SIGN_IN}/oauth2/token`, { form: { code: OWNER } })
  const headers = { Authorization: `Bearer ${(await tokens.json()).access_token}` }
  const post = async (path: string, data?: object) => {
    const response = await request.post(`${API}/api/v1${path}`, { headers, data })
    if (!response.ok()) throw new Error(`${path} answered ${response.status()}.`)
    return response.json()
  }

  await post('/sign-in')
  const [type] = await (await request.get(`${API}/api/v1/list-types`, { headers })).json()
  const list = await post('/lists', { name: 'For approving people', listTypeId: type.id })
  await post(`/lists/${list.id}/members`, { email })
}

/** An address that no other test uses, because the tests share a database. */
export const newEmail = (name: string) => `${name}-${randomUUID().slice(0, 8)}@example.com`

interface Fixtures {
  /** Signs in through the web app, in a browser window of their own. */
  signIn: (email: string) => Promise<Page>
  /** Signs in as someone new, who has only the sample lists and one that the app owner shared. */
  signInAsSomeoneNew: () => Promise<Page>
}

export const test = base.extend<Fixtures>({
  signIn: async ({ browser }, use) => {
    const contexts: BrowserContext[] = []

    await use(async (email) => {
      const context = await browser.newContext()
      contexts.push(context)
      await replaceSignIn(context)

      const page = await context.newPage()
      await page.goto('/')
      await page.getByRole('button', { name: 'Continue with Google' }).click()
      await page.getByLabel('Email').fill(email)
      await page.getByRole('button', { name: 'Sign in' }).click()
      return page
    })

    for (const context of contexts) await context.close()
  },

  signInAsSomeoneNew: async ({ request, signIn }, use) => {
    await use(async () => {
      const email = newEmail('sam')
      await approve(request, email)
      return signIn(email)
    })
  },
})

export { expect } from '@playwright/test'
