import { expect, it, vi } from 'vitest'
import { accessToken } from '@/auth/cognito'
import { json, noContent, problem, serve } from '@/test/api'
import { ApiError, api, fieldMessage } from './client'

async function failure(request: Promise<unknown>): Promise<ApiError> {
  const error = await request.catch((reason: unknown) => reason)
  if (!(error instanceof ApiError)) throw new Error('It did not fail with an ApiError.')
  return error
}

it('sends the token, the app version and the body', async () => {
  const calls = serve({ 'POST /lists': { id: 'gro' } })

  await expect(api.post('/lists', { name: 'Groceries' })).resolves.toEqual({ id: 'gro' })

  expect(calls[0]?.headers.get('Authorization')).toBe('Bearer a-token')
  // The API ignores a version in any other format.
  expect(calls[0]?.headers.get('X-Sprout-Client')).toMatch(/^web\/[0-9.]{1,20}$/)
  expect(calls[0]?.headers.get('Content-Type')).toBe('application/json')
  expect(calls[0]?.body).toEqual({ name: 'Groceries' })
})

it('gives nothing for an answer without content', async () => {
  serve({ 'DELETE /lists/gro': noContent })

  await expect(api.delete('/lists/gro')).resolves.toBeUndefined()
})

it('passes on what the API says is wrong', async () => {
  serve({
    'PUT /lists/gro': () =>
      problem(400, 'validation_failed', 'Something is not valid.', { name: ['Give it a name.'] }),
  })

  const error = await failure(api.put('/lists/gro', {}))

  expect(error).toMatchObject({ status: 400, code: 'validation_failed' })
  expect(fieldMessage(error, 'name')).toBe('Give it a name.')
  expect(fieldMessage(error, 'other')).toBe('Something is not valid.')
})

it("knows API Gateway's own refusal, which is not in the API's format", async () => {
  serve({ 'GET /lists': () => json({ message: 'Unauthorized' }, 401) })

  expect((await failure(api.get('/lists'))).isSignedOut).toBe(true)
})

it('says so when the server cannot be reached', async () => {
  vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')))
  expect(await failure(api.get('/lists'))).toMatchObject({
    status: 0,
    message: 'Sprout could not reach the server. Try again.',
  })
})

it('says so when the server answers with an error of its own', async () => {
  serve({ 'GET /lists': () => new Response('<html>', { status: 502 }) })
  expect(await failure(api.get('/lists'))).toMatchObject({
    status: 502,
    message: 'Something went wrong on our side. Try again.',
  })
})

it('asks nothing of the API when nobody is signed in', async () => {
  const calls = serve({})
  vi.mocked(accessToken).mockResolvedValue(null)

  expect((await failure(api.get('/lists'))).isSignedOut).toBe(true)
  expect(calls).toHaveLength(0)
})

it('has a message for errors from anywhere else, and none without an error', () => {
  expect(fieldMessage(new Error('Oh no.'), 'name')).toBe('Oh no.')
  expect(fieldMessage(null, 'name')).toBeUndefined()
})
