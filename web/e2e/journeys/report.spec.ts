import { OWNER } from '../support/settings.ts'
import { expect, test } from '../support/test.ts'

test('open the report as the app owner, and be refused as anyone else', async ({
  signIn,
  signInAsSomeoneNew,
}) => {
  const owner = await signIn(OWNER)
  await owner.getByRole('button', { name: 'Account' }).click()
  await owner.getByRole('link', { name: 'Report' }).click()
  // The daily job never runs here, so only what Postgres says about itself is shown.
  await expect(owner.getByText('Nothing to report yet')).toBeVisible()
  await expect(owner.getByRole('region', { name: 'Database' })).toContainText('todo_items')

  const someoneElse = await signInAsSomeoneNew()
  await someoneElse.getByRole('button', { name: 'Account' }).click()
  await expect(someoneElse.getByRole('button', { name: 'Sign out' })).toBeVisible()
  await expect(someoneElse.getByRole('link', { name: 'Report' })).toHaveCount(0)
  await someoneElse.goto('/report')
  await expect(someoneElse.getByRole('alert')).toContainText(
    'Only the app owner can open the report.',
  )
})
