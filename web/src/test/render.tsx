import { QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactElement } from 'react'
import { MemoryRouter, useLocation } from 'react-router'
import { createQueryClient } from '@/api/queryClient'

function Location() {
  return <output aria-label="Location">{useLocation().pathname}</output>
}

/** Renders with the providers that main.tsx adds. The path is shown, so that tests can check it. */
export function renderAt(path: string, ui: ReactElement) {
  const client = createQueryClient()
  const { queries } = client.getDefaultOptions()
  // Failures show at once, instead of after some seconds of trying again.
  client.setDefaultOptions({ queries: { ...queries, retry: false } })

  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={[path]}>
        {ui}
        <Location />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}
