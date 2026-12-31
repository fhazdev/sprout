import { type KeyboardEvent, type PointerEvent, useState } from 'react'
import { cx } from '@/lib/cx'

export interface Point {
  /** Names the point in full, such as "Tue, Mar 9". */
  name: string
  /** Its name under the axis, such as "Mar 9". */
  tick: string
  value: number
}

interface ColumnChartProps {
  label: string
  /** From the oldest to the newest. */
  points: readonly Point[]
  format: (value: number) => string
}

/** The next 1, 2 or 5 followed by zeros, so that the axis ends on a round number. */
export function roundUp(value: number): number {
  if (value <= 0) return 1
  const power = 10 ** Math.floor(Math.log10(value))
  return ([1, 2, 5, 10].find((step) => step * power >= value) ?? 10) * power
}

/**
 * A value for each point in time. One point is always picked, and written out above the columns: the newest one, until
 * someone points at another or uses the arrow keys.
 */
export function ColumnChart({ label, points, format }: ColumnChartProps) {
  const [chosen, setChosen] = useState<number>()
  const last = points.length - 1
  const picked = Math.min(chosen ?? last, last)
  const point = points[picked]
  if (!point) return null

  const top = roundUp(Math.max(...points.map(({ value }) => value)))

  const onPointer = (event: PointerEvent<HTMLElement>) => {
    const { left, width } = event.currentTarget.getBoundingClientRect()
    const index = Math.floor(((event.clientX - left) / width) * points.length)
    setChosen(Math.max(0, Math.min(index, last)))
  }

  const onKeyDown = (event: KeyboardEvent) => {
    const next = {
      ArrowLeft: picked - 1,
      ArrowDown: picked - 1,
      ArrowRight: picked + 1,
      ArrowUp: picked + 1,
      Home: 0,
      End: last,
    }[event.key]
    if (next === undefined) return

    event.preventDefault()
    setChosen(Math.max(0, Math.min(next, last)))
  }

  return (
    <div>
      <p aria-hidden className="mb-2 text-[13px] text-ink/65">
        <strong className="text-[15px] font-semibold text-ink">{format(point.value)}</strong>{' '}
        {point.name}
      </p>

      <div className="flex gap-2">
        <div
          role="slider"
          tabIndex={0}
          aria-label={label}
          aria-valuemin={0}
          aria-valuemax={last}
          aria-valuenow={picked}
          aria-valuetext={`${point.name}: ${format(point.value)}`}
          onPointerMove={onPointer}
          onPointerDown={onPointer}
          onPointerLeave={(event) => event.pointerType === 'mouse' && setChosen(undefined)}
          onKeyDown={onKeyDown}
          className="flex h-[120px] flex-1 cursor-crosshair touch-pan-y items-end gap-[2px] border-y border-divider"
        >
          {points.map(({ name, value }, index) => (
            <div key={name} className="flex h-full min-w-0 flex-1 items-end justify-center">
              <div
                className={cx(
                  'w-full max-w-[24px] rounded-t-[4px]',
                  index === picked ? 'bg-accent-800' : 'bg-accent-600',
                )}
                style={{ height: `${(value / top) * 100}%`, minHeight: value > 0 ? 2 : 0 }}
              />
            </div>
          ))}
        </div>
        <div
          aria-hidden
          className="flex shrink-0 flex-col justify-between text-[11px] leading-none text-ink/65 tabular-nums"
        >
          <span>{format(top)}</span>
          <span>{format(0)}</span>
        </div>
      </div>

      <div aria-hidden className="mt-1.5 flex justify-between text-[11px] text-ink/65">
        <span>{points[0]?.tick}</span>
        {last > 0 && <span>{points[last]?.tick}</span>}
      </div>

      <details className="mt-1 text-[13px]">
        <summary className="flex min-h-[44px] cursor-pointer items-center text-accent-700">
          Show as a table
        </summary>
        <table className="w-full">
          <caption className="sr-only">{label}</caption>
          <tbody>
            {points.map(({ name, value }) => (
              <tr key={name} className="border-t border-hairline">
                <th scope="row" className="py-1.5 text-left font-normal">
                  {name}
                </th>
                <td className="py-1.5 text-right tabular-nums">{format(value)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </details>
    </div>
  )
}
