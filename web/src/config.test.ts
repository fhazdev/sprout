import { expect, it, vi } from 'vitest'
import { loadConfig } from './config'

it('reads the settings that were deployed with the app', async () => {
  const config = { environment: 'dev' }
  vi.stubGlobal('fetch', async () => new Response(JSON.stringify(config)))

  await expect(loadConfig()).resolves.toEqual(config)
})

it('fails when there are no settings', async () => {
  vi.stubGlobal('fetch', async () => new Response('', { status: 403 }))

  await expect(loadConfig()).rejects.toThrow('config.json answered 403.')
})
