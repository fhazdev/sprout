import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { changes, problem, serve } from '@/test/api'
import { groceryType, plainType } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { ListTypesScreen } from './ListTypesScreen'

const types = { 'GET /list-types': [plainType, groceryType] }

it('shows what each type has', async () => {
  serve(types)
  renderAt('/types', <ListTypesScreen />)

  expect(await screen.findByText('0 categories · 2 lists')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: /Grocery list/ })).toHaveAttribute(
    'href',
    '/types/grocery',
  )
})

it('creates a type, and opens it to add categories', async () => {
  const calls = serve({ ...types, 'POST /list-types': { ...plainType, id: 'books' } })
  renderAt('/types', <ListTypesScreen />)

  await userEvent.type(screen.getByLabelText('New list type name'), 'Books{Enter}')

  await waitFor(() => expect(screen.getByLabelText('Location')).toHaveTextContent('/types/books'))
  expect(changes(calls)).toEqual([{ method: 'POST', path: '/list-types', body: { name: 'Books' } }])
})

it('shows why a name was refused, next to it', async () => {
  serve({
    ...types,
    'POST /list-types': () =>
      problem(400, 'validation_failed', 'Not valid.', { name: ['That name is taken.'] }),
  })
  renderAt('/types', <ListTypesScreen />)

  await userEvent.type(screen.getByLabelText('New list type name'), 'Books{Enter}')

  expect(await screen.findByText('That name is taken.')).toBeInTheDocument()
  expect(screen.getByLabelText('New list type name')).toBeInvalid()
})
