import { spawn, spawnSync } from 'node:child_process'
import { API, CLIENT_ID, DATABASE, OWNER, SIGN_IN } from './settings.ts'

// Starts the real API with an empty database of its own, next to the one for local development.

const root = new URL('../../..', import.meta.url)
const connection = `Host=localhost;Port=5434;Database=${DATABASE};Username=sprout;Password=sprout`

function run(command: string, ...args: string[]) {
  const { status, error } = spawnSync(command, args, { cwd: root, stdio: 'inherit' })
  if (status !== 0) throw error ?? new Error(`"${command} ${args[0]}" failed.`)
}

const drop = `DROP DATABASE IF EXISTS ${DATABASE} WITH (FORCE)`
run('docker', 'compose', 'up', '--detach', '--wait', 'db')
run('docker', 'compose', 'exec', '-T', 'db', 'psql', '--username=sprout', '--command', drop)

// Release, so that it does not replace the files of an API that is running for local development.
const release = ['--configuration', 'Release']
const project = 'api/src/Sprout.Api'
const update = ['ef', 'database', 'update', '--project', 'api/src/Sprout.Infrastructure']
run('dotnet', 'tool', 'restore')
run('dotnet', ...update, '--startup-project', project, ...release, '--connection', connection)

const server = spawn(
  'dotnet',
  ['run', '--project', project, ...release, '--no-build', '--no-launch-profile'],
  {
    cwd: root,
    stdio: 'inherit',
    env: {
      ...process.env,
      // Nothing comes from the settings for local development, which use dev's sign-in.
      ASPNETCORE_ENVIRONMENT: 'Production',
      ASPNETCORE_URLS: API,
      ConnectionStrings__Sprout: connection,
      Authentication__Schemes__Bearer__Authority: SIGN_IN,
      Authentication__Schemes__Bearer__RequireHttpsMetadata: 'false',
      Authentication__Schemes__Bearer__ValidAudiences__0: CLIENT_ID,
      Access__OwnerEmail: OWNER,
      Access__SampleLists: 'true',
    },
  },
)
server.on('exit', (code) => process.exit(code ?? 1))
