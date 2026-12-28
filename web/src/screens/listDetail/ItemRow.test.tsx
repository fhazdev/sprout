import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import type { ComponentProps } from 'react'
import { expect, it, vi } from 'vitest'
import { item, produce } from '@/test/fixtures'
import { ItemRow } from './ItemRow'

function renderRow(props: Partial<ComponentProps<typeof ItemRow>> = {}) {
  const onToggle = vi.fn()
  const onEdit = vi.fn()
  const onQuantityChange = vi.fn()
  render(
    <ul>
      <ItemRow
        item={item()}
        category={produce}
        onToggle={onToggle}
        onEdit={onEdit}
        onQuantityChange={onQuantityChange}
        {...props}
      />
    </ul>,
  )
  return { onToggle, onEdit, onQuantityChange }
}

it('ticks the item', async () => {
  const { onToggle } = renderRow()

  await userEvent.click(screen.getByRole('checkbox', { name: 'Bananas' }))

  expect(onToggle).toHaveBeenCalledOnce()
})

it('opens the item when its text is tapped, without ticking it', async () => {
  const { onToggle, onEdit } = renderRow()

  await userEvent.click(screen.getByRole('button', { name: 'Edit Bananas' }))

  expect(onEdit).toHaveBeenCalledOnce()
  expect(onToggle).not.toHaveBeenCalled()
})

it('shows the category in its own colours, and the due date', () => {
  renderRow({ item: item({ dueOn: '2099-01-15' }) })

  expect(screen.getByText('Fresh produce')).toHaveStyle({
    background: produce.tint,
    color: produce.deep,
  })
  expect(screen.getByText(/15/)).toBeInTheDocument()
})

it('hides the category when a header already names it', () => {
  renderRow({ showChip: false })

  expect(screen.queryByText('Fresh produce')).not.toBeInTheDocument()
})

it('asks for one more or one fewer', async () => {
  const { onQuantityChange } = renderRow({ item: item({ quantity: 5 }) })

  await userEvent.click(screen.getByRole('button', { name: 'More Bananas' }))
  await userEvent.click(screen.getByRole('button', { name: 'Fewer Bananas' }))

  expect(onQuantityChange.mock.calls).toEqual([[6], [4]])
})

it('stops at the smallest and largest quantity', () => {
  renderRow({ item: item({ id: 'one', text: 'One', quantity: 1 }) })
  renderRow({ item: item({ id: 'most', text: 'Most', quantity: 999 }) })

  expect(screen.getByRole('button', { name: 'Fewer One' })).toBeDisabled()
  expect(screen.getByRole('button', { name: 'More Most' })).toBeDisabled()
})
