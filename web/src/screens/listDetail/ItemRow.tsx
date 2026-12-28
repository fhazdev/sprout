import { useId } from 'react'
import type { Category, Item } from '@/api/types'
import { RoundButton } from '@/components/ui/RoundButton'
import { cx } from '@/lib/cx'
import { formatDue } from './rows'

// The API's limits.
const MIN_QUANTITY = 1
const MAX_QUANTITY = 999

const stepperCircle = 'size-8 border border-divider bg-ground text-[15px] leading-none text-ink/70'

interface ItemRowProps {
  item: Item
  /** Colours the checkbox, even when the chip is hidden. */
  category: Category | undefined
  showChip?: boolean
  onToggle: () => void
  onEdit: () => void
  /** Without this, the row has no quantity buttons. */
  onQuantityChange?: (quantity: number) => void
}

export function ItemRow({
  item,
  category,
  showChip = true,
  onToggle,
  onEdit,
  onQuantityChange,
}: ItemRowProps) {
  const detailsId = useId()
  const color = category?.color ?? 'var(--color-accent)'
  const chip = showChip ? category : undefined

  return (
    <li
      className={cx(
        'flex items-start gap-3.5 px-1 py-3',
        !item.isCompleted && 'border-b border-hairline',
      )}
    >
      {/* The circle is 26px, and the label around it makes the whole 44px tappable. */}
      <label className="-m-[9px] grid size-11 shrink-0 cursor-pointer place-items-center rounded-full has-focus-visible:outline-2 has-focus-visible:outline-accent">
        <input
          type="checkbox"
          className="sr-only"
          aria-label={item.text}
          checked={item.isCompleted}
          onChange={onToggle}
        />
        <span
          aria-hidden
          className="grid size-[26px] place-items-center rounded-full border-[2.75px] transition-colors"
          style={{ borderColor: color, background: item.isCompleted ? color : undefined }}
        >
          {item.isCompleted && (
            <span className="mt-[-3px] h-[6px] w-[11px] -rotate-45 border-b-[2.75px] border-l-[2.75px] border-ground" />
          )}
        </span>
      </label>

      <button
        type="button"
        aria-label={`Edit ${item.text}`}
        aria-describedby={chip || item.dueOn ? detailsId : undefined}
        aria-haspopup="dialog"
        onClick={onEdit}
        className="-my-2.5 min-h-[44px] min-w-0 flex-1 rounded-lg pt-[13px] pb-2.5 text-left"
      >
        <span
          className={cx(
            'block text-[15.5px] leading-[1.3] break-words',
            item.isCompleted && 'line-through opacity-45',
          )}
        >
          {item.text}
        </span>
        {(chip || item.dueOn) && (
          <span id={detailsId} className="mt-[5px] flex flex-wrap items-center gap-2 text-[11px]">
            {chip && (
              <span
                className="inline-flex items-center gap-[5px] rounded-full px-[9px] py-[3px]"
                style={{ background: chip.tint, color: chip.deep }}
              >
                <span
                  aria-hidden
                  className="size-2 rounded-full"
                  style={{ background: chip.color }}
                />
                {chip.name}
              </span>
            )}
            {item.dueOn && <span className="text-ink/50">{formatDue(item.dueOn)}</span>}
          </span>
        )}
      </button>

      {onQuantityChange && (
        <div className="-my-1.5 -mr-1.5 flex shrink-0 items-center">
          <RoundButton
            label={`Fewer ${item.text}`}
            circle={stepperCircle}
            disabled={item.quantity <= MIN_QUANTITY}
            onClick={() => onQuantityChange(item.quantity - 1)}
          >
            −
          </RoundButton>
          <output
            aria-label={`Quantity of ${item.text}`}
            className="min-w-[22px] text-center text-[13px] text-ink/70 tabular-nums"
          >
            {item.quantity}
          </output>
          <RoundButton
            label={`More ${item.text}`}
            circle={stepperCircle}
            disabled={item.quantity >= MAX_QUANTITY}
            onClick={() => onQuantityChange(item.quantity + 1)}
          >
            ＋
          </RoundButton>
        </div>
      )}
    </li>
  )
}
