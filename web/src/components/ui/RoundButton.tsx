import type { ComponentProps, ReactNode } from 'react'
import { cx } from '@/lib/cx'

interface RoundButtonProps extends Omit<ComponentProps<'button'>, 'className'> {
  label: string
  /** Styles the circle that is seen, which can be smaller than the button. */
  circle?: string
  children: ReactNode
}

/** A button that holds only a symbol. The part that can be tapped is always 44px. */
export function RoundButton({ label, circle = 'size-11', children, ...rest }: RoundButtonProps) {
  return (
    <button
      type="button"
      aria-label={label}
      className="group grid size-11 shrink-0 place-items-center rounded-full disabled:opacity-30"
      {...rest}
    >
      <span
        aria-hidden
        className={cx(
          'grid place-items-center rounded-full transition-colors group-enabled:group-hover:bg-ink/7',
          circle,
        )}
      >
        {children}
      </span>
    </button>
  )
}
