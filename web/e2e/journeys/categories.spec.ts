import type { Page } from '@playwright/test'
import { addItem, createList } from '../support/actions.ts'
import { expect, test } from '../support/test.ts'

const groups = (page: Page) => page.getByRole('main').getByRole('heading', { level: 2 })

test("re-order a type's categories, and every list of that type re-groups", async ({
  signInAsSomeoneNew,
}) => {
  const page = await signInAsSomeoneNew()
  await createList(page, 'Picnic', 'Grocery list')
  await addItem(page, 'Cheddar', 'Dairy')
  await addItem(page, 'Bananas', 'Fresh produce')
  await expect(groups(page)).toHaveText(['Fresh produce', 'Dairy'])

  await page.getByRole('link', { name: 'edit categories' }).click()
  for (const position of [2, 1]) {
    await page.getByRole('button', { name: 'Move Dairy up' }).click()
    await expect(page.getByRole('listitem').nth(position - 1)).toContainText('Dairy')
  }

  await page.getByRole('link', { name: 'List types' }).click()
  await page.getByRole('link', { name: 'Lists' }).first().click()
  await page.getByRole('link', { name: 'Picnic' }).click()
  await expect(groups(page)).toHaveText(['Dairy', 'Fresh produce'])

  // One of the sample lists, which has the same type.
  await page.getByRole('link', { name: 'Lists' }).click()
  await page.getByRole('link', { name: 'Weekly shop' }).click()
  await expect(groups(page)).toHaveText(['Dairy', 'Fresh produce', 'Bread & bakery', 'Pantry'])
})
