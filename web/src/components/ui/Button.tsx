import type { ComponentProps } from 'react'
import { cx } from '@/lib/cx'

const variants = {
  primary: 'bg-accent text-ground hover:bg-accent-600 active:bg-accent-700',
  danger: 'bg-accent-800 text-ground hover:bg-accent-900 active:bg-accent-900',
  secondary: 'border border-divider bg-ground text-ink hover:bg-ink/7 active:bg-ink/14',
  ghost: 'text-accent hover:bg-accent/10 active:bg-accent/18',
  quiet: 'text-ink/55 hover:bg-ink/7 active:bg-ink/14',
}

const sizes = {
  normal: 'min-h-[52px] px-4 text-[15px]',
  small: 'min-h-[44px] px-3 text-[13px]',
}

interface ButtonProps extends ComponentProps<'button'> {
  variant?: keyof typeof variants
  size?: keyof typeof sizes
}

// Set the size here and not with className, because Tailwind decides which of two sizes wins.

export function Button({
  variant = 'primary',
  size = 'normal',
  className,
  type = 'button',
  ...rest
}: ButtonProps) {
  return (
    <button
      type={type}
      className={cx(
        'font-heading inline-flex items-center justify-center gap-1.5 rounded-full leading-tight transition-colors',
        'disabled:cursor-not-allowed disabled:opacity-45',
        variants[variant],
        sizes[size],
        className,
      )}
      {...rest}
    />
  )
}
