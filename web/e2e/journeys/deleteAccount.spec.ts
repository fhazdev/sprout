import { createList } from '../support/actions.ts'
import { expect, test } from '../support/test.ts'

test('delete an account, which needs a new invitation to come back', async ({
  signInAsSomeoneNew,
}) => {
  const page = await signInAsSomeoneNew()
  await createList(page, 'Packing', 'Default list')
  await page.goto('/lists')
  const email = await page.getByText(/^sam-.*@example\.com$/).innerText()

  await page.getByRole('button', { name: 'Account' }).click()
  await page.getByRole('button', { name: 'Delete account' }).click()
  const sheet = page.getByRole('dialog', { name: 'Delete your account?' })
  // The three sample lists, and the new one.
  await expect(sheet).toContainText('your 4 lists')
  await sheet.getByRole('button', { name: 'Delete account' }).click()

  await page.getByRole('button', { name: 'Continue with Google' }).click()
  await page.getByLabel('Email').fill(email)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('heading', { name: 'Not approved yet' })).toBeVisible()
})
