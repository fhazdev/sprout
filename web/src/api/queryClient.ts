import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query'
import { accountKey } from '@/auth/useAccount'
import { ApiError } from './client'

const MAX_RETRIES = 2

export function createQueryClient(): QueryClient {
  /** Checks the account again when a request finds that the session has ended, or that approval was removed. */
  function checkAccount(error: Error) {
    if (error instanceof ApiError && (error.isSignedOut || error.isNotApproved)) {
      // What is on screen stays there meanwhile. Clearing it would make the screens load again, and if the API
      // still refused them, that would never end.
      void client.invalidateQueries({ queryKey: accountKey })
    }
  }

  const client = new QueryClient({
    queryCache: new QueryCache({
      onError: (error, query) => {
        if (query.queryKey[0] !== accountKey[0]) checkAccount(error)
      },
    }),
    mutationCache: new MutationCache({ onError: checkAccount }),
    defaultOptions: {
      queries: {
        // Lists are shared, so they are read again when someone returns to the tab. There is no background
        // polling, because it would keep Neon awake.
        staleTime: 10_000,
        // Asking again would not change a refusal.
        retry: (failures, error) =>
          !(error instanceof ApiError && error.status >= 400 && error.status < 500) &&
          failures < MAX_RETRIES,
      },
    },
  })

  return client
}
