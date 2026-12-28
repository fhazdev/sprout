import { useQuery } from '@tanstack/react-query'
import { ApiError, api } from '@/api/client'
import type { Account } from '@/api/types'
import { accessToken } from './cognito'

export const accountKey = ['account'] as const

async function loadAccount(): Promise<Account | null> {
  if (!(await accessToken())) return null

  try {
    return await api.post<Account>('/sign-in')
  } catch (error) {
    if (error instanceof ApiError && error.isSignedOut) return null
    throw error
  }
}

/** Who is signed in, or null if nobody is. It fails with "not_approved" for anyone not on the allowlist. */
export function useAccount() {
  return useQuery({
    queryKey: accountKey,
    queryFn: loadAccount,
    staleTime: Number.POSITIVE_INFINITY,
    gcTime: Number.POSITIVE_INFINITY,
  })
}
