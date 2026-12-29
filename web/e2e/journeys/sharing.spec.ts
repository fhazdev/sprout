import { addItem, createList, tick } from '../support/actions.ts'
import { OWNER } from '../support/settings.ts'
import { expect, newEmail, test } from '../support/test.ts'

test('invite someone, who then sees the shared list', async ({ signIn }) => {
  const maya = newEmail('maya')
  // The owner is the same person in every test, so the list needs a name of its own.
  const name = `Camping with ${maya.split('@')[0]}`

  const ownersPage = await signIn(OWNER)
  await createList(ownersPage, name, 'Default list')
  await addItem(ownersPage, 'Tent')
  await ownersPage.getByRole('link', { name: 'Shared with: 1 person' }).click()
  await ownersPage.getByLabel('Invite by email').fill(maya)
  await ownersPage.getByRole('button', { name: 'Invite by email' }).click()
  await expect(ownersPage.getByRole('listitem').filter({ hasText: 'Invited' })).toBeVisible()

  const mayasPage = await signIn(maya)
  await mayasPage.getByRole('link', { name }).click()
  await tick(mayasPage, 'Tent')
  await expect(mayasPage.getByText('0 left')).toBeVisible()

  await ownersPage.reload()
  await expect(ownersPage.getByText('Can edit')).toBeVisible()
  await ownersPage.getByRole('link', { name }).click()
  await expect(ownersPage.getByText('0 left')).toBeVisible()
})
