import { Amplify } from 'aws-amplify'
import {
  AuthError,
  fetchAuthSession,
  signInWithRedirect,
  signOut as signOutOfCognito,
} from 'aws-amplify/auth'
import { expect, it, vi } from 'vitest'
import { accessToken, configureSignIn, signIn, signOut } from './cognito'

vi.unmock('@/auth/cognito')
vi.mock('aws-amplify', () => ({ Amplify: { configure: vi.fn() } }))
vi.mock('aws-amplify/auth', async (original) => ({
  AuthError: (await original<typeof import('aws-amplify/auth')>()).AuthError,
  fetchAuthSession: vi.fn(),
  signInWithRedirect: vi.fn(),
  signOut: vi.fn(),
}))

it('comes back to this site after signing in and out', () => {
  configureSignIn({
    environment: 'dev',
    signInHost: 'sign-in.example.com',
    userPoolClientId: 'client',
    userPoolId: 'pool',
  })

  expect(Amplify.configure).toHaveBeenCalledWith({
    Auth: {
      Cognito: {
        userPoolId: 'pool',
        userPoolClientId: 'client',
        loginWith: {
          oauth: expect.objectContaining({
            domain: 'sign-in.example.com',
            redirectSignIn: ['http://localhost:3000/auth/callback'],
            redirectSignOut: ['http://localhost:3000/'],
            responseType: 'code',
          }),
        },
      },
    },
  })
})

it('gives the access token of whoever is signed in', async () => {
  vi.mocked(fetchAuthSession).mockResolvedValue({
    tokens: { accessToken: { payload: {}, toString: () => 'access' } },
  })

  await expect(accessToken()).resolves.toBe('access')
})

it('gives no token when nobody is signed in', async () => {
  vi.mocked(fetchAuthSession).mockResolvedValue({})

  await expect(accessToken()).resolves.toBeNull()
})

it('signs in with Google, and signs out', async () => {
  await signIn()
  await signOut()

  expect(signInWithRedirect).toHaveBeenCalledWith({ provider: 'Google' })
  expect(signOutOfCognito).toHaveBeenCalled()
})

it('ends a session that Cognito still accepts, so that the next try can work', async () => {
  vi.mocked(signInWithRedirect).mockRejectedValue(
    new AuthError({ name: 'UserAlreadyAuthenticatedException', message: 'Already signed in.' }),
  )

  await signIn()

  expect(signOutOfCognito).toHaveBeenCalledOnce()
})

it('passes on any other problem with signing in', async () => {
  vi.mocked(signInWithRedirect).mockRejectedValue(new Error('No network'))

  await expect(signIn()).rejects.toThrow('No network')
  expect(signOutOfCognito).not.toHaveBeenCalled()
})
