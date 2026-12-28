import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { changes, problem, serve } from '@/test/api'
import { groceryType, plainType } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { NewListScreen } from './NewListScreen'

const types = { 'GET /list-types': [plainType, groceryType] }
const create = () => userEvent.click(screen.getByRole('button', { name: 'Create list' }))

it('creates a list of the chosen type, and opens it', async () => {
  const calls = serve({ ...types, 'POST /lists': { id: 'gro' } })
  renderAt('/lists/new', <NewListScreen />)

  await userEvent.type(screen.getByLabelText('List name'), ' Groceries ')
  await userEvent.click(await screen.findByRole('radio', { name: 'Grocery list' }))
  await create()

  await waitFor(() => expect(screen.getByLabelText('Location')).toHaveTextContent('/lists/gro'))
  await waitFor(() =>
    expect(changes(calls)).toEqual([
      { method: 'POST', path: '/lists', body: { name: 'Groceries', listTypeId: 'grocery' } },
    ]),
  )
})

it('starts on the default type', async () => {
  serve(types)
  renderAt('/lists/new', <NewListScreen />)

  expect(await screen.findByRole('radio', { name: 'Default list' })).toBeChecked()
})

it('shows why a list could not be created', async () => {
  serve({ ...types, 'POST /lists': () => problem(500, 'server_error', 'Something went wrong.') })
  renderAt('/lists/new', <NewListScreen />)

  await screen.findByRole('radio', { name: 'Default list' })
  await create()

  expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong.')
})
