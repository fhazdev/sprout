import { act, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { App } from '@/App'
import { accessToken, signIn, signOut } from '@/auth/cognito'
import { saveDestination, savedDestination } from '@/auth/destination'
import { json, problem, serve } from '@/test/api'
import { account, groceryType, list, summary } from '@/test/fixtures'
import { renderAt } from '@/test/render'

const signedIn = {
  'POST /sign-in': account,
  'GET /lists': [summary()],
  'GET /lists/gro': list(),
  'GET /list-types': [groceryType],
}

const pause = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))
const location = () => screen.getByLabelText('Location').textContent
const googleButton = () => screen.findByRole('button', { name: 'Continue with Google' })

describe('someone who is signed out', () => {
  it('signs in with Google, and then goes where they were going', async () => {
    serve({})
    vi.mocked(accessToken).mockResolvedValue(null)
    renderAt('/lists/gro', <App />)

    await userEvent.click(await googleButton())

    expect(location()).toBe('/signin')
    expect(signIn).toHaveBeenCalledOnce()
    expect(savedDestination()).toBe('/lists/gro')
    // They may come back with the browser's Back button.
    expect(await googleButton()).toBeEnabled()
  })

  it('can read the privacy page without signing in, and go back', async () => {
    const calls = serve({})
    vi.mocked(accessToken).mockResolvedValue(null)
    renderAt('/signin', <App />)

    await userEvent.click(await screen.findByRole('link', { name: 'Privacy' }))
    expect(screen.getByRole('heading', { name: 'Privacy' })).toBeInTheDocument()

    await userEvent.click(screen.getByRole('link', { name: 'Sprout' }))
    expect(await googleButton()).toBeInTheDocument()
    expect(calls).toHaveLength(0)
  })

  it('is told when signing in did not finish, and keeps their destination', async () => {
    serve({})
    saveDestination('/lists/gro')
    vi.mocked(accessToken).mockResolvedValue(null)
    renderAt('/auth/callback', <App />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Signing in did not finish.')
    await userEvent.click(await googleButton())
    expect(savedDestination()).toBe('/lists/gro')
  })

  it('is told when signing in cannot start', async () => {
    serve({})
    vi.mocked(accessToken).mockResolvedValue(null)
    vi.mocked(signIn).mockRejectedValueOnce(new Error('No network'))
    renderAt('/signin', <App />)

    await userEvent.click(await googleButton())

    expect(await screen.findByRole('alert')).toHaveTextContent('Signing in did not finish.')
    expect(await googleButton()).toBeEnabled()
  })
})

describe('someone who is signed in', () => {
  it('goes to the list they first asked for when they come back from Google', async () => {
    serve(signedIn)
    saveDestination('/lists/gro')
    renderAt('/auth/callback', <App />)

    expect(await screen.findByRole('heading', { name: 'Groceries' })).toBeInTheDocument()
    expect(location()).toBe('/lists/gro')
  })

  it('goes to their lists from the sign-in screen and from unknown addresses', async () => {
    serve(signedIn)
    const { unmount } = renderAt('/signin', <App />)
    expect(await screen.findByRole('heading', { name: 'My lists' })).toBeInTheDocument()
    unmount()

    renderAt('/nowhere', <App />)
    expect(await screen.findByRole('heading', { name: 'My lists' })).toBeInTheDocument()
  })

  it('moves between the tabs', async () => {
    serve(signedIn)
    renderAt('/lists', <App />)

    await userEvent.click(await screen.findByRole('link', { name: 'Today' }))
    expect(await screen.findByText('5 left')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('link', { name: 'Types' }))
    expect(await screen.findByText('3 categories · 1 list')).toBeInTheDocument()
  })

  it('opens their account from their lists', async () => {
    serve(signedIn)
    renderAt('/lists', <App />)

    await userEvent.click(await screen.findByRole('button', { name: 'Account' }))

    expect(await screen.findByRole('heading', { name: 'Account' })).toBeInTheDocument()
  })

  it('has to sign in again when the session ends', async () => {
    serve({ ...signedIn, 'GET /lists': () => json({ message: 'Unauthorized' }, 401) })
    vi.mocked(accessToken)
      .mockResolvedValueOnce('a-token')
      .mockResolvedValueOnce('a-token')
      .mockResolvedValueOnce('a-token')
      .mockResolvedValue(null)
    renderAt('/lists', <App />)

    expect(await googleButton()).toBeInTheDocument()
  })

  it('is told when their approval was removed', async () => {
    let approved = true
    serve({
      ...signedIn,
      'POST /sign-in': () =>
        approved ? json(account) : problem(403, 'not_approved', 'Not approved.'),
      'GET /lists': () => {
        approved = false
        return problem(403, 'not_approved', 'Not approved.')
      },
    })
    renderAt('/lists', <App />)

    expect(await screen.findByRole('heading', { name: 'Not approved yet' })).toBeInTheDocument()
  })

  it.each([
    ['Not approved.', () => problem(403, 'not_approved', 'Not approved.')],
    ['Please sign in again.', () => json({ message: 'Unauthorized' }, 401)],
  ])('checks only once when they can sign in but are refused: %s', async (message, refuse) => {
    let refused = true
    const calls = serve({
      ...signedIn,
      // A real API takes long enough for the screen to change in the meantime.
      'POST /sign-in': async () => {
        await pause(10)
        return json(account)
      },
      'GET /lists': () => (refused ? refuse() : json([summary()])),
    })
    renderAt('/lists', <App />)

    expect(await screen.findByText(message)).toBeInTheDocument()
    // Long enough for it to ask many more times, if it were going to.
    await act(() => pause(200))
    expect(calls.map(({ path }) => path)).toEqual(['/sign-in', '/lists', '/sign-in'])

    refused = false
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(await screen.findByRole('link', { name: /Groceries/ })).toBeInTheDocument()
  })

  it('can try again when the API is down', async () => {
    let down = true
    serve({
      ...signedIn,
      'POST /sign-in': () => (down ? problem(503, 'server_error', 'Try later.') : json(account)),
    })
    renderAt('/lists', <App />)

    expect(await screen.findByText('Try later.')).toBeInTheDocument()
    down = false
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByRole('heading', { name: 'My lists' })).toBeInTheDocument()
  })

  it('is told when the device is offline', async () => {
    serve(signedIn)
    renderAt('/lists', <App />)
    const onLine = vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false)

    act(() => void window.dispatchEvent(new Event('offline')))
    expect(screen.getByText(/You are offline/)).toBeInTheDocument()

    onLine.mockRestore()
    act(() => void window.dispatchEvent(new Event('online')))
    expect(screen.queryByText(/You are offline/)).not.toBeInTheDocument()
  })
})

describe('someone who is not approved', () => {
  it('can check again after being invited', async () => {
    let approved = false
    const calls = serve({
      ...signedIn,
      'POST /sign-in': () =>
        approved ? json(account) : problem(403, 'not_approved', 'Not approved.'),
    })
    renderAt('/lists', <App />)

    expect(await screen.findByRole('heading', { name: 'Not approved yet' })).toBeInTheDocument()
    expect(calls).toHaveLength(1)
    approved = true
    await userEvent.click(screen.getByRole('button', { name: 'Check again' }))

    expect(await screen.findByRole('heading', { name: 'My lists' })).toBeInTheDocument()
  })

  it('can read the privacy page', async () => {
    serve({ 'POST /sign-in': () => problem(403, 'not_approved', 'Not approved.') })
    renderAt('/lists', <App />)

    await userEvent.click(await screen.findByRole('link', { name: 'Privacy' }))

    expect(screen.getByRole('heading', { name: 'Privacy' })).toBeInTheDocument()
  })

  it.each(['/lists', '/signin'])('can sign out from %s', async (path) => {
    serve({ 'POST /sign-in': () => problem(403, 'not_approved', 'Not approved.') })
    renderAt(path, <App />)

    await userEvent.click(await screen.findByRole('button', { name: 'Sign out' }))

    expect(signOut).toHaveBeenCalledOnce()
  })
})
