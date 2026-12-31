import {
  keepPreviousData,
  type QueryClient,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query'
import { signOut } from '@/auth/cognito'
import { api } from './client'
import type {
  Category,
  CreateListRequest,
  CreateListResponse,
  CreateListTypeRequest,
  EditItemRequest,
  InviteMemberRequest,
  Item,
  List,
  ListSummary,
  ListType,
  Member,
  MoveCategoryRequest,
  MoveDirection,
  RenameListRequest,
  RenameListTypeRequest,
  Report,
  SetHasQuantitiesRequest,
  SetItemCompletedRequest,
  SetItemQuantityRequest,
  SetListSortRequest,
  SetShowCompletedRequest,
  SortMode,
} from './types'

export const keys = {
  /** Also matches every single list, because their keys start with it. */
  lists: ['lists'] as const,
  list: (listId: string) => ['lists', listId] as const,
  types: ['list-types'] as const,
  report: (days: number) => ['report', days] as const,
}

// Reading

export function useLists() {
  return useQuery({
    queryKey: keys.lists,
    queryFn: ({ signal }) => api.get<ListSummary[]>('/lists', signal),
  })
}

export function useList(listId: string) {
  return useQuery({
    queryKey: keys.list(listId),
    queryFn: ({ signal }) => api.get<List>(`/lists/${listId}`, signal),
  })
}

export function useListTypes() {
  return useQuery({
    queryKey: keys.types,
    queryFn: ({ signal }) => api.get<ListType[]>('/list-types', signal),
  })
}

/** Only the app owner gets an answer. What is on screen stays there while another number of days loads. */
export function useReport(days: number) {
  return useQuery({
    queryKey: keys.report(days),
    queryFn: ({ signal }) => api.get<Report>(`/report?days=${days}`, signal),
    placeholderData: keepPreviousData,
    // Only sizes change during the day.
    staleTime: 5 * 60_000,
  })
}

// Changes that show at once

interface InstantChange<TInput> {
  /** The query that shows the change. */
  queryKey: readonly string[]
  /** What to read again afterwards. */
  affects: ReadonlyArray<readonly string[]>
  send: (input: TInput) => Promise<unknown>
  /** Changes what is on screen, and returns a function that puts it back. */
  show: (input: TInput) => () => void
}

/** Shows a change without waiting for the API, and puts it back if the API refuses. */
function useInstantChange<TInput>({ queryKey, affects, send, show }: InstantChange<TInput>) {
  const client = useQueryClient()
  const mutationKey = ['change', ...queryKey]

  return useMutation({
    mutationKey,
    // One at a time, so that quick taps reach the API in order.
    scope: { id: mutationKey.join() },
    mutationFn: send,
    onMutate: async (input: TInput) => {
      // An answer that is already on its way would undo the change on screen.
      await client.cancelQueries({ queryKey })
      return show(input)
    },
    onError: (_error, _input, undo) => undo?.(),
    onSettled: () => {
      // Only after the last of several quick taps, for the same reason.
      if (client.isMutating({ mutationKey }) === 1) {
        for (const key of affects) void client.invalidateQueries({ queryKey: key })
      }
    },
  })
}

// Items

/** Changes an item on screen at once, and puts back only that item if the API refuses. */
function useItemChange<TChange extends Partial<Item>>(
  listId: string,
  send: (itemId: string, change: TChange) => Promise<Item>,
) {
  const client = useQueryClient()
  const queryKey = keys.list(listId)

  function patch(itemId: string, change: Partial<Item>) {
    client.setQueryData<List>(
      queryKey,
      (list) =>
        list && {
          ...list,
          items: list.items.map((item) => (item.id === itemId ? { ...item, ...change } : item)),
        },
    )
  }

  return useInstantChange({
    queryKey,
    affects: [keys.lists],
    send: ({ itemId, change }: { itemId: string; change: TChange }) => send(itemId, change),
    show: ({ itemId, change }) => {
      const before = client.getQueryData<List>(queryKey)?.items.find((item) => item.id === itemId)

      patch(itemId, change)
      return () => before && patch(itemId, before)
    },
  })
}

export function useSetItemCompleted(listId: string) {
  return useItemChange<SetItemCompletedRequest>(listId, (itemId, change) =>
    api.put<Item>(`/lists/${listId}/items/${itemId}/completed`, change),
  )
}

export function useSetItemQuantity(listId: string) {
  return useItemChange<SetItemQuantityRequest>(listId, (itemId, change) =>
    api.put<Item>(`/lists/${listId}/items/${itemId}/quantity`, change),
  )
}

/** Replaces what an item says, or adds a new one if there is no id. */
export function useSaveItem(listId: string, itemId: string | undefined) {
  const client = useQueryClient()
  const items = `/lists/${listId}/items`

  return useMutation({
    mutationFn: (item: EditItemRequest) =>
      itemId ? api.put<Item>(`${items}/${itemId}`, item) : api.post<Item>(items, item),
    onSuccess: () => client.invalidateQueries({ queryKey: keys.lists }),
  })
}

export function useDeleteItem(listId: string) {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (itemId: string) => api.delete(`/lists/${listId}/items/${itemId}`),
    onSuccess: () => client.invalidateQueries({ queryKey: keys.lists }),
  })
}

// Lists

export function useCreateList() {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (list: CreateListRequest) => api.post<CreateListResponse>('/lists', list),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: keys.lists })
      void client.invalidateQueries({ queryKey: keys.types })
    },
  })
}

export function useRenameList(listId: string) {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (name: string) => api.put(`/lists/${listId}`, { name } satisfies RenameListRequest),
    onSuccess: () => client.invalidateQueries({ queryKey: keys.lists }),
  })
}

export function useDeleteList() {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (listId: string) => api.delete(`/lists/${listId}`),
    onSuccess: () => {
      // Exact, because reading the deleted list again would fail.
      void client.invalidateQueries({ queryKey: keys.lists, exact: true })
      void client.invalidateQueries({ queryKey: keys.types })
    },
  })
}

export function useSetSort(listId: string) {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (sort: SortMode) =>
      api.put(`/lists/${listId}/sort`, { sort } satisfies SetListSortRequest),
    onSuccess: () => client.invalidateQueries({ queryKey: keys.list(listId) }),
  })
}

export function useSetShowCompleted(listId: string) {
  const client = useQueryClient()
  const queryKey = keys.list(listId)
  const show = (showCompleted: boolean) =>
    client.setQueryData<List>(queryKey, (list) => list && { ...list, showCompleted })

  return useInstantChange({
    queryKey,
    affects: [queryKey],
    send: (showCompleted: boolean) =>
      api.put(`/lists/${listId}/show-completed`, {
        showCompleted,
      } satisfies SetShowCompletedRequest),
    show: (showCompleted) => {
      show(showCompleted)
      return () => show(!showCompleted)
    },
  })
}

// Types and categories

function patchType(client: QueryClient, listTypeId: string, patch: Partial<ListType>) {
  client.setQueryData<ListType[]>(keys.types, (types) =>
    types?.map((type) => (type.id === listTypeId ? { ...type, ...patch } : type)),
  )
}

export function useCreateListType() {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (type: CreateListTypeRequest) => api.post<ListType>('/list-types', type),
    // Added at once, so that the type's own screen can open straight away.
    onSuccess: (type) =>
      client.setQueryData<ListType[]>(keys.types, (types) => types && [...types, type]),
  })
}

export function useRenameListType(listTypeId: string) {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (name: string) =>
      api.put(`/list-types/${listTypeId}`, { name } satisfies RenameListTypeRequest),
    onSuccess: (_answer, name) => {
      patchType(client, listTypeId, { name })
      // Every list shows the name of its type.
      void client.invalidateQueries({ queryKey: keys.lists })
    },
  })
}

export function useSetHasQuantities(listTypeId: string) {
  const client = useQueryClient()

  return useInstantChange({
    queryKey: keys.types,
    affects: [keys.types, keys.lists],
    send: (hasQuantities: boolean) =>
      api.put(`/list-types/${listTypeId}/has-quantities`, {
        hasQuantities,
      } satisfies SetHasQuantitiesRequest),
    show: (hasQuantities) => {
      patchType(client, listTypeId, { hasQuantities })
      return () => patchType(client, listTypeId, { hasQuantities: !hasQuantities })
    },
  })
}

/** Every change to categories answers with all of the type's categories, in order. */
function useCategoryChange<TInput>(
  listTypeId: string,
  mutationFn: (input: TInput) => Promise<Category[]>,
) {
  const client = useQueryClient()

  return useMutation({
    mutationFn,
    onSuccess: (categories) => {
      patchType(client, listTypeId, { categories })
      // Every list of this type is now grouped differently.
      void client.invalidateQueries({ queryKey: keys.lists })
    },
  })
}

export function useAddCategory(listTypeId: string) {
  return useCategoryChange(listTypeId, (name: string) =>
    api.post<Category[]>(`/list-types/${listTypeId}/categories`, { name }),
  )
}

export function useRenameCategory(listTypeId: string) {
  return useCategoryChange(listTypeId, (input: { categoryId: string; name: string }) =>
    api.put<Category[]>(`/list-types/${listTypeId}/categories/${input.categoryId}`, {
      name: input.name,
    }),
  )
}

export function useMoveCategory(listTypeId: string) {
  return useCategoryChange(
    listTypeId,
    ({ categoryId, direction }: { categoryId: string; direction: MoveDirection }) =>
      api.post<Category[]>(`/list-types/${listTypeId}/categories/${categoryId}/move`, {
        direction,
      } satisfies MoveCategoryRequest),
  )
}

export function useDeleteCategory(listTypeId: string) {
  return useCategoryChange(listTypeId, (categoryId: string) =>
    api.delete<Category[]>(`/list-types/${listTypeId}/categories/${categoryId}`),
  )
}

// Members

export function useInviteMember(listId: string) {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (email: string) =>
      api.post<Member>(`/lists/${listId}/members`, { email } satisfies InviteMemberRequest),
    onSuccess: () => client.invalidateQueries({ queryKey: keys.lists }),
  })
}

export function useRemoveMember(listId: string) {
  const client = useQueryClient()

  return useMutation({
    mutationFn: (memberId: string) => api.delete(`/lists/${listId}/members/${memberId}`),
    onSuccess: () => client.invalidateQueries({ queryKey: keys.lists }),
  })
}

// Account

/** Also signs out, which leaves the page. */
export function useDeleteAccount() {
  return useMutation({
    mutationFn: async () => {
      await api.delete('/account')
      await signOut()
    },
  })
}
