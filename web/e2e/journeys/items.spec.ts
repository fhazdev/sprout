import { addItem, createList, tick } from '../support/actions.ts'
import { expect, test } from '../support/test.ts'

test('create a list, add items, change them and tick them off', async ({ signInAsSomeoneNew }) => {
  const page = await signInAsSomeoneNew()
  await createList(page, 'Picnic', 'Grocery list')
  await addItem(page, 'Bananas', 'Fresh produce')
  await addItem(page, 'Bread', 'Bread & bakery')
  await addItem(page, 'Fireworks')
  await expect(page.getByText('3 left')).toBeVisible()

  await tick(page, 'Bananas')
  await expect(page.getByText('2 left')).toBeVisible()

  await page.getByRole('button', { name: 'Edit Bread' }).click()
  await page.getByLabel('What needs doing?').fill('Sourdough')
  await page.getByRole('button', { name: 'Save' }).click()
  await expect(page.getByRole('checkbox', { name: 'Sourdough' })).toBeVisible()

  await page.getByRole('button', { name: 'Edit Fireworks' }).click()
  await page.getByRole('button', { name: 'Delete item' }).click()
  await expect(page.getByText('1 left')).toBeVisible()

  // Everything was saved, and not only shown.
  await page.reload()
  await expect(page.getByText('1 left')).toBeVisible()
  await expect(page.getByRole('checkbox', { name: 'Sourdough' })).not.toBeChecked()
  await expect(page.getByRole('checkbox', { name: 'Fireworks' })).toHaveCount(0)
  await page.getByRole('button', { name: 'Completed (1)' }).click()
  await expect(page.getByRole('checkbox', { name: 'Bananas' })).toBeChecked()
})
