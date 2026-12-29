import { generateKeyPairSync, sign } from 'node:crypto'
import { createServer, type IncomingMessage } from 'node:http'
import { CLIENT_ID, SIGN_IN } from './settings.ts'

// Stands in for Cognito and Google, because Google blocks automated browsers. It lets anyone in as anyone, so it
// must stay in test code. The API checks its tokens in the same way as Cognito's.

const HOUR = 3600
const { publicKey, privateKey } = generateKeyPairSync('rsa', { modulusLength: 2048 })

const encode = (value: object) => Buffer.from(JSON.stringify(value)).toString('base64url')

function token(email: string, use: 'access' | 'id'): string {
  const now = Math.floor(Date.now() / 1000)
  const claims = {
    iss: SIGN_IN,
    sub: email,
    username: email,
    token_use: use,
    // Like Cognito's, only ID tokens have an audience.
    ...(use === 'access' ? { client_id: CLIENT_ID } : { aud: CLIENT_ID, email }),
    iat: now,
    exp: now + HOUR,
  }
  const content = `${encode({ alg: 'RS256', kid: 'e2e' })}.${encode(claims)}`

  return `${content}.${sign('sha256', Buffer.from(content), privateKey).toString('base64url')}`
}

function userInfo(request: IncomingMessage) {
  const claims = request.headers.authorization?.split('.')[1] ?? ''
  const { sub } = JSON.parse(Buffer.from(claims, 'base64url').toString())

  return { sub, email: sub, email_verified: 'true', name: sub.split('@')[0] }
}

const escapeHtml = (text: string | null) =>
  (text ?? '').replace(/[&"<]/g, (character) => `&#${character.charCodeAt(0)};`)

/** The email they type becomes the code that the web app swaps for tokens. */
const signInPage = (query: URLSearchParams) => `<!doctype html>
  <title>Stand-in for Google</title>
  <form action="${escapeHtml(query.get('redirect_uri'))}">
    <input type="hidden" name="state" value="${escapeHtml(query.get('state'))}">
    <label>Email <input name="code"></label>
    <button>Sign in</button>
  </form>`

const signedOutPage = (query: URLSearchParams) => `<!doctype html>
  <title>Signing out</title>
  <meta http-equiv="refresh" content="0; url=${escapeHtml(query.get('logout_uri'))}">`

async function readBody(request: IncomingMessage): Promise<URLSearchParams> {
  let body = ''
  for await (const chunk of request) body += chunk
  return new URLSearchParams(body)
}

async function answer(request: IncomingMessage): Promise<object | string | undefined> {
  const { pathname, searchParams } = new URL(request.url ?? '/', SIGN_IN)

  switch (pathname) {
    case '/.well-known/openid-configuration':
      return { issuer: SIGN_IN, jwks_uri: `${SIGN_IN}/keys`, userinfo_endpoint: `${SIGN_IN}/user` }
    case '/keys':
      return {
        keys: [{ ...publicKey.export({ format: 'jwk' }), kid: 'e2e', use: 'sig', alg: 'RS256' }],
      }
    case '/user':
      return userInfo(request)
    case '/oauth2/authorize':
      return signInPage(searchParams)
    case '/oauth2/token': {
      const email = (await readBody(request)).get('code') ?? ''
      return { access_token: token(email, 'access'), id_token: token(email, 'id') }
    }
    case '/logout':
      return signedOutPage(searchParams)
  }
}

createServer(async (request, response) => {
  const body = await answer(request)
  const isPage = typeof body === 'string'

  response.writeHead(body ? 200 : 404, {
    'Content-Type': isPage ? 'text/html' : 'application/json',
  })
  response.end(isPage ? body : JSON.stringify(body))
}).listen(new URL(SIGN_IN).port)
