import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { ApiError } from '@/api/client'
import { changes, noContent, serve } from '@/test/api'
import { recordBrowserErrors, recordLoadTime } from './browserReports'

const ASSETS = `${window.location.origin}/assets`
let stop = () => {}

const start = () => {
  stop = recordBrowserErrors()
  return serve({ 'POST /browser-errors': noContent, 'POST /page-loads': noContent })
}

function failure(error: Error, trace: string) {
  error.stack = trace
  return error
}

const throwError = (error: unknown, init: ErrorEventInit = {}) =>
  window.dispatchEvent(new ErrorEvent('error', { error, ...init }))

function reject(reason: unknown) {
  window.dispatchEvent(Object.assign(new Event('unhandledrejection'), { reason }))
}

const show = (state: DocumentVisibilityState) =>
  vi.spyOn(document, 'visibilityState', 'get').mockReturnValue(state)

const setReady = (state: DocumentReadyState) =>
  vi.spyOn(document, 'readyState', 'get').mockReturnValue(state)

beforeEach(() => {
  vi.useFakeTimers()
  vi.spyOn(performance, 'getEntriesByType').mockReturnValue([
    { loadEventEnd: 812.4 } as PerformanceNavigationTiming,
  ])
})

afterEach(() => {
  stop()
  vi.useRealTimers()
  vi.restoreAllMocks()
})

it('records the type and place of an error, and never its message or whose it is', () => {
  const calls = start()

  throwError(
    failure(
      new TypeError('Private milk'),
      `TypeError: Private milk\n    at x (${ASSETS}/index-B1_x.js:12:345)\n    at y (${ASSETS}/index-B1_x.js:1:2)`,
    ),
  )

  expect(changes(calls)).toEqual([
    {
      method: 'POST',
      path: '/browser-errors',
      body: { type: 'TypeError', place: 'index-B1_x.js:12:345' },
    },
  ])
  expect(calls[0]?.headers.get('Authorization')).toBeNull()
})

it('records promises that nothing caught, and errors that only have a position', () => {
  const calls = start()

  reject(failure(new DOMException('Full', 'QuotaExceededError'), `at ${ASSETS}/a.js:1:2`))
  throwError(null, { filename: `${ASSETS}/b.js`, lineno: 3, colno: 4 })

  expect(calls.map((call) => call.body)).toEqual([
    { type: 'DOMException', place: 'a.js:1:2' },
    { type: 'Error', place: 'b.js:3:4' },
  ])
})

it('leaves out errors from elsewhere, and refused requests', () => {
  const calls = start()

  throwError(failure(new Error('x'), 'Error: x\n    at chrome-extension://abc/assets/index.js:1:2'))
  throwError(null, { message: 'Script error.' })
  reject('just text')
  reject(failure(new ApiError(500, 'x'), `at ${ASSETS}/a.js:1:2`))

  expect(calls).toHaveLength(0)
})

it('records each place once, and at most 5 of them', () => {
  const calls = start()

  for (const line of [1, 1, 2, 3, 4, 5, 6, 7]) {
    throwError(failure(new Error('x'), `at ${ASSETS}/a.js:${line}:1`))
  }

  expect(calls).toHaveLength(5)
})

it('records how long the page took once it has loaded', () => {
  const calls = start()
  setReady('interactive')

  recordLoadTime()
  vi.runAllTimers()
  expect(calls).toHaveLength(0)

  window.dispatchEvent(new Event('load'))
  vi.runAllTimers()
  expect(changes(calls)).toEqual([{ method: 'POST', path: '/page-loads', body: { ms: 812 } }])
})

it('records a page that had already loaded', () => {
  const calls = start()
  setReady('complete')

  recordLoadTime()
  vi.runAllTimers()

  expect(calls).toHaveLength(1)
})

it.each([
  ['began', 'hidden', 'visible'],
  ['ended', 'visible', 'hidden'],
] as const)('leaves out a page that %s loading in the background', (_when, before, after) => {
  const calls = start()
  setReady('interactive')
  show(before)
  recordLoadTime()

  show(after)
  window.dispatchEvent(new Event('load'))
  vi.runAllTimers()

  expect(calls).toHaveLength(0)
})
