import { cx } from '@/lib/cx'

/** The leaf shape that marks a type, in the colour of its first category. */
export function TypeIcon({ color, className }: { color: string | undefined; className: string }) {
  return (
    <span
      aria-hidden
      className={cx('shrink-0 rounded-[999px_999px_999px_8px] bg-accent', className)}
      style={{ background: color }}
    />
  )
}
