import { ApiError, recordBrowserError, recordPageLoad } from '@/api/client'

/** One broken page can fail over and over. */
const MOST_ERRORS = 5

/** Records how long this page took to load, once it has. A page in the background loads slowly, so it is left out. */
export function recordLoadTime() {
  const wasVisible = document.visibilityState === 'visible'

  const send = () => {
    // The browser only fills in the end of the load after telling everyone about it.
    setTimeout(() => {
      const [page] = performance.getEntriesByType('navigation') as PerformanceNavigationTiming[]
      const ms = Math.round(page?.loadEventEnd ?? 0)
      if (wasVisible && document.visibilityState === 'visible' && ms > 0)
        void recordPageLoad({ ms })
    })
  }

  if (document.readyState === 'complete') send()
  else window.addEventListener('load', send, { once: true })
}

/** Finds the first place in one of our own built files, such as "index-B1x2.js:12:345". */
function placeOf(trace: string): string | undefined {
  const start = `${window.location.origin}/assets/`

  return trace
    .split(start)
    .slice(1)
    .map((rest) => /^[\w-]+\.js:\d+:\d+/.exec(rest)?.[0])
    .find(Boolean)
}

/**
 * Records errors that nothing caught. The message stays here, because it can repeat what someone typed. Errors from
 * browser extensions are left out, and so are refused requests, which the API has logged. Returns a function that stops.
 */
export function recordBrowserErrors(): () => void {
  const sent = new Set<string>()

  const send = (thrown: unknown, position = '') => {
    if (thrown instanceof ApiError) return

    // Anything can be thrown, even nothing.
    const error = thrown as Partial<Error> | null | undefined
    const place = placeOf(String(error?.stack ?? position))
    if (!place || sent.has(place) || sent.size >= MOST_ERRORS) return
    sent.add(place)

    // Each kind of DOMException has its own name.
    const type = thrown instanceof DOMException ? 'DOMException' : error?.name
    void recordBrowserError({ type: type || 'Error', place })
  }

  const onError = (event: ErrorEvent) =>
    send(event.error, `${event.filename}:${event.lineno}:${event.colno}`)
  const onRejection = (event: PromiseRejectionEvent) => send(event.reason)

  window.addEventListener('error', onError)
  window.addEventListener('unhandledrejection', onRejection)

  return () => {
    window.removeEventListener('error', onError)
    window.removeEventListener('unhandledrejection', onRejection)
  }
}
