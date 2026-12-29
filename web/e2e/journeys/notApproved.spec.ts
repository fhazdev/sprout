import { expect, newEmail, test } from '../support/test.ts'

test('someone who is not approved is told so, and can sign out', async ({ signIn }) => {
  const page = await signIn(newEmail('stranger'))
  await expect(page.getByRole('heading', { name: 'Not approved yet' })).toBeVisible()

  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByRole('button', { name: 'Continue with Google' })).toBeVisible()
})
