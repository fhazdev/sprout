import { type ComponentProps, useId } from 'react'
import { cx } from '@/lib/cx'

interface InputProps extends ComponentProps<'input'> {
  /** Shown under the field. */
  error?: string
}

export function Input({ error, className, ...rest }: InputProps) {
  const errorId = useId()

  return (
    <div className="w-full">
      <input
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? errorId : undefined}
        className={cx(
          'min-h-[50px] w-full rounded-full border px-3.5 text-sm transition-colors placeholder:text-ink/40',
          error
            ? 'border-accent-700'
            : 'border-divider hover:border-ink/45 focus-visible:border-accent',
          className ?? 'bg-surface',
        )}
        {...rest}
      />
      {error && (
        <p id={errorId} role="alert" className="mt-1.5 px-3.5 text-[11.5px] text-accent-700">
          {error}
        </p>
      )}
    </div>
  )
}
