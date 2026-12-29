import type { Page } from '@playwright/test'

/** Starts on the "My lists" screen, and ends on the new list. */
export async function createList(page: Page, name: string, type: string) {
  await page.getByRole('button', { name: 'New list' }).click()
  await page.getByLabel('List name').fill(name)
  // The radio button itself is hidden, and its card is what people press.
  await page.getByText(type, { exact: true }).click()
  await page.getByRole('button', { name: 'Create list' }).click()
  await page.getByRole('heading', { name, level: 1 }).waitFor()
}

export async function addItem(page: Page, text: string, category?: string) {
  await page.getByRole('button', { name: 'Add item' }).click()
  const sheet = page.getByRole('dialog', { name: 'New item' })
  await sheet.getByLabel('What needs doing?').fill(text)
  if (category) await sheet.getByRole('button', { name: category }).click()
  await sheet.getByRole('button', { name: 'Add', exact: true }).click()
  await sheet.waitFor({ state: 'hidden' })
}

/** Ticks or unticks an item. The checkbox itself is hidden, and the circle over it is what people press. */
export async function tick(page: Page, text: string) {
  await page.getByRole('checkbox', { name: text }).locator('..').click()
}
