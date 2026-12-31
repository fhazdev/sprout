import type { ReactNode } from 'react'

export function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section aria-label={title} className="flex flex-col gap-3">
      <h2 className="text-[20px]">{title}</h2>
      {children}
    </section>
  )
}

/** One question, with its answer. */
export function Card({
  title,
  note,
  children,
}: {
  title: string
  note?: string
  children: ReactNode
}) {
  return (
    <div className="flex flex-col gap-3 rounded-card bg-surface p-4">
      <div>
        <h3 className="text-[15px]">{title}</h3>
        {note && <p className="mt-1 text-[12.5px] leading-snug text-ink/65">{note}</p>}
      </div>
      {children}
    </div>
  )
}

export function Tiles({ children }: { children: ReactNode }) {
  return <dl className="flex gap-2">{children}</dl>
}

export function Tile({ label, value, note }: { label: string; value: string; note?: string }) {
  return (
    <div className="flex min-w-0 flex-1 flex-col rounded-md bg-surface px-3 py-2.5">
      <dt className="text-[12px] leading-snug text-ink/65">{label}</dt>
      <dd className="mt-auto text-[20px] leading-tight font-semibold">{value}</dd>
      {note && <dd className="text-[12px] leading-snug text-ink/65">{note}</dd>}
    </div>
  )
}

export function Nothing({ children }: { children: ReactNode }) {
  return <p className="text-[13px] text-ink/65">{children}</p>
}

interface RankedProps {
  rows: ReadonlyArray<{ name: string; value: number; note?: string }>
  format: (value: number) => string
  /** Shown if there are no rows. */
  nothing: string
}

/** Bars from the largest down. Every value is written out, so nothing is hidden behind a tap. */
export function Ranked({ rows, format, nothing }: RankedProps) {
  if (rows.length === 0) return <Nothing>{nothing}</Nothing>

  const most = Math.max(...rows.map((row) => row.value))

  return (
    <ol className="flex flex-col gap-3">
      {rows.map((row) => (
        <li key={row.name}>
          <div className="flex items-baseline justify-between gap-3 text-[13px]">
            <span className="min-w-0 break-words">{row.name}</span>
            <span className="shrink-0 font-semibold tabular-nums">{format(row.value)}</span>
          </div>
          <div aria-hidden className="mt-1 h-2">
            <div
              className="h-full min-w-[2px] rounded-r-[4px] bg-accent-600"
              style={{ width: `${most > 0 ? (row.value / most) * 100 : 0}%` }}
            />
          </div>
          {row.note && <p className="mt-1 text-[12px] leading-snug text-ink/65">{row.note}</p>}
        </li>
      ))}
    </ol>
  )
}

interface MeterProps {
  label: string
  used: number | null
  limit: number
  format: (value: number) => string
}

/** How much of a limit is used. */
export function Meter({ label, used, limit, format }: MeterProps) {
  const share = (used ?? 0) / limit

  return (
    <div>
      <div className="flex items-baseline justify-between gap-3 text-[13px]">
        <span>{label}</span>
        <span className="shrink-0 font-semibold">
          {used === null ? 'Unknown' : `${format(used)} of ${format(limit)}`}
        </span>
      </div>
      <div aria-hidden className="mt-1.5 h-2 overflow-hidden rounded-full bg-accent-300">
        <div
          className="h-full rounded-full bg-accent-700"
          style={{ width: `${Math.min(share, 1) * 100}%` }}
        />
      </div>
      {share >= 0.8 && (
        <p className="mt-1 text-[12px] font-semibold text-accent-800">
          <span aria-hidden>⚠ </span>
          {share >= 1 ? 'Over the limit' : 'Close to the limit'}
        </p>
      )}
    </div>
  )
}
