import { screen } from '@testing-library/react'
import { expect, it } from 'vitest'
import { serve } from '@/test/api'
import { summary } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { TodayScreen } from './TodayScreen'

it('shows only the lists with something left to do', async () => {
  serve({ 'GET /lists': [summary(), summary({ id: 'pack', name: 'Packing', openCount: 0 })] })
  renderAt('/today', <TodayScreen />)

  expect(await screen.findByRole('link', { name: /Groceries/ })).toBeInTheDocument()
  expect(screen.queryByText('Packing')).not.toBeInTheDocument()
})

it('says so when everything is done', async () => {
  serve({ 'GET /lists': [summary({ openCount: 0 })] })
  renderAt('/today', <TodayScreen />)

  expect(await screen.findByText('Nothing open')).toBeInTheDocument()
})
