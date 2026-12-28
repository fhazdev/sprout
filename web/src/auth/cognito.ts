import { Amplify } from 'aws-amplify'
import {
  AuthError,
  fetchAuthSession,
  signInWithRedirect,
  signOut as signOutOfCognito,
} from 'aws-amplify/auth'
import type { Config } from '@/config'

// The only code that knows about Cognito, so that it can be replaced later.

/** Where Cognito sends people back to. It must match infra/sign_in.tf. */
export const CALLBACK_PATH = '/auth/callback'

/** Call this before anything else here. It also finishes a sign-in that has just come back from Google. */
export function configureSignIn(config: Config) {
  Amplify.configure({
    Auth: {
      Cognito: {
        userPoolId: config.userPoolId,
        userPoolClientId: config.userPoolClientId,
        loginWith: {
          oauth: {
            domain: config.signInHost,
            scopes: ['openid', 'email', 'profile'],
            redirectSignIn: [`${window.location.origin}${CALLBACK_PATH}`],
            redirectSignOut: [`${window.location.origin}/`],
            responseType: 'code',
          },
        },
      },
    },
  })
}

/** The token for the API, renewed if it is out of date. Null if nobody is signed in. */
export async function accessToken(): Promise<string | null> {
  const session = await fetchAuthSession()
  return session.tokens?.accessToken.toString() ?? null
}

/** Leaves the page for Google, and comes back to CALLBACK_PATH. */
export async function signIn() {
  try {
    await signInWithRedirect({ provider: 'Google' })
  } catch (error) {
    if (!(error instanceof AuthError && error.name === 'UserAlreadyAuthenticatedException')) {
      throw error
    }

    // The API refused a session that Cognito still accepts. This ends it, so that the next try can work.
    await signOut()
  }
}

/** Leaves the page to sign out of Cognito too, and comes back to the start. */
export async function signOut() {
  await signOutOfCognito()
}
