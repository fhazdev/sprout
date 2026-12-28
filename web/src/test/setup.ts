import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach, beforeEach, vi } from 'vitest'
import { accessToken } from '@/auth/cognito'

// No test reaches Cognito. Everyone is signed in, unless a test says otherwise.
vi.mock('@/auth/cognito', () => ({
  CALLBACK_PATH: '/auth/callback',
  accessToken: vi.fn(),
  configureSignIn: vi.fn(),
  signIn: vi.fn(),
  signOut: vi.fn(),
}))

beforeEach(() => {
  vi.clearAllMocks()
  vi.mocked(accessToken).mockResolvedValue('a-token')
  sessionStorage.clear()
})

afterEach(cleanup)

// jsdom has the dialog element, but not its modal methods.
HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
  this.open = true
}
HTMLDialogElement.prototype.close ??= function (this: HTMLDialogElement) {
  this.open = false
}
