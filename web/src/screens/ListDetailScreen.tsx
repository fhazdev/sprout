import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '@/api/client'
import {
  useList,
  useSetItemCompleted,
  useSetItemQuantity,
  useSetShowCompleted,
  useSetSort,
} from '@/api/hooks'
import type { Item, List, SortMode } from '@/api/types'
import { BackLink } from '@/components/layout/BackLink'
import { AvatarStack } from '@/components/ui/Avatar'
import { Icon } from '@/components/ui/Icon'
import { RoundButton } from '@/components/ui/RoundButton'
import { EmptyState, ErrorState, RowSkeleton } from '@/components/ui/States'
import { plural } from '@/lib/plural'
import { DeleteListSheet } from './listDetail/DeleteListSheet'
import { ItemRow } from './listDetail/ItemRow'
import { ItemSheet } from './listDetail/ItemSheet'
import { RenameListSheet } from './listDetail/RenameListSheet'
import { buildRows } from './listDetail/rows'
import { SortSheet } from './listDetail/SortSheet'

const sortLabels: Record<SortMode, string> = {
  Category: 'Category',
  MyOrder: 'My order',
  DueDate: 'Due date',
  Alphabetical: 'Alphabetical',
}

type OpenSheet = 'sort' | 'add' | 'rename' | 'delete' | { edit: Item }

export function ListDetailScreen() {
  const { listId = '' } = useParams()
  const { data: list, isPending, error, refetch } = useList(listId)

  // A list that was deleted, or is no longer shared, must not look as if it is still there.
  const isGone = error instanceof ApiError && error.isNotFound
  if (list && !isGone) {
    return <ListDetail list={list} readError={error} onRetry={() => void refetch()} />
  }

  return (
    <main className="flex-1 px-[18px] pt-3.5">
      <BackLink to="/lists" label="Lists" />
      {isPending && <RowSkeleton />}
      <ErrorState error={error} onRetry={() => void refetch()} />
    </main>
  )
}

interface ListDetailProps {
  list: List
  /** Why the list could not be read again. What was read before is still shown. */
  readError: Error | null
  onRetry: () => void
}

function ListDetail({ list, readError, onRetry }: ListDetailProps) {
  const [sheet, setSheet] = useState<OpenSheet>()
  const setCompleted = useSetItemCompleted(list.id)
  const setQuantity = useSetItemQuantity(list.id)
  const setSort = useSetSort(list.id)
  const setShowCompleted = useSetShowCompleted(list.id)

  const isOwner = list.myRole === 'Owner'
  const open = list.items.filter((item) => !item.isCompleted)
  const completed = list.items.filter((item) => item.isCompleted)

  const closeSheet = () => setSheet(undefined)
  const toggle = (item: Item) =>
    setCompleted.mutate({ itemId: item.id, change: { isCompleted: !item.isCompleted } })

  return (
    <>
      <header className="shrink-0 bg-surface px-[18px] pt-3.5 pb-3">
        <div className="flex items-center justify-between gap-3">
          <BackLink to="/lists" label="Lists" />
          <div className="flex items-center gap-1">
            <Link
              to={`/lists/${list.id}/members`}
              aria-label={`Shared with: ${plural(list.members.length, 'person', 'people')}`}
              className="flex min-h-[44px] items-center rounded-full"
            >
              <AvatarStack members={list.members} large />
            </Link>
            {isOwner && (
              <button
                type="button"
                aria-label={`Delete ${list.name}`}
                aria-haspopup="dialog"
                onClick={() => setSheet('delete')}
                className="grid size-11 shrink-0 place-items-center rounded-full text-ink/45 transition-colors hover:bg-ink/7 hover:text-accent-800"
              >
                <Icon name="delete" size={19} />
              </button>
            )}
          </div>
        </div>

        <div className="mt-2 flex items-start gap-1">
          <h1 className="min-w-0 text-[26px] break-words">{list.name}</h1>
          {isOwner && (
            <RoundButton
              label={`Rename ${list.name}`}
              circle="size-11 text-ink/45"
              aria-haspopup="dialog"
              onClick={() => setSheet('rename')}
            >
              <Icon name="edit" size={17} />
            </RoundButton>
          )}
        </div>
        {/* A type and its categories belong to the list's owner. */}
        {isOwner ? (
          <Link
            to={`/types/${list.listTypeId}`}
            className="-my-1.5 inline-flex min-h-[44px] items-center text-xs text-accent-700 hover:underline"
          >
            {list.typeName} · edit categories
          </Link>
        ) : (
          <p className="mt-1 text-xs text-ink/55">{list.typeName}</p>
        )}

        <div className="mt-2 flex items-center gap-3">
          <button
            type="button"
            aria-haspopup="dialog"
            onClick={() => setSheet('sort')}
            className="font-heading inline-flex min-h-[44px] items-center gap-1.5 rounded-full border border-divider bg-ground px-3.5 text-[12.5px]"
          >
            Sort: {sortLabels[list.sort]} <span aria-hidden>▾</span>
          </button>
          <span className="text-xs text-ink/55">{open.length} left</span>
        </div>
      </header>

      <main className="scrollbar-none flex-1 overflow-y-auto px-[18px] pt-1.5 pb-24">
        <ErrorState error={readError} onRetry={onRetry} />
        <ErrorState
          error={setCompleted.error ?? setQuantity.error ?? setSort.error ?? setShowCompleted.error}
        />
        {list.items.length === 0 && (
          <EmptyState title="Nothing here yet" hint="Add your first item." />
        )}

        <ul>
          {buildRows(list, open).map((row) =>
            row.kind === 'header' ? (
              <li
                key={`category-${row.category.id}`}
                className="flex items-center gap-2 px-1 pt-3.5 pb-1.5"
              >
                <span
                  aria-hidden
                  className="size-2.5 shrink-0 rounded-full"
                  style={{ background: row.category.color }}
                />
                <h2 className="text-sm" style={{ color: row.category.deep }}>
                  {row.category.name}
                </h2>
                <span
                  aria-hidden
                  className="h-px flex-1 opacity-35"
                  style={{ background: row.category.color }}
                />
                <span className="text-[11.5px] text-ink/60">{row.count}</span>
              </li>
            ) : (
              <ItemRow
                key={row.item.id}
                item={row.item}
                category={row.category}
                showChip={row.showChip}
                onToggle={() => toggle(row.item)}
                onEdit={() => setSheet({ edit: row.item })}
                onQuantityChange={
                  list.hasQuantities
                    ? (quantity) =>
                        setQuantity.mutate({ itemId: row.item.id, change: { quantity } })
                    : undefined
                }
              />
            ),
          )}
        </ul>

        {completed.length > 0 && (
          <>
            <button
              type="button"
              aria-expanded={list.showCompleted}
              onClick={() => setShowCompleted.mutate(!list.showCompleted)}
              className="mt-5 flex min-h-[48px] items-center gap-1 text-[13px] text-neutral-700"
            >
              Completed ({completed.length}){' '}
              <span aria-hidden>{list.showCompleted ? '▴' : '▾'}</span>
            </button>
            {list.showCompleted && (
              <ul>
                {completed.map((item) => (
                  <ItemRow
                    key={item.id}
                    item={item}
                    category={list.categories.find((category) => category.id === item.categoryId)}
                    onToggle={() => toggle(item)}
                    onEdit={() => setSheet({ edit: item })}
                  />
                ))}
              </ul>
            )}
          </>
        )}
      </main>

      <button
        type="button"
        aria-haspopup="dialog"
        onClick={() => setSheet('add')}
        className="font-heading absolute right-5 bottom-[22px] inline-flex h-[58px] items-center gap-1.5 rounded-full bg-accent px-[22px] text-[15px] text-ground shadow-organic-lg transition-colors hover:bg-accent-600 active:bg-accent-700"
      >
        <span aria-hidden>＋</span> Add item
      </button>

      {sheet === 'sort' && (
        <SortSheet list={list} onClose={closeSheet} onChange={(sort) => setSort.mutate(sort)} />
      )}
      {sheet === 'add' && <ItemSheet list={list} onClose={closeSheet} />}
      {typeof sheet === 'object' && (
        <ItemSheet list={list} item={sheet.edit} onClose={closeSheet} />
      )}
      {sheet === 'rename' && <RenameListSheet list={list} onClose={closeSheet} />}
      {sheet === 'delete' && <DeleteListSheet list={list} onClose={closeSheet} />}
    </>
  )
}
