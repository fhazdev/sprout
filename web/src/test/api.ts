import { vi } from 'vitest'

interface Call {
  method: string
  /** Without "/api/v1". */
  path: string
  headers: Headers
  body: unknown
}

type Answer = Response | Promise<Response>
/** A body to answer with, or a function for anything else, such as a refusal. */
type Route = object | ((call: Call) => Answer)

export function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), { status })
}

export function noContent(): Response {
  return new Response(null, { status: 204 })
}

/** A refusal in the API's own format. */
export function problem(status: number, code: string, detail: string, errors?: object): Response {
  return json({ status, code, detail, errors }, status)
}

/** Stands in for the API. Returns the calls it gets, in order. */
export function serve(routes: Record<string, Route>): Call[] {
  const calls: Call[] = []

  vi.stubGlobal('fetch', async (url: string, init: RequestInit = {}) => {
    const call: Call = {
      method: init.method ?? 'GET',
      path: url.replace('/api/v1', ''),
      headers: new Headers(init.headers),
      body: typeof init.body === 'string' ? JSON.parse(init.body) : undefined,
    }
    calls.push(call)

    const route = routes[`${call.method} ${call.path}`]
    if (!route) throw new Error(`The test has no answer for ${call.method} ${call.path}.`)
    return typeof route === 'function' ? route(call) : json(route)
  })

  return calls
}

/** The calls that changed something. */
export function changes(calls: Call[]) {
  return calls
    .filter((call) => call.method !== 'GET')
    .map(({ method, path, body }) => ({ method, path, body }))
}
