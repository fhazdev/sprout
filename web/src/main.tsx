import { QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import { App } from '@/App'
import { createQueryClient } from '@/api/queryClient'
import { configureSignIn } from '@/auth/cognito'
import { PhoneFrame } from '@/components/layout/PhoneFrame'
import { ErrorState } from '@/components/ui/States'
import { loadConfig } from '@/config'
import { recordBrowserErrors, recordLoadTime } from '@/lib/browserReports'
import { countVisits } from '@/lib/visits'
import './index.css'

recordBrowserErrors()
recordLoadTime()

const element = document.getElementById('root')
if (!element) throw new Error('index.html has no #root element.')
const root = createRoot(element)

try {
  configureSignIn(await loadConfig())
  countVisits()
  root.render(
    <StrictMode>
      <QueryClientProvider client={createQueryClient()}>
        <BrowserRouter>
          <App />
        </BrowserRouter>
      </QueryClientProvider>
    </StrictMode>,
  )
} catch {
  root.render(
    <PhoneFrame>
      <div className="flex flex-1 flex-col justify-center px-5">
        <ErrorState
          error={new Error('Sprout could not start.')}
          onRetry={() => window.location.reload()}
        />
      </div>
    </PhoneFrame>,
  )
}
