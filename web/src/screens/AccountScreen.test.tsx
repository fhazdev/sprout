import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { signOut } from '@/auth/cognito'
import { changes, noContent, problem, serve } from '@/test/api'
import { account, maya, nina, summary } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { AccountScreen } from './AccountScreen'

const mine = summary({ members: [maya, nina] })
const alone = summary({ id: 'pack', members: [maya] })
const ninas = summary({
  id: 'nina',
  members: [
    { ...nina, role: 'Owner' },
    { ...maya, role: 'Editor' },
  ],
})

async function openSheet() {
  renderAt('/account', <AccountScreen />)
  await userEvent.click(await screen.findByRole('button', { name: 'Delete account' }))
  return screen.findByRole('dialog', { name: 'Delete your account?' })
}

const confirm = () =>
  userEvent.click(screen.getAllByRole('button', { name: 'Delete account' }).at(-1) as HTMLElement)

it('shows who is signed in, and signs out', async () => {
  serve({ 'POST /sign-in': account })
  renderAt('/account', <AccountScreen />)

  expect(await screen.findByText('Maya Kern')).toBeInTheDocument()
  expect(screen.getByText('maya@example.com')).toBeInTheDocument()
  expect(screen.getByRole('link', { name: 'Privacy' })).toHaveAttribute('href', '/privacy')

  await userEvent.click(screen.getByRole('button', { name: 'Sign out' }))
  expect(signOut).toHaveBeenCalledOnce()
})

it.each([true, false])('links to the report only for the app owner (%s)', async (isAppOwner) => {
  serve({ 'POST /sign-in': { ...account, isAppOwner } })
  renderAt('/account', <AccountScreen />)
  await screen.findByText('Maya Kern')

  expect(screen.queryAllByRole('link', { name: 'Report' })).toHaveLength(isAppOwner ? 1 : 0)
})

it.each([
  ['no lists', [ninas], 'Your account, your lists and your types go for good.'],
  ['a list of their own', [alone, ninas], 'Your account, your types and your 1 list go for good.'],
  [
    'shared lists',
    [mine, alone, ninas],
    'Your account, your types and your 2 lists go for good. You share 1 of them, and the other people will lose it too.',
  ],
])('says what someone with %s will lose', async (_name, lists, warning) => {
  serve({ 'POST /sign-in': account, 'GET /lists': lists })
  const sheet = await openSheet()

  await waitFor(() => expect(sheet).toHaveTextContent(warning))
  expect(sheet).toHaveTextContent('you would need a new invitation')
})

it('does not tell the app owner that they need an invitation', async () => {
  serve({ 'POST /sign-in': { ...account, isAppOwner: true }, 'GET /lists': [] })

  expect(await openSheet()).not.toHaveTextContent('invitation')
})

it('deletes the account only after asking, and then signs out', async () => {
  const calls = serve({
    'POST /sign-in': account,
    'GET /lists': [mine],
    'DELETE /account': noContent,
  })
  await openSheet()
  await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()

  await userEvent.click(screen.getByRole('button', { name: 'Delete account' }))
  expect(changes(calls).map(({ path }) => path)).toEqual(['/sign-in'])
  await confirm()

  await waitFor(() => expect(signOut).toHaveBeenCalledOnce())
  expect(changes(calls).at(-1)).toEqual({ method: 'DELETE', path: '/account', body: undefined })
  // Nothing asks for the account again, which could create a new one.
  expect(changes(calls)).toHaveLength(2)
  expect(screen.getByRole('button', { name: 'Deleting…' })).toBeDisabled()
})

it('stays signed in when the account cannot be deleted', async () => {
  serve({
    'POST /sign-in': account,
    'GET /lists': [mine],
    'DELETE /account': () => problem(503, 'sign_in_unavailable', 'Try again shortly.'),
  })
  await openSheet()
  await confirm()

  expect(await screen.findByText('Try again shortly.')).toBeInTheDocument()
  expect(signOut).not.toHaveBeenCalled()
  expect(screen.getAllByRole('button', { name: 'Delete account' }).at(-1)).toBeEnabled()
})
