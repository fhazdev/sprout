import { type SubmitEvent, useState } from 'react'
import { fieldMessage } from '@/api/client'
import { useDeleteItem, useSaveItem } from '@/api/hooks'
import type { Item, List } from '@/api/types'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { Sheet } from '@/components/ui/Sheet'
import { ErrorState } from '@/components/ui/States'
import { cx } from '@/lib/cx'

const chip = 'min-h-[44px] rounded-full px-3.5 text-[13px] transition-colors'

interface ItemSheetProps {
  list: List
  /** The item to edit. Without it, this adds a new one. */
  item?: Item
  onClose: () => void
}

export function ItemSheet({ list, item, onClose }: ItemSheetProps) {
  const saveItem = useSaveItem(list.id, item?.id)
  const deleteItem = useDeleteItem(list.id)
  const [text, setText] = useState(item?.text ?? '')
  const [categoryId, setCategoryId] = useState(item?.categoryId ?? null)
  const [dueOn, setDueOn] = useState(item?.dueOn ?? '')
  const isBusy = saveItem.isPending || deleteItem.isPending

  function save(event: SubmitEvent) {
    event.preventDefault()
    if (!item && !text.trim()) {
      onClose()
      return
    }

    // It stays open until the item is saved, so that nothing typed is lost if that fails.
    saveItem.mutate({ text: text.trim(), categoryId, dueOn: dueOn || null }, { onSuccess: onClose })
  }

  return (
    <Sheet onClose={onClose} title={item ? 'Edit item' : 'New item'}>
      <form onSubmit={save} className="mt-3 flex flex-col gap-3 px-1">
        <Input
          className="bg-ground"
          value={text}
          onChange={(event) => setText(event.target.value)}
          placeholder="What needs doing?"
          aria-label="What needs doing?"
          maxLength={500}
          error={fieldMessage(saveItem.error, 'text')}
        />

        {list.categories.length > 0 && (
          <fieldset>
            <legend className="label-micro mb-3 px-1">{list.typeName} categories</legend>
            <div className="flex flex-wrap gap-2">
              <button
                type="button"
                aria-pressed={categoryId === null}
                onClick={() => setCategoryId(null)}
                className={cx(
                  chip,
                  'border',
                  categoryId === null
                    ? 'border-neutral-700 bg-neutral-700 text-ground'
                    : 'border-divider text-neutral-700',
                )}
              >
                No category
              </button>
              {list.categories.map((category) => (
                <button
                  key={category.id}
                  type="button"
                  aria-pressed={category.id === categoryId}
                  onClick={() => setCategoryId(category.id)}
                  className={chip}
                  style={
                    category.id === categoryId
                      ? { background: category.color, color: 'var(--color-ground)' }
                      : { background: category.tint, color: category.deep }
                  }
                >
                  {category.name}
                </button>
              ))}
            </div>
          </fieldset>
        )}

        <label className="flex items-center justify-between gap-3 px-1 text-[12.5px] text-ink/55">
          Due date
          <input
            type="date"
            value={dueOn}
            onChange={(event) => setDueOn(event.target.value)}
            className="min-h-[50px] rounded-full border border-divider bg-ground px-3 text-[13px] text-ink"
          />
        </label>

        <div className="mt-1 flex gap-2">
          <Button variant="secondary" className="flex-1" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" className="flex-1" disabled={isBusy}>
            {item ? 'Save' : 'Add'}
          </Button>
        </div>

        {item && (
          <>
            <ErrorState error={deleteItem.error} />
            <Button
              variant="ghost"
              size="small"
              disabled={isBusy}
              onClick={() => deleteItem.mutate(item.id, { onSuccess: onClose })}
            >
              Delete item
            </Button>
          </>
        )}
      </form>
    </Sheet>
  )
}
