import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { expect, it } from 'vitest'
import { changes, json, noContent, problem, serve } from '@/test/api'
import { bakery, dairy, groceryType, plainType, produce } from '@/test/fixtures'
import { renderAt } from '@/test/render'
import { TypeCategoriesScreen } from './TypeCategoriesScreen'

const types = { 'GET /list-types': [plainType, groceryType] }
const categories = '/list-types/grocery/categories'

function open(listTypeId = 'grocery') {
  renderAt(
    `/types/${listTypeId}`,
    <Routes>
      <Route path="/types/:listTypeId" element={<TypeCategoriesScreen />} />
    </Routes>,
  )
}

const names = () =>
  within(screen.getByRole('list'))
    .getAllByRole('button', { name: /^Rename/ })
    .map((button) => button.textContent)

it('moves a category, and shows the order that the API answers with', async () => {
  const calls = serve({
    ...types,
    [`POST ${categories}/dairy/move`]: [produce, dairy, bakery],
  })
  open()

  await userEvent.click(await screen.findByRole('button', { name: 'Move Dairy up' }))

  await waitFor(() => expect(names()).toEqual(['Fresh produce', 'Dairy', 'Bread & bakery']))
  expect(changes(calls)[0]?.body).toEqual({ direction: 'Up' })
  expect(screen.getByRole('button', { name: 'Move Fresh produce up' })).toBeDisabled()
  expect(screen.getByRole('button', { name: 'Move Bread & bakery down' })).toBeDisabled()
})

it('moves a category down', async () => {
  const calls = serve({
    ...types,
    [`POST ${categories}/produce/move`]: [bakery, produce, dairy],
  })
  open()

  await userEvent.click(await screen.findByRole('button', { name: 'Move Fresh produce down' }))

  await waitFor(() => expect(names()).toEqual(['Bread & bakery', 'Fresh produce', 'Dairy']))
  expect(changes(calls)[0]?.body).toEqual({ direction: 'Down' })
})

it('renames the type', async () => {
  const calls = serve({ ...types, 'PUT /list-types/grocery': noContent })
  open()

  await userEvent.click(await screen.findByRole('button', { name: 'Rename Grocery list' }))
  const field = screen.getByRole('textbox', { name: 'Rename Grocery list' })
  await userEvent.clear(field)
  await userEvent.type(field, 'Food{Enter}')

  expect(await screen.findByRole('heading', { name: 'Food' })).toBeInTheDocument()
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  expect(changes(calls)[0]?.body).toEqual({ name: 'Food' })
})

it('keeps the sheet open when the new name of a type is taken', async () => {
  serve({
    ...types,
    'PUT /list-types/grocery': () => problem(409, 'conflict', 'You already have that type.'),
  })
  open()

  await userEvent.click(await screen.findByRole('button', { name: 'Rename Grocery list' }))
  await userEvent.type(screen.getByRole('textbox', { name: 'Rename Grocery list' }), 's{Enter}')

  expect(await screen.findByText('You already have that type.')).toBeInTheDocument()
  expect(screen.getByRole('textbox', { name: 'Rename Grocery list' })).toHaveValue('Grocery lists')
})

it('turns quantities on for a type', async () => {
  let hasQuantities = false
  const calls = serve({
    'GET /list-types': () => json([{ ...plainType, hasQuantities }]),
    'PUT /list-types/plain/has-quantities': () => {
      hasQuantities = true
      return noContent()
    },
  })
  open('plain')

  const quantities = await screen.findByRole('checkbox', { name: 'Quantities' })
  expect(quantities).not.toBeChecked()
  await userEvent.click(quantities)

  expect(quantities).toBeChecked()
  await waitFor(() => expect(changes(calls)[0]?.body).toEqual({ hasQuantities: true }))
})

it('puts the switch back when the API refuses, and says why', async () => {
  serve({
    ...types,
    'PUT /list-types/grocery/has-quantities': () =>
      problem(500, 'server_error', 'Something went wrong.'),
  })
  open()

  await userEvent.click(await screen.findByRole('checkbox', { name: 'Quantities' }))

  expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong.')
  expect(screen.getByRole('checkbox', { name: 'Quantities' })).toBeChecked()
})

it('adds and deletes categories', async () => {
  const frozen = { ...dairy, id: 'frozen', name: 'Frozen' }
  serve({
    ...types,
    [`POST ${categories}`]: [produce, bakery, dairy, frozen],
    [`DELETE ${categories}/produce`]: [bakery, dairy, frozen],
  })
  open()

  await userEvent.type(await screen.findByLabelText('New category'), 'Frozen{Enter}')
  expect(await screen.findByRole('button', { name: 'Rename Frozen' })).toBeInTheDocument()
  expect(screen.getByLabelText('New category')).toHaveValue('')

  await userEvent.click(screen.getByRole('button', { name: 'Delete Fresh produce' }))
  await waitFor(() => expect(names()).toEqual(['Bread & bakery', 'Dairy', 'Frozen']))
})

it('renames a category', async () => {
  const calls = serve({
    ...types,
    [`PUT ${categories}/dairy`]: [produce, bakery, { ...dairy, name: 'Cheese' }],
  })
  open()

  await userEvent.click(await screen.findByRole('button', { name: 'Rename Dairy' }))
  const field = screen.getByRole('textbox', { name: 'Rename Dairy' })
  expect(field).toHaveFocus()
  await userEvent.clear(field)
  await userEvent.type(field, 'Cheese{Enter}')

  expect(await screen.findByRole('button', { name: 'Rename Cheese' })).toBeInTheDocument()
  expect(changes(calls)[0]?.body).toEqual({ name: 'Cheese' })
})

it('keeps what was typed when a new name is refused', async () => {
  serve({
    ...types,
    [`PUT ${categories}/dairy`]: () => problem(409, 'conflict', 'That name is taken.'),
  })
  open()

  await userEvent.click(await screen.findByRole('button', { name: 'Rename Dairy' }))
  await userEvent.type(screen.getByRole('textbox', { name: 'Rename Dairy' }), '2{Enter}')

  expect(await screen.findByText('That name is taken.')).toBeInTheDocument()
  expect(screen.getByRole('textbox', { name: 'Rename Dairy' })).toHaveValue('Dairy2')
})

it('sends nothing when a rename is given up, or changes nothing', async () => {
  const calls = serve(types)
  open()

  await userEvent.click(await screen.findByRole('button', { name: 'Rename Dairy' }))
  await userEvent.type(screen.getByRole('textbox', { name: 'Rename Dairy' }), 'x{Escape}')
  await userEvent.click(screen.getByRole('button', { name: 'Rename Dairy' }))
  await userEvent.click(screen.getByRole('button', { name: 'Save' }))

  expect(screen.getByRole('button', { name: 'Rename Dairy' })).toBeInTheDocument()
  expect(changes(calls)).toEqual([])
})

it('explains a type without categories, and one that does not exist', async () => {
  serve(types)
  open('plain')
  expect(await screen.findByText(/Categories are optional/)).toBeInTheDocument()

  open('missing')
  expect(await screen.findByText('That list type could not be found.')).toBeInTheDocument()
})
