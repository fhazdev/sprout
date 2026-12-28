import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { expect, it } from 'vitest'
import { changes, noContent, problem, serve } from '@/test/api'
import { list, sam } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { SharedWithScreen } from './SharedWithScreen'

function open() {
  renderAt(
    '/lists/gro/members',
    <Routes>
      <Route path="/lists/:listId/members" element={<SharedWithScreen />} />
    </Routes>,
  )
}

it('shows what each person can do', async () => {
  serve({ 'GET /lists/gro': list() })
  open()

  expect(await screen.findByText('Owner · you')).toBeInTheDocument()
  expect(screen.getByText('Can edit')).toBeInTheDocument()
  expect(screen.getByText('Invited')).toBeInTheDocument()
})

it('lets the owner invite and remove people', async () => {
  const calls = serve({
    'GET /lists/gro': list(),
    'POST /lists/gro/members': sam,
    'DELETE /lists/gro/members/m2': noContent,
  })
  open()

  await userEvent.type(await screen.findByLabelText('Invite by email'), 'sam@example.com{Enter}')
  await waitFor(() => expect(screen.getByLabelText('Invite by email')).toHaveValue(''))
  await userEvent.click(screen.getByRole('button', { name: 'Remove Nina Boye' }))

  await waitFor(() =>
    expect(changes(calls)).toEqual([
      { method: 'POST', path: '/lists/gro/members', body: { email: 'sam@example.com' } },
      { method: 'DELETE', path: '/lists/gro/members/m2', body: undefined },
    ]),
  )
})

it('keeps the address when an invitation is refused', async () => {
  serve({
    'GET /lists/gro': list(),
    'POST /lists/gro/members': () => problem(409, 'conflict', 'They are already on this list.'),
  })
  open()

  await userEvent.type(await screen.findByLabelText('Invite by email'), 'sam@example.com{Enter}')

  expect(await screen.findByText('They are already on this list.')).toBeInTheDocument()
  expect(screen.getByLabelText('Invite by email')).toHaveValue('sam@example.com')
})

it('does not let an editor change who is on the list', async () => {
  serve({ 'GET /lists/gro': list({ myRole: 'Editor' }) })
  open()

  expect(await screen.findByText('Nina Boye')).toBeInTheDocument()
  expect(screen.queryByLabelText('Invite by email')).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: /^Remove/ })).not.toBeInTheDocument()
})
