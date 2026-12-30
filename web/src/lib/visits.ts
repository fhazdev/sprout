import { recordVisit } from '@/api/client'

const COOKIE = 'sprout.lastActive'
const NEW_VISIT_AFTER_MS = 30 * 60_000

/** Also kept here, so that a browser that refuses cookies does not count every tap as a visit. */
let lastActiveHere = 0

function lastActive(): number {
  const saved = document.cookie.split('; ').find((cookie) => cookie.startsWith(`${COOKIE}=`))
  const time = Number(saved?.slice(COOKIE.length + 1))

  return Math.max(lastActiveHere, Number.isFinite(time) ? time : 0)
}

function noteActivity() {
  const now = Date.now()
  const isNewVisit = now - lastActive() >= NEW_VISIT_AFTER_MS

  lastActiveHere = now
  // It has no end date, so it goes when the browser closes. All tabs share it, so together they are one visit.
  // biome-ignore lint/suspicious/noDocumentCookie: Not every browser has the Cookie Store API.
  document.cookie = `${COOKIE}=${now}; path=/; SameSite=Strict; Secure`

  if (isNewVisit) void recordVisit()
}

/** Counts a visit now, and another whenever someone comes back after 30 minutes. Returns a function that stops. */
export function countVisits(): () => void {
  const onVisible = () => {
    if (document.visibilityState === 'visible') noteActivity()
  }

  onVisible()
  document.addEventListener('visibilitychange', onVisible)
  document.addEventListener('pointerdown', noteActivity)
  document.addEventListener('keydown', noteActivity)

  return () => {
    document.removeEventListener('visibilitychange', onVisible)
    document.removeEventListener('pointerdown', noteActivity)
    document.removeEventListener('keydown', noteActivity)
  }
}
