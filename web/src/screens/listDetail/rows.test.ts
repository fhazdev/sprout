import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { item, list, produce } from '@/test/fixtures'
import { buildRows, formatDue } from './rows'

describe('buildRows', () => {
  const bananas = item()
  const rocket = item({ id: 'rocket', text: 'Rocket' })
  const sourdough = item({ id: 'sourdough', text: 'Sourdough', categoryId: 'bakery' })
  const batteries = item({ id: 'batteries', text: 'Batteries', categoryId: null })

  const names = (rows: ReturnType<typeof buildRows>) =>
    rows.map((row) =>
      row.kind === 'header' ? `${row.category.name} (${row.count})` : row.item.text,
    )

  it('puts a header before each category that has items, and the rest last', () => {
    const rows = buildRows(list(), [bananas, rocket, sourdough, batteries])

    expect(names(rows)).toEqual([
      'Fresh produce (2)',
      'Bananas',
      'Rocket',
      'Bread & bakery (1)',
      'Sourdough',
      'Batteries',
    ])
    expect(rows[1]).toMatchObject({ category: produce, showChip: false })
  })

  it('keeps the order of the API, without headers, for any other sort', () => {
    const rows = buildRows(list({ sort: 'Alphabetical' }), [bananas, batteries, rocket])

    expect(names(rows)).toEqual(['Bananas', 'Batteries', 'Rocket'])
    expect(rows[0]).toMatchObject({ category: produce, showChip: true })
  })

  it('has no headers on a plain list', () => {
    expect(names(buildRows(list({ isPlain: true }), [batteries]))).toEqual(['Batteries'])
  })

  it('still shows an item whose category was deleted', () => {
    const orphan = item({ text: 'Orphan', categoryId: 'deleted' })

    expect(names(buildRows(list(), [orphan]))).toEqual(['Orphan'])
  })
})

describe('formatDue', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(2026, 7, 12, 9)) // A Wednesday
  })
  afterEach(() => vi.useRealTimers())

  it.each([
    ['2026-08-12', 'Today'],
    ['2026-08-13', 'Tomorrow'],
    ['2026-08-15', new Date(2026, 7, 15).toLocaleDateString(undefined, { weekday: 'short' })],
    [
      '2026-09-30',
      new Date(2026, 8, 30).toLocaleDateString(undefined, { day: 'numeric', month: 'short' }),
    ],
    [
      '2026-08-11',
      new Date(2026, 7, 11).toLocaleDateString(undefined, { day: 'numeric', month: 'short' }),
    ],
  ])('shows %s as %s', (dueOn, expected) => {
    expect(formatDue(dueOn)).toBe(expected)
  })
})
