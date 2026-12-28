import { type SubmitEvent, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { fieldMessage } from '@/api/client'
import { useCreateListType, useListTypes } from '@/api/hooks'
import { BackLink } from '@/components/layout/BackLink'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { CardSkeleton, ErrorState } from '@/components/ui/States'
import { TypeIcon } from '@/components/ui/TypeIcon'
import { plural } from '@/lib/plural'

const MAX_SWATCHES = 6

export function ListTypesScreen() {
  const navigate = useNavigate()
  const { data: types, isPending, error, refetch } = useListTypes()
  const createType = useCreateListType()
  const [name, setName] = useState('')

  function create(event: SubmitEvent) {
    event.preventDefault()
    if (!name.trim()) return

    // Opens the new type, because the next step is to add its categories.
    createType.mutate(
      { name: name.trim() },
      { onSuccess: (type) => void navigate(`/types/${type.id}`) },
    )
  }

  return (
    <>
      <header className="shrink-0 px-5 pt-3">
        <BackLink to="/lists" label="Lists" />
        <h1 className="mt-1 text-[26px]">List types</h1>
        <p className="text-[12.5px] text-ink/60">Each type carries its own categories.</p>
      </header>

      <main className="scrollbar-none flex-1 overflow-y-auto px-5 pt-4 pb-4">
        {isPending && <CardSkeleton />}
        <ErrorState error={error} onRetry={() => void refetch()} />

        <ul className="flex flex-col gap-2.5">
          {types?.map((type) => (
            <li key={type.id}>
              <Link
                to={`/types/${type.id}`}
                className="flex min-h-[78px] items-center gap-3.5 rounded-card bg-surface p-3.5 transition-colors hover:bg-neutral-300/40"
              >
                <TypeIcon color={type.categories[0]?.color} className="size-10" />
                <span className="min-w-0 flex-1">
                  <span className="font-heading block truncate text-[16px]">{type.name}</span>
                  <span className="block text-[11.5px] text-ink/55">
                    {plural(type.categories.length, 'category', 'categories')} ·{' '}
                    {plural(type.listCount, 'list')}
                  </span>
                </span>
                <span aria-hidden className="flex items-center">
                  {type.categories.slice(0, MAX_SWATCHES).map((category) => (
                    <span
                      key={category.id}
                      className="size-4 rounded-full border-2 border-surface not-first:-ml-[5px]"
                      style={{ background: category.color }}
                    />
                  ))}
                </span>
              </Link>
            </li>
          ))}
        </ul>

        <form
          onSubmit={create}
          className="mt-4 flex flex-col gap-2.5 rounded-card bg-accent-200 p-4"
        >
          <h2 className="text-[16px] text-accent-700">Add a type of your own</h2>
          <Input
            className="bg-ground"
            value={name}
            onChange={(event) => setName(event.target.value)}
            placeholder="e.g. Reading list"
            aria-label="New list type name"
            maxLength={80}
            error={fieldMessage(createType.error, 'name')}
          />
          <Button type="submit" disabled={!name.trim() || createType.isPending}>
            Create type
          </Button>
        </form>
      </main>
    </>
  )
}
