import type { Category, Item, List } from '@/api/types'

export type Row =
  | { kind: 'header'; category: Category; count: number }
  /** The chip is left out under a header, which already names the category. */
  | { kind: 'item'; item: Item; category: Category | undefined; showChip: boolean }

/** Adds category headers to the open items. The API has already sorted them. */
export function buildRows(list: List, items: Item[]): Row[] {
  const categoryOf = (item: Item) =>
    list.categories.find((category) => category.id === item.categoryId)

  if (list.isPlain || list.sort !== 'Category') {
    return items.map((item) => ({ kind: 'item', item, category: categoryOf(item), showChip: true }))
  }

  const grouped = list.categories.flatMap((category): Row[] => {
    const group = items.filter((item) => item.categoryId === category.id)
    if (group.length === 0) return []

    return [
      { kind: 'header', category, count: group.length },
      ...group.map((item): Row => ({ kind: 'item', item, category, showChip: false })),
    ]
  })

  // Items without a category come last, with no header.
  const loose = items
    .filter((item) => !categoryOf(item))
    .map((item): Row => ({ kind: 'item', item, category: undefined, showChip: true }))

  return [...grouped, ...loose]
}

const DAY = 86_400_000

/** "Today", "Tomorrow", "Sat" within a week, or "12 Aug". */
export function formatDue(dueOn: string): string {
  // Without a time, JavaScript would read the date as UTC, which can be the day before.
  const date = new Date(`${dueOn}T00:00:00`)
  const today = new Date().setHours(0, 0, 0, 0)
  // Rounded, because a day is 23 or 25 hours long when the clocks change.
  const days = Math.round((date.getTime() - today) / DAY)

  if (days === 0) return 'Today'
  if (days === 1) return 'Tomorrow'
  if (days > 1 && days < 7) return date.toLocaleDateString(undefined, { weekday: 'short' })
  return date.toLocaleDateString(undefined, { day: 'numeric', month: 'short' })
}
