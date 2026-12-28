const KEY = 'sprout.destination'
const HOME = '/lists'

/** Remembers where someone was going, because signing in leaves the page. */
export function saveDestination(path: string | undefined) {
  sessionStorage.setItem(KEY, path ?? HOME)
}

export function savedDestination(): string {
  return sessionStorage.getItem(KEY) ?? HOME
}
