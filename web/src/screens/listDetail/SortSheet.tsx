import { Link } from 'react-router'
import type { List, SortMode } from '@/api/types'
import { Sheet } from '@/components/ui/Sheet'
import { cx } from '@/lib/cx'

interface SortSheetProps {
  list: List
  onClose: () => void
  onChange: (sort: SortMode) => void
}

export function SortSheet({ list, onClose, onChange }: SortSheetProps) {
  const options: Array<{ sort: SortMode; label: string; note: string }> = [
    {
      sort: 'Category',
      label: 'By category (custom)',
      note: `${list.typeName} categories, ${list.myRole === 'Owner' ? 'your' : 'the owner’s'} order`,
    },
    { sort: 'MyOrder', label: 'My order', note: 'As you added them' },
    { sort: 'DueDate', label: 'Due date', note: 'Soonest first' },
    { sort: 'Alphabetical', label: 'Alphabetical', note: 'A to Z' },
  ]

  return (
    <Sheet onClose={onClose} title="Sort by">
      <ul className="mt-2 flex flex-col">
        {options.map(({ sort, label, note }) => {
          const selected = sort === list.sort

          return (
            <li key={sort}>
              <button
                type="button"
                aria-pressed={selected}
                onClick={() => {
                  onChange(sort)
                  onClose()
                }}
                className={cx(
                  'flex min-h-[56px] w-full items-center gap-3 rounded-full px-[18px] py-3 text-left transition-colors',
                  selected ? 'bg-accent-200' : 'hover:bg-ink/7',
                )}
              >
                <span
                  aria-hidden
                  className={cx(
                    'size-[18px] shrink-0 rounded-full border-[2.75px] border-accent',
                    selected && 'bg-accent',
                  )}
                />
                <span className="min-w-0">
                  <span className="block text-[14.5px]">{label}</span>
                  <span className="block text-[11.5px] text-ink/55">{note}</span>
                </span>
              </button>
            </li>
          )
        })}
      </ul>

      {list.myRole === 'Owner' && (
        <Link
          to={`/types/${list.listTypeId}`}
          className="mt-2 flex min-h-[44px] items-center justify-center rounded-full text-[13px] text-accent hover:bg-accent/10"
        >
          Edit this type’s categories
        </Link>
      )}
    </Sheet>
  )
}
