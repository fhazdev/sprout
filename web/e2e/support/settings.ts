// Not the ports of local development, so that both can run at once. 5434 is the Postgres in compose.yaml.
export const WEB = 'http://localhost:4173'
export const API = 'http://localhost:5181'
export const SIGN_IN = 'http://localhost:5182'

export const DATABASE = 'sprout_e2e'
export const CLIENT_ID = 'sprout-e2e'
export const OWNER = 'owner@example.com'
