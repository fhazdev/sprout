import type { Account, Category, Item, List, ListSummary, ListType, Member } from '@/api/types'

export const account: Account = {
  id: 'u1',
  email: 'maya@example.com',
  displayName: 'Maya Kern',
  initials: 'MK',
  avatarColor: '#c67139',
  isAppOwner: false,
}

export const produce: Category = {
  id: 'produce',
  name: 'Fresh produce',
  color: '#c67139',
  tint: '#ffe1d0',
  deep: '#8c491a',
}
export const bakery: Category = {
  id: 'bakery',
  name: 'Bread & bakery',
  color: '#7a8a5e',
  tint: '#e1eecc',
  deep: '#56633f',
}
export const dairy: Category = {
  id: 'dairy',
  name: 'Dairy',
  color: '#b2622d',
  tint: '#fff2eb',
  deep: '#643312',
}

export const groceryType: ListType = {
  id: 'grocery',
  name: 'Grocery list',
  blurb: 'Aisles you shop in',
  categories: [produce, bakery, dairy],
  listCount: 1,
  isDefault: false,
  hasQuantities: true,
}

export const plainType: ListType = {
  id: 'plain',
  name: 'Default list',
  blurb: null,
  categories: [],
  listCount: 2,
  isDefault: true,
  hasQuantities: false,
}

export const maya: Member = {
  id: 'm1',
  displayName: 'Maya Kern',
  email: 'maya@example.com',
  initials: 'MK',
  avatarColor: '#c67139',
  role: 'Owner',
  status: 'Active',
  isYou: true,
}
export const nina: Member = {
  id: 'm2',
  displayName: 'Nina Boye',
  email: 'nina@example.com',
  initials: 'NB',
  avatarColor: '#7a8a5e',
  role: 'Editor',
  status: 'Active',
  isYou: false,
}
export const sam: Member = {
  id: 'm3',
  displayName: 'sam@example.com',
  email: 'sam@example.com',
  initials: 'SA',
  avatarColor: '#82796a',
  role: 'Editor',
  status: 'Invited',
  isYou: false,
}

export function item(overrides: Partial<Item> = {}): Item {
  return {
    id: 'bananas',
    text: 'Bananas',
    categoryId: 'produce',
    dueOn: null,
    quantity: 1,
    isCompleted: false,
    position: 0,
    ...overrides,
  }
}

export function list(overrides: Partial<List> = {}): List {
  return {
    id: 'gro',
    name: 'Groceries',
    listTypeId: 'grocery',
    typeName: 'Grocery list',
    categories: groceryType.categories,
    hasQuantities: true,
    sort: 'Category',
    showCompleted: false,
    isPlain: false,
    myRole: 'Owner',
    items: [
      item(),
      item({ id: 'sourdough', text: 'Sourdough', categoryId: 'bakery' }),
      item({ id: 'halloumi', text: 'Halloumi', categoryId: 'dairy', isCompleted: true }),
    ],
    members: [maya, nina, sam],
    ...overrides,
  }
}

export function summary(overrides: Partial<ListSummary> = {}): ListSummary {
  return {
    id: 'gro',
    name: 'Groceries',
    listTypeId: 'grocery',
    typeName: 'Grocery list',
    typeColor: '#c67139',
    typeTint: '#ffe1d0',
    typeDeep: '#8c491a',
    openCount: 5,
    members: [maya, nina, sam],
    ...overrides,
  }
}
