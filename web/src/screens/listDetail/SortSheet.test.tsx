import { fireEvent, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import type { List } from '@/api/types'
import { list } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { SortSheet } from './SortSheet'

function open(overrides: Partial<List> = {}) {
  const onChange = vi.fn()
  const onClose = vi.fn()
  renderAt('/', <SortSheet list={list(overrides)} onChange={onChange} onClose={onClose} />)
  return { onChange, onClose }
}

it('marks the current sort', () => {
  open({ sort: 'DueDate' })

  expect(screen.getByRole('button', { pressed: true })).toHaveTextContent('Due date')
})

it('reports a choice and closes', async () => {
  const { onChange, onClose } = open()

  await userEvent.click(screen.getByRole('button', { name: /Alphabetical/ }))

  expect(onChange).toHaveBeenCalledWith('Alphabetical')
  expect(onClose).toHaveBeenCalledOnce()
})

it('closes on Escape, or on a click outside it, but not on a click inside', async () => {
  const { onClose } = open()
  const sheet = screen.getByRole('dialog', { name: 'Sort by' })

  await userEvent.click(screen.getByRole('heading', { name: 'Sort by' }))
  expect(onClose).not.toHaveBeenCalled()

  await userEvent.click(sheet)
  expect(onClose).toHaveBeenCalledTimes(1)

  // Browsers send "cancel" when Escape is pressed.
  fireEvent(sheet, new Event('cancel', { cancelable: true }))
  expect(onClose).toHaveBeenCalledTimes(2)
})

it('links to the categories only for the owner', () => {
  open()
  expect(screen.getByRole('link', { name: /Edit this type/ })).toHaveAttribute(
    'href',
    '/types/grocery',
  )
  expect(screen.getByText('Grocery list categories, your order')).toBeInTheDocument()
})

it('tells an editor that the order is the owner’s', () => {
  open({ myRole: 'Editor' })

  expect(screen.queryByRole('link')).not.toBeInTheDocument()
  expect(screen.getByText('Grocery list categories, the owner’s order')).toBeInTheDocument()
})
