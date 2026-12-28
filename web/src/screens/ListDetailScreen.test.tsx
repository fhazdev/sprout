import { focusManager } from '@tanstack/react-query'
import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { List } from '@/api/types'
import { changes, json, noContent, problem, serve } from '@/test/api'
import { item, list, maya, summary } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { ListDetailScreen } from './ListDetailScreen'

function open() {
  renderAt(
    '/lists/gro',
    <Routes>
      <Route path="/lists/:listId" element={<ListDetailScreen />} />
      <Route path="*" element={null} />
    </Routes>,
  )
}

const press = async (name: string) => userEvent.click(await screen.findByRole('button', { name }))
const quantity = () => screen.getByLabelText('Quantity of Bananas')

describe('items', () => {
  it('shows them under their categories, with the completed ones hidden', async () => {
    serve({ 'GET /lists/gro': list() })
    open()

    expect(await screen.findByRole('heading', { name: 'Fresh produce' })).toBeInTheDocument()
    expect(screen.getByRole('checkbox', { name: 'Bananas' })).not.toBeChecked()
    expect(screen.getByText('2 left')).toBeInTheDocument()
    expect(screen.queryByText('Halloumi')).not.toBeInTheDocument()
  })

  it('ticks an item at once, and reads the list again afterwards', async () => {
    let current: List = list({ showCompleted: true })
    const calls = serve({
      'GET /lists/gro': () => json(current),
      'PUT /lists/gro/items/bananas/completed': () => {
        const bananas = item({ isCompleted: true })
        current = { ...current, items: [bananas, ...current.items.slice(1)] }
        return json(bananas)
      },
    })
    open()

    await userEvent.click(await screen.findByRole('checkbox', { name: 'Bananas' }))

    expect(screen.getByRole('checkbox', { name: 'Bananas' })).toBeChecked()
    await waitFor(() => expect(calls.at(-1)?.method).toBe('GET'))
    expect(changes(calls)[0]?.body).toEqual({ isCompleted: true })
    expect(screen.getByRole('checkbox', { name: 'Bananas' })).toBeChecked()
  })

  it('sends quick taps one at a time, and reads the list only after the last', async () => {
    const waiting: Array<() => void> = []
    let current = list()
    const calls = serve({
      'GET /lists/gro': () => json(current),
      'PUT /lists/gro/items/bananas/quantity': ({ body }) =>
        new Promise((resolve) => {
          waiting.push(() => {
            const bananas = item(body as { quantity: number })
            current = { ...current, items: [bananas, ...current.items.slice(1)] }
            resolve(json(bananas))
          })
        }),
    })
    open()

    await press('More Bananas')
    await press('More Bananas')
    expect(quantity()).toHaveTextContent('3')
    expect(changes(calls)).toHaveLength(1)

    waiting[0]?.()
    await waitFor(() => expect(changes(calls)).toHaveLength(2))
    expect(quantity()).toHaveTextContent('3')
    expect(calls.filter((call) => call.method === 'GET')).toHaveLength(1)

    waiting[1]?.()
    await waitFor(() => expect(calls.filter((call) => call.method === 'GET')).toHaveLength(2))
    expect(changes(calls).map((call) => call.body)).toEqual([{ quantity: 2 }, { quantity: 3 }])
    expect(quantity()).toHaveTextContent('3')
  })

  it('puts the quantity back when the API refuses, and says why', async () => {
    let refused = false
    serve({
      // Never answers after the refusal, so that only the undo can correct the number.
      'GET /lists/gro': () => (refused ? new Promise<Response>(() => {}) : json(list())),
      'PUT /lists/gro/items/bananas/quantity': () => {
        refused = true
        return problem(500, 'server_error', 'Something went wrong.')
      },
    })
    open()

    await press('More Bananas')

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong.')
    expect(quantity()).toHaveTextContent('1')
  })

  it('shows and hides the completed ones, without quantity buttons', async () => {
    let showCompleted = false
    const calls = serve({
      'GET /lists/gro': () => json(list({ showCompleted })),
      'PUT /lists/gro/show-completed': () => {
        showCompleted = true
        return noContent()
      },
    })
    open()

    await press('Completed (1)')

    expect(await screen.findByRole('checkbox', { name: 'Halloumi' })).toBeChecked()
    expect(screen.queryByRole('button', { name: 'More Halloumi' })).not.toBeInTheDocument()
    await waitFor(() => expect(changes(calls)[0]?.body).toEqual({ showCompleted: true }))
  })

  it('ignores an older answer that arrives while a tap is being saved', async () => {
    const never = new Promise<Response>(() => {})
    let answerSlowly: ((response: Response) => void) | undefined
    let reads = 0
    serve({
      'GET /lists/gro': () => {
        reads += 1
        return reads === 1
          ? json(list())
          : new Promise<Response>((resolve) => {
              answerSlowly = resolve
            })
      },
      'PUT /lists/gro/items/bananas/completed': item({ isCompleted: true }),
      'PUT /lists/gro/show-completed': () => never,
    })
    open()

    await userEvent.click(await screen.findByRole('checkbox', { name: 'Bananas' }))
    await waitFor(() => expect(reads).toBe(2))
    await press('Completed (2)')
    expect(await screen.findByRole('checkbox', { name: 'Halloumi' })).toBeInTheDocument()
    // Long enough for the answer to reach the screen, if it were used.
    await act(async () => {
      answerSlowly?.(json(list()))
      await new Promise((resolve) => setTimeout(resolve, 50))
    })

    expect(screen.getByRole('checkbox', { name: 'Halloumi' })).toBeInTheDocument()
  })

  it('hides the completed ones again when the API refuses', async () => {
    serve({
      'GET /lists/gro': list(),
      'PUT /lists/gro/show-completed': () => problem(500, 'server_error', 'Something went wrong.'),
    })
    open()

    await press('Completed (1)')

    expect(await screen.findByRole('alert')).toBeInTheDocument()
    expect(screen.queryByText('Halloumi')).not.toBeInTheDocument()
  })

  it('has no quantities when the type has none', async () => {
    serve({ 'GET /lists/gro': list({ hasQuantities: false }) })
    open()

    expect(await screen.findByRole('checkbox', { name: 'Bananas' })).toBeInTheDocument()
    expect(screen.queryByLabelText('Quantity of Bananas')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'More Bananas' })).not.toBeInTheDocument()
  })

  it('says so when there are none', async () => {
    serve({ 'GET /lists/gro': list({ items: [] }) })
    open()

    expect(await screen.findByText('Nothing here yet')).toBeInTheDocument()
  })
})

describe('adding an item', () => {
  it('sends what was filled in, and closes', async () => {
    const calls = serve({ 'GET /lists/gro': list(), 'POST /lists/gro/items': item() })
    open()

    await press('Add item')
    const sheet = within(screen.getByRole('dialog', { name: 'New item' }))
    await userEvent.type(sheet.getByLabelText('What needs doing?'), ' Milk ')
    await userEvent.click(sheet.getByRole('button', { name: 'Dairy' }))
    await userEvent.type(sheet.getByLabelText('Due date'), '2026-08-15')
    await userEvent.click(sheet.getByRole('button', { name: 'Add' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(changes(calls)[0]?.body).toEqual({
      text: 'Milk',
      categoryId: 'dairy',
      dueOn: '2026-08-15',
    })
  })

  it('stays open with the text when it could not be saved', async () => {
    serve({
      'GET /lists/gro': list(),
      'POST /lists/gro/items': () => problem(500, 'server_error', 'Something went wrong.'),
    })
    open()

    await press('Add item')
    await userEvent.type(screen.getByLabelText('What needs doing?'), 'Milk{Enter}')

    expect(await screen.findByText('Something went wrong.')).toBeInTheDocument()
    expect(screen.getByLabelText('What needs doing?')).toHaveValue('Milk')
  })

  it('closes without sending anything when there is no text', async () => {
    const calls = serve({ 'GET /lists/gro': list() })
    open()

    await press('Add item')
    await press('Add')

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(changes(calls)).toEqual([])
  })
})

describe('editing an item', () => {
  it('starts with what the item says, and saves all of it', async () => {
    let bananas = item({ dueOn: '2026-08-15' })
    const calls = serve({
      'GET /lists/gro': () => json(list({ items: [bananas] })),
      'PUT /lists/gro/items/bananas': ({ body }) => {
        bananas = { ...bananas, ...(body as object) }
        return json(bananas)
      },
    })
    open()

    await press('Edit Bananas')
    const sheet = within(screen.getByRole('dialog', { name: 'Edit item' }))
    const text = sheet.getByLabelText('What needs doing?')
    expect(text).toHaveValue('Bananas')
    expect(sheet.getByRole('button', { name: 'Fresh produce' })).toHaveAttribute(
      'aria-pressed',
      'true',
    )
    expect(sheet.getByLabelText('Due date')).toHaveValue('2026-08-15')

    await userEvent.clear(text)
    await userEvent.type(text, 'Plantains')
    await userEvent.click(sheet.getByRole('button', { name: 'No category' }))
    await userEvent.clear(sheet.getByLabelText('Due date'))
    await userEvent.click(sheet.getByRole('button', { name: 'Save' }))

    expect(await screen.findByRole('checkbox', { name: 'Plantains' })).toBeInTheDocument()
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(changes(calls)[0]?.body).toEqual({ text: 'Plantains', categoryId: null, dueOn: null })
  })

  it('does not close when the text was removed', async () => {
    serve({
      'GET /lists/gro': list(),
      'PUT /lists/gro/items/bananas': () =>
        problem(400, 'validation_failed', 'Not valid.', { text: ['An item needs some text.'] }),
    })
    open()

    await press('Edit Bananas')
    await userEvent.clear(screen.getByLabelText('What needs doing?'))
    await press('Save')

    expect(await screen.findByText('An item needs some text.')).toBeInTheDocument()
  })

  it('deletes the item, even a completed one', async () => {
    let items = list().items
    const calls = serve({
      'GET /lists/gro': () => json(list({ items, showCompleted: true })),
      'DELETE /lists/gro/items/halloumi': () => {
        items = items.slice(0, 2)
        return noContent()
      },
    })
    open()

    await press('Edit Halloumi')
    await press('Delete item')

    await waitFor(() => expect(screen.queryByText('Halloumi')).not.toBeInTheDocument())
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(changes(calls)).toHaveLength(1)
  })

  it('stays open, and says why, when it could not be deleted', async () => {
    serve({
      'GET /lists/gro': list(),
      'DELETE /lists/gro/items/bananas': () =>
        problem(500, 'server_error', 'Something went wrong.'),
    })
    open()

    await press('Edit Bananas')
    await press('Delete item')

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong.')
    expect(screen.getByRole('dialog', { name: 'Edit item' })).toBeInTheDocument()
  })
})

it('renames the list', async () => {
  let name = 'Groceries'
  const calls = serve({
    'GET /lists/gro': () => json(list({ name })),
    'PUT /lists/gro': () => {
      name = 'Weekly shop'
      return noContent()
    },
  })
  open()

  await press('Rename Groceries')
  const field = screen.getByRole('textbox', { name: 'Rename Groceries' })
  await userEvent.clear(field)
  await userEvent.type(field, 'Weekly shop{Enter}')

  expect(await screen.findByRole('heading', { name: 'Weekly shop' })).toBeInTheDocument()
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  expect(changes(calls)).toEqual([
    { method: 'PUT', path: '/lists/gro', body: { name: 'Weekly shop' } },
  ])
})

it('changes the sort', async () => {
  const calls = serve({ 'GET /lists/gro': list(), 'PUT /lists/gro/sort': noContent })
  open()

  await press('Sort: Category')
  await userEvent.click(screen.getByRole('button', { name: /Alphabetical/ }))

  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  await waitFor(() => expect(changes(calls)[0]?.body).toEqual({ sort: 'Alphabetical' }))
})

describe('deleting the list', () => {
  it('says what will be lost, and can be cancelled', async () => {
    const calls = serve({ 'GET /lists/gro': list() })
    open()

    await press('Delete Groceries')
    const sheet = within(screen.getByRole('dialog', { name: 'Delete Groceries?' }))
    expect(
      sheet.getByText(/its 3 items will be deleted, and 2 other people will lose it too/),
    ).toBeInTheDocument()
    await userEvent.click(sheet.getByRole('button', { name: 'Cancel' }))

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(changes(calls)).toEqual([])
  })

  it('goes back to the lists afterwards', async () => {
    const calls = serve({
      'GET /lists/gro': list({ items: [], members: [maya] }),
      'GET /lists': [summary()],
      'DELETE /lists/gro': noContent,
    })
    open()

    await press('Delete Groceries')
    expect(screen.getByText('The list goes for good. This cannot be undone.')).toBeInTheDocument()
    await press('Delete list')

    await waitFor(() => expect(screen.getByLabelText('Location')).toHaveTextContent(/^\/lists$/))
    expect(changes(calls)).toHaveLength(1)
  })

  it('stays, and says why, when it fails', async () => {
    serve({
      'GET /lists/gro': list(),
      'DELETE /lists/gro': () => problem(500, 'server_error', 'Something went wrong.'),
    })
    open()

    await press('Delete Groceries')
    await press('Delete list')

    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong.')
    expect(screen.getByLabelText('Location')).toHaveTextContent('/lists/gro')
  })
})

it('hides from an editor what only the owner can change', async () => {
  serve({ 'GET /lists/gro': list({ myRole: 'Editor' }) })
  open()

  expect(await screen.findByRole('heading', { name: 'Groceries' })).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Delete Groceries' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Rename Groceries' })).not.toBeInTheDocument()
  expect(screen.queryByRole('link', { name: /edit categories/ })).not.toBeInTheDocument()
})

describe('reading the list again', () => {
  const returnToTab = () => act(() => focusManager.setFocused(true))

  async function openThenFail(status: number, code: string) {
    vi.useFakeTimers({ toFake: ['Date'] })
    let failing = false
    serve({
      'GET /lists/gro': () =>
        failing ? problem(status, code, 'It could not be read.') : json(list()),
    })
    open()
    await screen.findByRole('heading', { name: 'Groceries' })

    failing = true
    vi.advanceTimersByTime(60_000)
    focusManager.setFocused(false)
    returnToTab()
    expect(await screen.findByRole('alert')).toHaveTextContent('It could not be read.')
  }

  afterEach(() => {
    vi.useRealTimers()
    focusManager.setFocused(undefined)
  })

  it('takes away a list that was deleted, or is no longer shared', async () => {
    await openThenFail(404, 'not_found')

    expect(screen.queryByRole('heading', { name: 'Groceries' })).not.toBeInTheDocument()
  })

  it('keeps showing the list when the API is down', async () => {
    await openThenFail(500, 'server_error')

    expect(screen.getByRole('heading', { name: 'Groceries' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
  })
})

it('says so when the list does not exist', async () => {
  serve({ 'GET /lists/gro': () => problem(404, 'not_found', 'That list could not be found.') })
  open()

  expect(await screen.findByRole('alert')).toHaveTextContent('That list could not be found.')
})
