import { useState } from 'react'
import type { QueryReport, Report } from '@/api/types'
import { plural } from '@/lib/plural'
import { duration, number } from './format'
import { Picker } from './Picker'
import { Card, Ranked, Section, Tile, Tiles } from './parts'

const rankings = {
  byLongest: {
    label: 'Longest',
    note: 'The longest that each one ever took.',
    value: (query: QueryReport) => query.maxMs,
    format: duration,
  },
  byTotalTime: {
    label: 'Total time',
    note: 'All of its runs together.',
    value: (query: QueryReport) => query.totalMs,
    format: duration,
  },
  byRowsScanned: {
    label: 'Rows read',
    note: 'How many rows Postgres looked at for each one it returned. Many can mean that an index is missing.',
    value: (query: QueryReport) => query.scannedPerRow ?? 0,
    format: number,
  },
}
type Ranking = keyof typeof rankings

const options = (Object.keys(rankings) as Ranking[]).map((ranking) => ({
  value: ranking,
  label: rankings[ranking].label,
}))

const describe = ({ count, failures }: QueryReport) =>
  plural(count, 'run') + (failures ? `, ${failures} failed` : '')

export function Queries({ queries }: { queries: Report['queries'] }) {
  const [ranking, setRanking] = useState<Ranking>('byLongest')
  const { note, value, format } = rankings[ranking]

  return (
    <Section title="Queries">
      <Tiles>
        <Tile label="Queries per request" value={number(queries.perRequest)} />
      </Tiles>
      <Card title="Top queries" note={note}>
        <Picker label="Rank queries by" options={options} value={ranking} onChange={setRanking} />
        <Ranked
          rows={queries[ranking].map((query) => ({
            name: query.name,
            value: value(query),
            note: describe(query),
          }))}
          format={format}
          nothing="No queries."
        />
      </Card>
    </Section>
  )
}
