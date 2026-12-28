export interface Config {
  environment: string
  signInHost: string
  userPoolClientId: string
  userPoolId: string
}

/**
 * Read at runtime, so that dev and prod can use the same build. Terraform writes the deployed file, and
 * public/config.json is only for local development. See infra/web.tf.
 */
export async function loadConfig(): Promise<Config> {
  const response = await fetch('/config.json')
  if (!response.ok) throw new Error(`config.json answered ${response.status}.`)

  return response.json()
}
