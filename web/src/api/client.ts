import { accessToken } from '@/auth/cognito'
import type { RecordBrowserErrorRequest, RecordPageLoadRequest } from './types'

/** The API's problem details (RFC 9457). API Gateway's own refusals have none of these fields. */
interface Problem {
  detail?: string
  code?: string
  errors?: Record<string, string[]>
}

/** A request that failed. Its message can be shown as it is. */
export class ApiError extends Error {
  /** 0 if the server could not be reached. */
  readonly status: number
  readonly code: string | undefined
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, problem: Problem = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = problem.code
    this.fieldErrors = problem.errors ?? {}
  }

  get isSignedOut(): boolean {
    return this.status === 401
  }

  get isNotFound(): boolean {
    return this.status === 404
  }

  get isNotApproved(): boolean {
    return this.code === 'not_approved'
  }
}

/** The message for one field, or the general one. Undefined if there is no error. */
export function fieldMessage(error: Error | null, field: string): string | undefined {
  if (error instanceof ApiError) return error.fieldErrors[field]?.[0] ?? error.message
  return error?.message
}

const UNREACHABLE = 'Sprout could not reach the server. Try again.'
const SERVER_ERROR = 'Something went wrong on our side. Try again.'
const SIGNED_OUT = 'Please sign in again.'

const CLIENT = { 'X-Sprout-Client': `web/${__APP_VERSION__}` }

async function send(
  method: string,
  path: string,
  token: string,
  body?: unknown,
  signal?: AbortSignal,
): Promise<Response> {
  const headers: Record<string, string> = {
    ...CLIENT,
    Authorization: `Bearer ${token}`,
  }
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  try {
    return await fetch(`/api/v1${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal,
    })
  } catch (error) {
    if (signal?.aborted) throw error
    throw new ApiError(0, UNREACHABLE)
  }
}

function fallbackMessage(status: number): string {
  if (status === 401) return SIGNED_OUT
  return status >= 500 ? SERVER_ERROR : 'That did not work.'
}

async function toApiError(response: Response): Promise<ApiError> {
  const problem: Problem = await response.json().catch(() => ({}))

  return new ApiError(response.status, problem.detail ?? fallbackMessage(response.status), problem)
}

async function request<T>(
  method: string,
  path: string,
  body?: unknown,
  signal?: AbortSignal,
): Promise<T> {
  const token = await accessToken()
  if (!token) throw new ApiError(401, SIGNED_OUT)

  const response = await send(method, path, token, body, signal)
  if (!response.ok) throw await toApiError(response)

  return response.status === 204 ? (undefined as T) : response.json()
}

/** Sends something that anyone can send. It says nothing about who they are, and nobody is told if it fails. */
async function record(path: string, body?: object): Promise<void> {
  await fetch(`/api/v1${path}`, {
    method: 'POST',
    headers: body ? { ...CLIENT, 'Content-Type': 'application/json' } : CLIENT,
    body: body && JSON.stringify(body),
    // Signing in leaves the page, and this lets it finish.
    keepalive: true,
  }).catch(() => {})
}

export const recordVisit = () => record('/visits')

export const recordPageLoad = (pageLoad: RecordPageLoadRequest) => record('/page-loads', pageLoad)

export const recordBrowserError = (error: RecordBrowserErrorRequest) =>
  record('/browser-errors', error)

export const api = {
  get: <T>(path: string, signal?: AbortSignal) => request<T>('GET', path, undefined, signal),
  post: <T>(path: string, body?: unknown) => request<T>('POST', path, body),
  put: <T = void>(path: string, body: unknown) => request<T>('PUT', path, body),
  delete: <T = void>(path: string) => request<T>('DELETE', path),
}
