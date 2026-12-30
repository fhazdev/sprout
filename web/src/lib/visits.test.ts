import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { serve } from '@/test/api'

const MINUTE = 60_000
let stop: () => void
let cookies: string

/** Starts counting as a newly loaded page would, with only the cookie left from before. */
async function load() {
  vi.resetModules()
  const { countVisits } = await import('./visits')
  stop = countVisits()
}

const tap = () => document.dispatchEvent(new Event('pointerdown'))

function show(state: DocumentVisibilityState) {
  vi.spyOn(document, 'visibilityState', 'get').mockReturnValue(state)
  document.dispatchEvent(new Event('visibilitychange'))
}

beforeEach(() => {
  vi.useFakeTimers()
  cookies = ''
  // The tests' page is not on https, so jsdom would refuse a secure cookie.
  vi.spyOn(document, 'cookie', 'get').mockImplementation(() => `other=1; ${cookies}`)
  vi.spyOn(document, 'cookie', 'set').mockImplementation((cookie) => {
    cookies = cookie.split(';')[0] ?? ''
  })
})

afterEach(() => {
  stop()
  vi.useRealTimers()
  vi.restoreAllMocks()
})

it('counts one visit for a session, however many pages and tabs it has', async () => {
  const calls = serve({ 'POST /visits': () => new Response(null, { status: 204 }) })

  await load()
  tap()
  stop()
  await load()

  expect(calls).toHaveLength(1)
  // Nothing says whose visit it is.
  expect(calls[0]?.headers.get('Authorization')).toBeNull()
  expect(calls[0]?.headers.get('X-Sprout-Client')).toMatch(/^web\//)
  expect(calls[0]?.body).toBeUndefined()
})

it('keeps only the time of the last activity, until the browser closes', async () => {
  const setCookie = vi.spyOn(document, 'cookie', 'set')
  serve({ 'POST /visits': () => new Response(null, { status: 204 }) })
  vi.setSystemTime(1_800_000_000_000)

  await load()

  expect(setCookie).toHaveBeenCalledWith(
    'sprout.lastActive=1800000000000; path=/; SameSite=Strict; Secure',
  )
})

it('counts another visit after 30 minutes without activity', async () => {
  const calls = serve({ 'POST /visits': () => new Response(null, { status: 204 }) })
  await load()

  vi.advanceTimersByTime(29 * MINUTE)
  tap()
  vi.advanceTimersByTime(29 * MINUTE)
  document.dispatchEvent(new Event('keydown'))
  expect(calls).toHaveLength(1)

  vi.advanceTimersByTime(30 * MINUTE)
  show('hidden')
  expect(calls).toHaveLength(1)
  show('visible')
  expect(calls).toHaveLength(2)
})

it('counts one visit for each page load when the browser refuses cookies', async () => {
  vi.spyOn(document, 'cookie', 'set').mockImplementation(() => {})
  const calls = serve({ 'POST /visits': () => new Response(null, { status: 204 }) })

  await load()
  tap()
  tap()

  expect(calls).toHaveLength(1)
})

it('carries on when a visit cannot be recorded', async () => {
  vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')))

  await load()

  const { recordVisit } = await import('@/api/client')
  await expect(recordVisit()).resolves.toBeUndefined()
})
