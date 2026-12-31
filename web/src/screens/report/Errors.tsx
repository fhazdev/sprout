import type { RecentError, Report } from '@/api/types'
import { ColumnChart } from './ColumnChart'
import { longDay, minute, number, percent, requests, shortDay } from './format'
import { Card, Nothing, Ranked, Section, Tile, Tiles } from './parts'

function Recent({ error }: { error: RecentError }) {
  return (
    <li className="border-t border-hairline pt-2.5 text-[13px] first:border-0 first:pt-0">
      <p className="flex justify-between gap-3">
        <span className="min-w-0 font-semibold break-words">{error.endpoint}</span>
        <span className="shrink-0 text-ink/65">{minute(error.at)}</span>
      </p>
      <p className="break-words">
        {error.status} {error.exception ?? error.code}
      </p>
      <p className="font-mono text-[11.5px] break-all text-ink/65 select-all">
        {error.traceId ?? error.gatewayRequestId}
      </p>
    </li>
  )
}

export function Errors({ report }: { report: Report }) {
  const { errors, traffic } = report

  return (
    <Section title="Errors">
      <Tiles>
        <Tile label="Failed on our side" value={number(errors.serverErrors)} />
        <Tile
          label="Error rate"
          value={percent(traffic.requests && errors.serverErrors / traffic.requests)}
        />
      </Tiles>
      <Card title="Error rate by day" note="The share of requests that failed on our side.">
        <ColumnChart
          label="Error rate by day"
          points={errors.days.map((day) => ({
            name: longDay(day.day),
            tick: shortDay(day.day),
            value: day.requests && day.serverErrors / day.requests,
          }))}
          format={percent}
        />
      </Card>
      <Card title="Failing endpoints">
        <Ranked
          rows={errors.endpoints.map((endpoint) => ({
            name: endpoint.name,
            value: endpoint.serverErrors,
            note: `of ${requests(endpoint.durations.count)}`,
          }))}
          format={number}
          nothing="Nothing failed."
        />
      </Card>
      <Card title="Newest errors" note="Search the logs for the last line of each to see more.">
        {errors.recent.length === 0 ? (
          <Nothing>Nothing failed.</Nothing>
        ) : (
          <ul className="flex flex-col gap-2.5">
            {errors.recent.map((error) => (
              <Recent
                key={`${error.at} ${error.traceId ?? error.gatewayRequestId}`}
                error={error}
              />
            ))}
          </ul>
        )}
      </Card>
    </Section>
  )
}
