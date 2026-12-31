import { useState } from 'react'
import { useReport } from '@/api/hooks'
import type { DurationReport, EndpointReport, Report } from '@/api/types'
import { BackLink } from '@/components/layout/BackLink'
import { EmptyState, ErrorState, Loading } from '@/components/ui/States'
import { cx } from '@/lib/cx'
import { plural } from '@/lib/plural'
import { Database } from './report/Database'
import { Errors } from './report/Errors'
import { bytes, dollars, duration, fullDay, number, requests } from './report/format'
import { Picker } from './report/Picker'
import { Card, Meter, Nothing, Ranked, Section, Tile, Tiles } from './report/parts'
import { Queries } from './report/Queries'
import { Visits } from './report/Visits'

const periods = [7, 30, 90].map((days) => ({ value: days, label: `${days} days` }))

const speedOf = ({ p50, maxMs }: DurationReport) =>
  `usually ${duration(p50)}, longest ${duration(maxMs)}`

function Percentiles({ durations }: { durations: DurationReport }) {
  return (
    <Tiles>
      <Tile label="Half within" value={duration(durations.p50)} note="p50" />
      <Tile label="95% within" value={duration(durations.p95)} note="p95" />
      <Tile label="99% within" value={duration(durations.p99)} note="p99" />
    </Tiles>
  )
}

const slowness = ({ name, durations }: EndpointReport) => ({
  name,
  value: durations.p95,
  note: `${requests(durations.count)}, ${speedOf(durations)}`,
})

const coldStarts: Record<string, string> = {
  Lambda: 'API starting (Lambda)',
  Neon: 'Database waking (Neon)',
}

function Activity({ report }: { report: Report }) {
  const { traffic, speed, access, clients, limits } = report

  return (
    <>
      <Section title="Traffic">
        <Tiles>
          <Tile label="Requests" value={number(traffic.requests)} />
        </Tiles>
        <Card title="Most called endpoints">
          <Ranked
            rows={traffic.topEndpoints.map(({ name, durations, queriesPerRequest }) => ({
              name,
              value: durations.count,
              note: `${number(queriesPerRequest)} queries per request`,
            }))}
            format={number}
            nothing="No requests."
          />
        </Card>
      </Section>

      <Section title="Speed">
        {speed.overall && <Percentiles durations={speed.overall} />}
        <Card title="Slowest endpoints" note="The time that 95% of requests finished within.">
          <Ranked rows={speed.slowest.map(slowness)} format={duration} nothing="No requests." />
        </Card>
        <Card title="Cold starts" note="Extra waits after a quiet time, by their longest.">
          <Ranked
            rows={speed.coldStarts.map(({ name, durations }) => ({
              name: coldStarts[name] ?? name,
              value: durations.maxMs,
              note: `${plural(durations.count, 'time')}, usually ${duration(durations.p50)}`,
            }))}
            format={duration}
            nothing="None."
          />
        </Card>
      </Section>

      <Errors report={report} />
      <Queries queries={report.queries} />
      <Database database={report.database} />

      <Section title="Access">
        <Tiles>
          <Tile label="Not signed in" value={number(access.notSignedIn)} />
          <Tile label="Not approved" value={number(access.notApproved)} />
          <Tile label="Too many requests" value={number(access.rateLimited)} />
        </Tiles>
      </Section>

      <Section title="Browsers and phones">
        {clients.pageLoads ? (
          <>
            <Percentiles durations={clients.pageLoads} />
            <Nothing>{plural(clients.pageLoads.count, 'page load')} in browsers.</Nothing>
          </>
        ) : (
          <Nothing>No page loads.</Nothing>
        )}
        <Card title="Errors in browsers" note="The logs say where in the web app each one was.">
          <Ranked
            rows={clients.browserErrors.map(({ name, count }) => ({ name, value: count }))}
            format={number}
            nothing="None."
          />
        </Card>
        <Card title="Android versions" note="By how often each was opened.">
          <Ranked
            rows={clients.androidVersions.map(({ name, count }) => ({ name, value: count }))}
            format={number}
            nothing="Nobody opened the Android app."
          />
        </Card>
      </Section>

      <Section title="Limits">
        <Card title="Used this month" note="Dev and prod share Neon's limits.">
          <Meter
            label="Neon compute"
            used={limits.neonComputeSeconds}
            limit={limits.neonComputeSecondsLimit}
            format={(seconds) => `${number(seconds / 3600)} hours`}
          />
          <Meter
            label="Neon storage"
            used={limits.neonStorageBytes}
            limit={limits.neonStorageBytesLimit}
            format={bytes}
          />
          <Meter
            label="AWS spend before an alert"
            used={limits.awsSpend}
            limit={limits.awsSpendAlert}
            format={dollars}
          />
        </Card>
      </Section>
    </>
  )
}

/** Only for the app owner. The API refuses anyone else, and its reason is shown. */
export function ReportScreen() {
  const [days, setDays] = useState(30)
  const { data: report, error, isPending, isPlaceholderData, refetch } = useReport(days)

  return (
    <>
      <header className="shrink-0 px-5 pt-3">
        <BackLink to="/account" label="Account" />
        <h1 className="mt-1 text-[26px]">Report</h1>
      </header>

      <main
        aria-busy={isPlaceholderData}
        className="scrollbar-none flex flex-1 flex-col gap-7 overflow-y-auto px-5 pt-3 pb-8"
      >
        {isPending && <Loading />}
        <ErrorState error={error} onRetry={() => void refetch()} />

        {report && !report.from && (
          <>
            <EmptyState
              title="Nothing to report yet"
              hint="The daily job has not added up any days. Only the database can be shown."
            />
            <Database database={report.database} />
          </>
        )}

        {report?.from && report.to && (
          <>
            <Visits visits={report.traffic.visits} />

            <div>
              <Picker label="Days to cover" options={periods} value={days} onChange={setDays} />
              <p className="mt-1 text-center text-[12.5px] text-ink/65">
                Everything below covers {fullDay(report.from)} to {fullDay(report.to)}.
              </p>
            </div>

            <div
              className={cx(
                'flex flex-col gap-7 transition-opacity',
                isPlaceholderData && 'opacity-50',
              )}
            >
              <Activity report={report} />
            </div>
          </>
        )}
      </main>
    </>
  )
}
