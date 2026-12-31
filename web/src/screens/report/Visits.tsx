import { useState } from 'react'
import type { VisitsReport } from '@/api/types'
import { plural } from '@/lib/plural'
import { ColumnChart } from './ColumnChart'
import { fullDay, hour, longDay, month, number, shortDay, year } from './format'
import { Picker } from './Picker'
import { Card, Section } from './parts'

const units = {
  hours: { label: 'Hour', name: hour, tick: hour },
  days: { label: 'Day', name: longDay, tick: shortDay },
  weeks: { label: 'Week', name: (time: string) => `Week of ${fullDay(time)}`, tick: shortDay },
  months: { label: 'Month', name: month, tick: month },
  years: { label: 'Year', name: year, tick: year },
}
type Unit = keyof typeof units

const options = (Object.keys(units) as Unit[]).map((unit) => ({
  value: unit,
  label: units[unit].label,
}))

export function Visits({ visits }: { visits: VisitsReport }) {
  const [unit, setUnit] = useState<Unit>('days')
  const { label, name, tick } = units[unit]
  const total = visits[unit].reduce((sum, { count }) => sum + count, 0)

  return (
    <Section title="Visits">
      <Card title={`Visits by ${label.toLowerCase()}`} note={`${plural(total, 'visit')} in all`}>
        <Picker label="Count visits by" options={options} value={unit} onChange={setUnit} />
        <ColumnChart
          key={unit}
          label={`Visits by ${label.toLowerCase()}`}
          points={visits[unit].map(({ startsAt, count }) => ({
            name: name(startsAt),
            tick: tick(startsAt),
            value: count,
          }))}
          format={number}
        />
      </Card>
    </Section>
  )
}
