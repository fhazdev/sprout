import { ApiError } from '@/api/client'
import { Button } from './Button'

export function Loading() {
  return (
    <div className="flex flex-1 items-center justify-center text-ink/45">
      <output aria-label="Loading">…</output>
    </div>
  )
}

/** Stands in for list cards while they load, so that the screen does not jump. */
export function CardSkeleton({ rows = 3 }: { rows?: number }) {
  return (
    <div className="flex flex-col gap-3" aria-hidden>
      {Array.from({ length: rows }, (_, row) => row).map((row) => (
        <div key={row} className="h-[82px] animate-pulse rounded-card bg-surface" />
      ))}
    </div>
  )
}

export function RowSkeleton({ rows = 5 }: { rows?: number }) {
  return (
    <div aria-hidden>
      {Array.from({ length: rows }, (_, row) => row).map((row) => (
        <div
          key={row}
          className="flex min-h-[58px] items-center gap-3.5 border-b border-hairline px-1"
        >
          <div className="size-[26px] shrink-0 animate-pulse rounded-full bg-ink/10" />
          <div className="h-4 w-3/5 animate-pulse rounded-full bg-ink/10" />
        </div>
      ))}
    </div>
  )
}

interface ErrorStateProps {
  error: Error | null
  onRetry?: () => void
}

/** Shows nothing if there is no error, or if the session has ended, because the app is about to leave the screen. */
export function ErrorState({ error, onRetry }: ErrorStateProps) {
  if (!error || (error instanceof ApiError && error.isSignedOut)) return null

  return (
    <div role="alert" className="rounded-card bg-accent-200 p-4 text-center">
      <p className="text-sm text-accent-800">{error.message}</p>
      {onRetry && (
        <Button variant="ghost" size="small" onClick={onRetry} className="mt-1">
          Try again
        </Button>
      )}
    </div>
  )
}

export function EmptyState({ title, hint }: { title: string; hint: string }) {
  return (
    <div className="flex flex-col items-center gap-2 px-8 py-14 text-center">
      <p className="font-heading text-[17px]">{title}</p>
      <p className="text-[12.5px] text-ink/55">{hint}</p>
    </div>
  )
}

export function OfflineBanner() {
  return (
    <output className="shrink-0 bg-accent-700 px-5 py-1.5 text-center text-[11.5px] text-ground">
      You are offline. Changes are sent when you reconnect.
    </output>
  )
}
