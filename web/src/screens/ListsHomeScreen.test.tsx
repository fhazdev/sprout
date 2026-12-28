import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { signOut } from '@/auth/cognito'
import { problem, serve } from '@/test/api'
import { account, maya, summary } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { ListsHomeScreen } from './ListsHomeScreen'

it('shows a card for each list', async () => {
  serve({
    'POST /sign-in': account,
    'GET /lists': [
      summary(),
      summary({ id: 'pack', name: 'Packing', members: [maya], openCount: 3 }),
    ],
  })
  renderAt('/lists', <ListsHomeScreen />)

  expect(await screen.findByRole('link', { name: /Groceries/ })).toHaveAttribute(
    'href',
    '/lists/gro',
  )
  expect(screen.getByText('5 left · shared with 2')).toBeInTheDocument()
  expect(screen.getByText('3 left · just you')).toBeInTheDocument()
  expect(screen.getByText('maya@example.com')).toBeInTheDocument()
})

it('says so when there are no lists', async () => {
  serve({ 'POST /sign-in': account, 'GET /lists': [] })
  renderAt('/lists', <ListsHomeScreen />)

  expect(await screen.findByText('No lists yet')).toBeInTheDocument()
})

it('can try again when the lists do not load', async () => {
  serve({
    'POST /sign-in': account,
    'GET /lists': () => problem(500, 'server_error', 'Something went wrong.'),
  })
  renderAt('/lists', <ListsHomeScreen />)

  expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong.')
  expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
})

it('signs out, and starts a new list', async () => {
  serve({ 'POST /sign-in': account, 'GET /lists': [] })
  renderAt('/lists', <ListsHomeScreen />)

  await userEvent.click(screen.getByRole('button', { name: 'Sign out' }))
  expect(signOut).toHaveBeenCalledOnce()

  await userEvent.click(screen.getByRole('button', { name: 'New list' }))
  expect(screen.getByLabelText('Location')).toHaveTextContent('/lists/new')
})
