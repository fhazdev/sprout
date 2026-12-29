import { spawnSync } from 'node:child_process'
import { API_PROJECT, CONNECTION, DATABASE } from './settings.ts'

// Builds the API, and gives it an empty database next to the one for local development.

const root = new URL('../../..', import.meta.url)

function run(command: string, ...args: string[]) {
  const { status, error } = spawnSync(command, args, { cwd: root, stdio: 'inherit' })
  if (status !== 0) throw error ?? new Error(`"${command} ${args[0]}" failed.`)
}

const drop = `DROP DATABASE IF EXISTS ${DATABASE} WITH (FORCE)`
run('docker', 'compose', 'up', '--detach', '--wait', '--quiet-pull', 'db')
run('docker', 'compose', 'exec', '-T', 'db', 'psql', '--username=sprout', '--command', drop)

// Release, so that it does not replace the files of an API that is running for local development.
run('dotnet', 'build', API_PROJECT, '--configuration', 'Release')
run('dotnet', 'tool', 'restore')

const projects = ['--project', 'api/src/Sprout.Infrastructure', '--startup-project', API_PROJECT]
const options = ['--configuration', 'Release', '--no-build', '--connection', CONNECTION]
run('dotnet', 'ef', 'database', 'update', ...projects, ...options)
