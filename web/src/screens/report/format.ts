import { plural } from '@/lib/plural'

const LOCALE = 'en-US'

/** 1,234 or 1.5 */
export const number = (value: number) =>
  value.toLocaleString(LOCALE, { maximumFractionDigits: value < 100 ? 1 : 0 })

/** "0.4%". A share that is not quite nothing never looks like nothing. */
export function percent(share: number): string {
  if (share > 0 && share < 0.001) return 'under 0.1%'
  return share.toLocaleString(LOCALE, { style: 'percent', maximumFractionDigits: 1 })
}

export const dollars = (value: number) =>
  value.toLocaleString(LOCALE, { style: 'currency', currency: 'USD' })

/** "640 ms", "1.2 s" or "3.5 min" */
export function duration(ms: number): string {
  if (ms >= 60_000) return `${number(ms / 60_000)} min`
  if (ms >= 1000) return `${number(ms / 1000)} s`
  return `${number(ms)} ms`
}

const UNITS = ['bytes', 'KB', 'MB', 'GB']

export function bytes(value: number): string {
  let size = value
  let unit = 0
  while (Math.abs(size) >= 1000 && unit < UNITS.length - 1) {
    size /= 1000
    unit++
  }
  return `${number(size)} ${UNITS[unit]}`
}

export const requests = (count: number) => plural(count, 'request').replace(/^\d+/, number(count))

/** The API's times are already the app owner's own, so they are read as if they were this browser's. */
function local(time: string): Date {
  return new Date(time.includes('T') ? time : `${time}T00:00:00`)
}

const formatted = (options: Intl.DateTimeFormatOptions) => (time: string) =>
  local(time).toLocaleString(LOCALE, options)

/** "Mar 9" */
export const shortDay = formatted({ month: 'short', day: 'numeric' })
/** "Tue, Mar 9" */
export const longDay = formatted({ weekday: 'short', month: 'short', day: 'numeric' })
/** "Mar 9, 2027" */
export const fullDay = formatted({ month: 'short', day: 'numeric', year: 'numeric' })
/** "Tue, Mar 9, 11 PM" */
export const hour = formatted({
  weekday: 'short',
  month: 'short',
  day: 'numeric',
  hour: 'numeric',
})
/** "Mar 9, 11:05 PM" */
export const minute = formatted({
  month: 'short',
  day: 'numeric',
  hour: 'numeric',
  minute: '2-digit',
})
/** "Mar 2027" */
export const month = formatted({ month: 'short', year: 'numeric' })
export const year = formatted({ year: 'numeric' })
