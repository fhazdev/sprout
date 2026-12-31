import type { Report } from '@/api/types'
import { ColumnChart } from './ColumnChart'
import { bytes, longDay, number, shortDay } from './format'
import { Card, Ranked, Section, Tile, Tiles } from './parts'

/** How much it grew over the days shown, such as "+1.2 MB since Mar 3". */
function growth({ bytes: now, days }: Report['database']): string | undefined {
  const first = days[0]
  if (!first) return undefined

  const change = now - first.bytes
  return `${change < 0 ? '−' : '+'}${bytes(Math.abs(change))} since ${shortDay(first.day)}`
}

export function Database({ database }: { database: Report['database'] }) {
  return (
    <Section title="Database">
      <Tiles>
        <Tile label="Size now" value={bytes(database.bytes)} note={growth(database)} />
      </Tiles>
      {database.days.length > 0 && (
        <Card title="Size by day">
          <ColumnChart
            label="Database size by day"
            points={database.days.map((day) => ({
              name: longDay(day.day),
              tick: shortDay(day.day),
              value: day.bytes,
            }))}
            format={bytes}
          />
        </Card>
      )}
      <Card title="Largest tables" note="Now, with their indexes.">
        <Ranked
          rows={database.largestTables.map(({ name, bytes: value }) => ({ name, value }))}
          format={bytes}
          nothing="No tables."
        />
      </Card>
      <Card
        title="Tables read without an index"
        note="Counted in the reads that were measured. Postgres does this on purpose for small tables."
      >
        <Ranked
          rows={database.fullScans.map(({ name, count }) => ({ name, value: count }))}
          format={number}
          nothing="None in the reads that were measured."
        />
      </Card>
      <Card
        title="Indexes that may be unused"
        note="No measured read used them. This is a hint and not proof, so check before removing one."
      >
        <Ranked
          rows={database.unusedIndexes.map(({ name, table, bytes: value }) => ({
            name,
            value,
            note: `on ${table}`,
          }))}
          format={bytes}
          nothing="None found."
        />
      </Card>
    </Section>
  )
}
