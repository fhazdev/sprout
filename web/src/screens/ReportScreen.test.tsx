import { fireEvent, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { problem, serve } from '@/test/api'
import { renderAt } from '@/test/render'
import { emptyReport, report } from '@/test/report'
import { ReportScreen } from './ReportScreen'

const section = (name: string) => within(screen.getByRole('region', { name }))
const names = (list: HTMLElement) =>
  within(list)
    .getAllByRole('listitem')
    .map((row) => row.querySelector('span')?.textContent)

async function open(answer: object = report) {
  const calls = serve({
    'GET /report?days=30': answer,
    'GET /report?days=7': { ...report, from: '2027-03-09' },
  })
  renderAt('/report', <ReportScreen />)
  await screen.findByRole('region', { name: 'Database' })
  return calls
}

it('shows every part of the report', async () => {
  await open()

  expect(screen.getAllByRole('region').map((part) => part.getAttribute('aria-label'))).toEqual([
    'Visits',
    'Traffic',
    'Speed',
    'Errors',
    'Queries',
    'Database',
    'Access',
    'Browsers and phones',
    'Limits',
  ])
  expect(
    screen.getByText('Everything below covers Mar 8, 2027 to Mar 9, 2027.'),
  ).toBeInTheDocument()
  expect(section('Traffic').getByText('1,208')).toBeInTheDocument()
  expect(
    section('Speed').getByText('8 requests, usually 450 ms, longest 1.8 s'),
  ).toBeInTheDocument()
  expect(section('Speed').getByText('API starting (Lambda)')).toBeInTheDocument()
  expect(section('Database').getByText('+1.2 MB since Mar 8')).toBeInTheDocument()
  expect(section('Browsers and phones').getByText('40 page loads in browsers.')).toBeInTheDocument()
})

it('shows errors with what is needed to find them in the logs', async () => {
  await open()
  const errors = section('Errors')

  expect(errors.getByText('0.2%')).toBeInTheDocument()
  expect(errors.getByText('of 8 requests')).toBeInTheDocument()
  expect(errors.getByText('Mar 9, 2:05 PM')).toBeInTheDocument()
  expect(errors.getByText('500 System.InvalidOperationException')).toBeInTheDocument()
  expect(errors.getByText('4bf92f3577b34da6a3ce929d0e0e4736')).toBeInTheDocument()

  // This one never reached the API, so only the gateway knows it.
  expect(errors.getByText('503 no_answer')).toBeInTheDocument()
  expect(errors.getByText('JKJaXmPLvHcESHA=')).toBeInTheDocument()
})

it('warns when a limit is close, and says when a figure is unknown', async () => {
  await open()
  const limits = section('Limits')

  expect(limits.getByText('85 hours of 100 hours')).toBeInTheDocument()
  expect(limits.getAllByText('Close to the limit')).toHaveLength(1)
  expect(limits.getByText('31.5 MB of 1 GB')).toBeInTheDocument()
  expect(limits.getByText('Unknown')).toBeInTheDocument()
})

it('counts visits by hour, day, week, month or year', async () => {
  await open()
  const visits = section('Visits')
  const picked = () => visits.getByRole('slider').getAttribute('aria-valuetext')
  expect(picked()).toBe('Tue, Mar 9: 3')
  expect(visits.getByText('7 visits in all')).toBeInTheDocument()

  const seen: Array<string | null> = []
  for (const unit of ['Hour', 'Week', 'Month', 'Year']) {
    await userEvent.click(visits.getByRole('button', { name: unit }))
    seen.push(picked())
  }

  expect(seen).toEqual(['Tue, Mar 9, 11 PM: 2', 'Week of Mar 8, 2027: 3', 'Mar 2027: 7', '2027: 7'])
})

it('reads out each column with the arrow keys, by pointing, and in a table', async () => {
  await open()
  const chart = section('Visits').getByRole('slider', { name: 'Visits by day' })
  const picked = () => chart.getAttribute('aria-valuetext')

  chart.focus()
  await userEvent.keyboard('{ArrowLeft}')
  expect(picked()).toBe('Mon, Mar 8: 0')
  await userEvent.keyboard('{Home}{ArrowLeft}')
  expect(picked()).toBe('Sun, Mar 7: 4')
  await userEvent.keyboard('{End}{ArrowRight}x')
  expect(picked()).toBe('Tue, Mar 9: 3')

  vi.spyOn(chart, 'getBoundingClientRect').mockReturnValue(new DOMRect(100, 0, 300, 120))
  fireEvent.pointerMove(chart, { clientX: 150 })
  expect(picked()).toBe('Sun, Mar 7: 4')
  fireEvent.pointerLeave(chart, { pointerType: 'mouse' })
  expect(picked()).toBe('Tue, Mar 9: 3')

  const table = section('Visits').getByRole('table', { hidden: true })
  expect(within(table).getAllByRole('row', { hidden: true })).toHaveLength(3)
})

it('ranks queries in three ways', async () => {
  await open()
  const queries = section('Queries')
  expect(names(queries.getByRole('list'))).toEqual(['GetList.Items', 'GetLists.Lists'])
  expect(queries.getByText('90 runs, 1 failed')).toBeInTheDocument()

  await userEvent.click(queries.getByRole('button', { name: 'Total time' }))
  expect(names(queries.getByRole('list'))).toEqual(['GetLists.Lists', 'GetList.Items'])
  expect(queries.getByText('9 s')).toBeInTheDocument()

  await userEvent.click(queries.getByRole('button', { name: 'Rows read' }))
  expect(queries.getByText('250')).toBeInTheDocument()
})

it('keeps the report on screen while another number of days loads', async () => {
  const calls = await open()

  await userEvent.click(screen.getByRole('button', { name: '7 days' }))

  expect(screen.getByRole('region', { name: 'Traffic' })).toBeInTheDocument()
  expect(
    await screen.findByText('Everything below covers Mar 9, 2027 to Mar 9, 2027.'),
  ).toBeInTheDocument()
  expect(calls.map((call) => call.path)).toEqual(['/report?days=30', '/report?days=7'])
})

it('shows only the database before the daily job has run', async () => {
  await open(emptyReport)

  expect(screen.getByText('Nothing to report yet')).toBeInTheDocument()
  expect(screen.getAllByRole('region')).toHaveLength(1)
  expect(screen.getByText('9.2 MB')).toBeInTheDocument()
})

it('says why someone else cannot open it', async () => {
  serve({
    'GET /report?days=30': () =>
      problem(403, 'forbidden', 'Only the app owner can open the report.'),
  })
  renderAt('/report', <ReportScreen />)

  expect(await screen.findByRole('alert')).toHaveTextContent(
    'Only the app owner can open the report.',
  )
  expect(screen.queryByRole('region')).not.toBeInTheDocument()
})
