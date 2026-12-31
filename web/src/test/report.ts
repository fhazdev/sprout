import type { DurationReport, Report } from '@/api/types'

const durations = (count: number, p95: number): DurationReport => ({
  count,
  p50: p95 / 2,
  p95,
  p99: p95 + 10,
  maxMs: p95 * 2,
})

const lists = {
  name: 'GET /api/v1/lists',
  durations: durations(1200, 40),
  serverErrors: 0,
  queriesPerRequest: 3,
}
const newList = {
  name: 'POST /api/v1/lists',
  durations: durations(8, 900),
  serverErrors: 2,
  queriesPerRequest: 2.5,
}
const often = {
  name: 'GetLists.Lists',
  count: 1200,
  failures: 0,
  maxMs: 30,
  totalMs: 9000,
  scannedPerRow: 1,
}
const wasteful = {
  name: 'GetList.Items',
  count: 90,
  failures: 1,
  maxMs: 75,
  totalMs: 800,
  scannedPerRow: 250,
}

export const report: Report = {
  from: '2027-03-08',
  to: '2027-03-09',
  traffic: {
    requests: 1208,
    visits: {
      hours: [
        { startsAt: '2027-03-09T22:00:00', count: 0 },
        { startsAt: '2027-03-09T23:00:00', count: 2 },
      ],
      days: [
        { startsAt: '2027-03-07T00:00:00', count: 4 },
        { startsAt: '2027-03-08T00:00:00', count: 0 },
        { startsAt: '2027-03-09T00:00:00', count: 3 },
      ],
      weeks: [{ startsAt: '2027-03-08T00:00:00', count: 3 }],
      months: [{ startsAt: '2027-03-01T00:00:00', count: 7 }],
      years: [{ startsAt: '2027-01-01T00:00:00', count: 7 }],
    },
    topEndpoints: [lists, newList],
  },
  speed: {
    overall: durations(1208, 120),
    slowest: [newList, lists],
    coldStarts: [{ name: 'Lambda', durations: durations(6, 800) }],
  },
  errors: {
    serverErrors: 2,
    days: [
      { day: '2027-03-08', requests: 1000, serverErrors: 0 },
      { day: '2027-03-09', requests: 208, serverErrors: 2 },
    ],
    endpoints: [newList],
    recent: [
      {
        at: '2027-03-09T14:05:09',
        endpoint: 'POST /api/v1/lists',
        status: 500,
        code: 'server_error',
        exception: 'System.InvalidOperationException',
        traceId: '4bf92f3577b34da6a3ce929d0e0e4736',
        gatewayRequestId: null,
      },
      {
        at: '2027-03-09T13:00:00',
        endpoint: 'ANY /api/{proxy+}',
        status: 503,
        code: 'no_answer',
        exception: null,
        traceId: null,
        gatewayRequestId: 'JKJaXmPLvHcESHA=',
      },
    ],
  },
  queries: {
    perRequest: 3.1,
    byLongest: [wasteful, often],
    byTotalTime: [often, wasteful],
    byRowsScanned: [wasteful, often],
  },
  database: {
    bytes: 9_200_000,
    days: [
      { day: '2027-03-08', bytes: 8_000_000 },
      { day: '2027-03-09', bytes: 9_000_000 },
    ],
    largestTables: [{ name: 'todo_items', bytes: 90_000 }],
    fullScans: [{ name: 'categories', count: 4 }],
    unusedIndexes: [{ name: 'ix_users_email', table: 'users', bytes: 16_000 }],
  },
  access: { notSignedIn: 5, notApproved: 1, rateLimited: 0 },
  clients: {
    pageLoads: durations(40, 1500),
    browserErrors: [{ name: 'TypeError', count: 2 }],
    androidVersions: [{ name: '1.4.0', count: 3 }],
  },
  limits: {
    neonComputeSeconds: 306_000,
    neonComputeSecondsLimit: 360_000,
    neonStorageBytes: 31_457_280,
    neonStorageBytesLimit: 1_000_000_000,
    awsSpend: null,
    awsSpendAlert: 5,
  },
}

/** Before the daily job has run. */
export const emptyReport: Report = {
  from: null,
  to: null,
  traffic: {
    requests: 0,
    visits: { hours: [], days: [], weeks: [], months: [], years: [] },
    topEndpoints: [],
  },
  speed: { overall: null, slowest: [], coldStarts: [] },
  errors: { serverErrors: 0, days: [], endpoints: [], recent: [] },
  queries: { perRequest: 0, byLongest: [], byTotalTime: [], byRowsScanned: [] },
  database: { ...report.database, days: [], fullScans: [], unusedIndexes: [] },
  access: { notSignedIn: 0, notApproved: 0, rateLimited: 0 },
  clients: { pageLoads: null, browserErrors: [], androidVersions: [] },
  limits: { ...report.limits, neonComputeSeconds: null, neonStorageBytes: null },
}
