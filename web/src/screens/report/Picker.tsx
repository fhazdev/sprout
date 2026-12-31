import { cx } from '@/lib/cx'

interface PickerProps<T> {
  label: string
  options: ReadonlyArray<{ value: T; label: string }>
  value: T
  onChange: (value: T) => void
}

/** A row of choices with one picked. */
export function Picker<T extends string | number>({
  label,
  options,
  value,
  onChange,
}: PickerProps<T>) {
  return (
    <fieldset aria-label={label} className="flex min-w-0 gap-1">
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          aria-pressed={option.value === value}
          onClick={() => onChange(option.value)}
          className={cx(
            'min-h-[44px] flex-1 rounded-full px-2 text-[13px] transition-colors',
            option.value === value ? 'bg-accent-200 text-accent-800' : 'text-ink/65 hover:bg-ink/7',
          )}
        >
          {option.label}
        </button>
      ))}
    </fieldset>
  )
}
