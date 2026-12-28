import { type SubmitEvent, useState } from 'react'
import { useParams } from 'react-router'
import { fieldMessage } from '@/api/client'
import {
  useAddCategory,
  useDeleteCategory,
  useListTypes,
  useMoveCategory,
  useRenameCategory,
  useRenameListType,
  useSetHasQuantities,
} from '@/api/hooks'
import type { Category, ListType } from '@/api/types'
import { BackLink } from '@/components/layout/BackLink'
import { Button } from '@/components/ui/Button'
import { Icon } from '@/components/ui/Icon'
import { Input } from '@/components/ui/Input'
import { RenameForm } from '@/components/ui/RenameForm'
import { RoundButton } from '@/components/ui/RoundButton'
import { Sheet } from '@/components/ui/Sheet'
import { ErrorState, RowSkeleton } from '@/components/ui/States'

const moves = [
  { direction: 'Up', symbol: '▲' },
  { direction: 'Down', symbol: '▼' },
] as const

interface RenameCategoryProps {
  listTypeId: string
  category: Category
  onClose: () => void
}

function RenameCategory({ listTypeId, category, onClose }: RenameCategoryProps) {
  const rename = useRenameCategory(listTypeId)

  return (
    <RenameForm
      name={category.name}
      maxLength={60}
      error={rename.error}
      isSaving={rename.isPending}
      onSave={(name) => rename.mutate({ categoryId: category.id, name }, { onSuccess: onClose })}
      onClose={onClose}
    />
  )
}

function RenameTypeSheet({ type, onClose }: { type: ListType; onClose: () => void }) {
  const rename = useRenameListType(type.id)

  return (
    <Sheet onClose={onClose} title="Rename list type">
      <div className="mt-3 flex px-1">
        <RenameForm
          name={type.name}
          maxLength={80}
          error={rename.error}
          isSaving={rename.isPending}
          onSave={(name) => rename.mutate(name, { onSuccess: onClose })}
          onClose={onClose}
        />
      </div>
    </Sheet>
  )
}

/** One type's settings and categories. Their order here is the "By category" sort for every list of the type. */
export function TypeCategoriesScreen() {
  const { listTypeId = '' } = useParams()
  const { data: types, isPending, error, refetch } = useListTypes()
  const addCategory = useAddCategory(listTypeId)
  const moveCategory = useMoveCategory(listTypeId)
  const deleteCategory = useDeleteCategory(listTypeId)
  const setHasQuantities = useSetHasQuantities(listTypeId)
  const [newName, setNewName] = useState('')
  const [editingId, setEditingId] = useState<string>()
  const [isRenamingType, setIsRenamingType] = useState(false)

  const type = types?.find((candidate) => candidate.id === listTypeId)

  function add(event: SubmitEvent) {
    event.preventDefault()
    if (!newName.trim()) return

    addCategory.mutate(newName.trim(), { onSuccess: () => setNewName('') })
  }

  if (!type) {
    return (
      <main className="flex-1 px-5 pt-3">
        <BackLink to="/types" label="List types" />
        {isPending ? (
          <RowSkeleton rows={4} />
        ) : (
          <ErrorState
            error={error ?? new Error('That list type could not be found.')}
            onRetry={() => void refetch()}
          />
        )}
      </main>
    )
  }

  return (
    <>
      <header className="shrink-0 bg-surface px-5 pt-3 pb-4">
        <BackLink to="/types" label="List types" />
        <div className="mt-1 flex items-start gap-1">
          <h1 className="min-w-0 text-[26px] break-words">{type.name}</h1>
          <RoundButton
            label={`Rename ${type.name}`}
            circle="size-11 text-ink/45"
            aria-haspopup="dialog"
            onClick={() => setIsRenamingType(true)}
          >
            <Icon name="edit" size={17} />
          </RoundButton>
        </div>
        <p className="text-[12.5px] text-ink/60">
          {type.categories.length > 0
            ? 'This order is what “By category” sorts on, for every list of this type.'
            : 'Categories are optional. Without any, lists of this type are plain checklists.'}
        </p>
      </header>

      <main className="scrollbar-none flex-1 overflow-y-auto px-5 pt-4 pb-4">
        <label className="flex min-h-[66px] cursor-pointer items-center gap-3.5 rounded-card bg-surface px-3.5 py-3 has-focus-visible:outline-2 has-focus-visible:outline-accent">
          <span className="min-w-0 flex-1">
            <span className="font-heading block text-[15.5px]">Quantities</span>
            <span className="block text-[11.5px] text-ink/55">
              Show how many of each item you need.
            </span>
          </span>
          <input
            type="checkbox"
            aria-label="Quantities"
            className="peer sr-only"
            checked={type.hasQuantities}
            disabled={setHasQuantities.isPending}
            onChange={(event) => setHasQuantities.mutate(event.target.checked)}
          />
          <span
            aria-hidden
            className="flex h-[30px] w-[52px] shrink-0 rounded-full bg-ink/20 p-[3px] transition-colors peer-checked:justify-end peer-checked:bg-accent"
          >
            <span className="size-6 rounded-full bg-ground" />
          </span>
        </label>
        <ErrorState error={setHasQuantities.error} />

        <h2 className="label-micro mt-5 mb-2 px-1">Categories</h2>
        <ul className="flex flex-col gap-2.5">
          {type.categories.map((category, index) => (
            <li
              key={category.id}
              className="flex min-h-[66px] items-center gap-2.5 rounded-card bg-surface px-3.5 py-3"
            >
              {editingId !== category.id && (
                <span className="font-heading w-3 shrink-0 text-[13px] text-ink/45">
                  {index + 1}
                </span>
              )}
              <span
                aria-hidden
                className="size-8 shrink-0 rounded-full"
                style={{ background: category.color }}
              />

              {editingId === category.id ? (
                <RenameCategory
                  listTypeId={listTypeId}
                  category={category}
                  onClose={() => setEditingId(undefined)}
                />
              ) : (
                <>
                  <button
                    type="button"
                    aria-label={`Rename ${category.name}`}
                    onClick={() => setEditingId(category.id)}
                    className="font-heading min-h-[44px] min-w-0 flex-1 truncate text-left text-[15.5px] transition-colors hover:text-accent"
                  >
                    {category.name}
                  </button>
                  <div className="-mr-2 flex shrink-0">
                    {moves.map(({ direction, symbol }) => {
                      const isAtEnd =
                        index === (direction === 'Up' ? 0 : type.categories.length - 1)

                      return (
                        <RoundButton
                          key={direction}
                          label={`Move ${category.name} ${direction.toLowerCase()}`}
                          circle="size-[38px] border border-divider bg-ground"
                          disabled={isAtEnd || moveCategory.isPending}
                          onClick={() =>
                            moveCategory.mutate({ categoryId: category.id, direction })
                          }
                        >
                          {symbol}
                        </RoundButton>
                      )
                    })}
                    <RoundButton
                      label={`Delete ${category.name}`}
                      circle="size-[38px] text-ink/45"
                      disabled={deleteCategory.isPending}
                      onClick={() => deleteCategory.mutate(category.id)}
                    >
                      ×
                    </RoundButton>
                  </div>
                </>
              )}
            </li>
          ))}
        </ul>

        {type.categories.length === 0 && (
          <p className="rounded-card bg-surface px-4 py-6 text-center text-[13px] text-ink/55">
            No categories.
            <br />
            Items on these lists sit in one plain list. Add one below to start grouping.
          </p>
        )}

        <div className="mt-3">
          <ErrorState error={moveCategory.error ?? deleteCategory.error} />
        </div>

        <form onSubmit={add} className="mt-1 flex items-start gap-2">
          <Input
            value={newName}
            onChange={(event) => setNewName(event.target.value)}
            placeholder="New category"
            aria-label="New category"
            maxLength={60}
            error={fieldMessage(addCategory.error, 'name')}
          />
          <Button
            type="submit"
            className="shrink-0"
            disabled={!newName.trim() || addCategory.isPending}
          >
            Add
          </Button>
        </form>
      </main>

      {isRenamingType && <RenameTypeSheet type={type} onClose={() => setIsRenamingType(false)} />}
    </>
  )
}
