import { type SubmitEvent, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { useCreateList, useListTypes } from '@/api/hooks'
import { BackLink } from '@/components/layout/BackLink'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { CardSkeleton, ErrorState } from '@/components/ui/States'
import { TypeIcon } from '@/components/ui/TypeIcon'

export function NewListScreen() {
  const navigate = useNavigate()
  const { data: types, isPending, error, refetch } = useListTypes()
  const createList = useCreateList()
  const [name, setName] = useState('')
  const [chosenTypeId, setChosenTypeId] = useState<string>()

  // The API returns the default type first.
  const listTypeId = chosenTypeId ?? types?.[0]?.id

  function create(event: SubmitEvent) {
    event.preventDefault()
    if (!listTypeId) return

    // Without a name, the API calls it "Untitled list".
    createList.mutate(
      { name: name.trim(), listTypeId },
      { onSuccess: (list) => void navigate(`/lists/${list.id}`, { replace: true }) },
    )
  }

  return (
    <form onSubmit={create} className="flex min-h-0 flex-1 flex-col">
      <header className="shrink-0 px-5 pt-3">
        <BackLink to="/lists" label="Lists" />
        <h1 className="mt-1 text-[26px]">New list</h1>
        <p className="text-[12.5px] text-ink/60">
          The type decides which categories items can take.
        </p>
      </header>

      <main className="scrollbar-none flex-1 overflow-y-auto px-5 pt-4 pb-4">
        <Input
          value={name}
          onChange={(event) => setName(event.target.value)}
          placeholder="List name"
          aria-label="List name"
          maxLength={120}
        />

        <fieldset className="mt-5">
          <legend className="label-micro mb-2 px-1">List type</legend>
          {isPending && <CardSkeleton />}
          <ErrorState error={error} onRetry={() => void refetch()} />

          <div className="flex flex-col gap-2.5">
            {types?.map((type) => {
              const swatch = type.categories[0]
              const selected = type.id === listTypeId

              return (
                <label
                  key={type.id}
                  className="flex min-h-[76px] cursor-pointer items-center gap-3.5 rounded-card border-[2.75px] border-transparent bg-surface p-3.5 transition-colors has-checked:border-accent has-checked:bg-accent-200 has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-accent"
                  style={
                    selected ? { background: swatch?.tint, borderColor: swatch?.color } : undefined
                  }
                >
                  <input
                    type="radio"
                    name="type"
                    className="sr-only"
                    aria-label={type.name}
                    checked={selected}
                    onChange={() => setChosenTypeId(type.id)}
                  />
                  <TypeIcon color={swatch?.color} className="size-[38px]" />
                  <span className="min-w-0">
                    <span className="font-heading block text-[16px]">{type.name}</span>
                    <span className="block truncate text-[11.5px] text-ink/60">
                      {type.categories.map((category) => category.name).join(' · ') ||
                        (type.blurb ?? 'A plain checklist, no categories')}
                    </span>
                  </span>
                </label>
              )
            })}
          </div>
        </fieldset>

        <Link
          to="/types"
          className="font-heading mt-2 inline-flex min-h-[44px] items-center gap-1.5 rounded-full px-4 text-[13px] text-accent hover:bg-accent/10"
        >
          <span aria-hidden>＋</span> New list type
        </Link>

        <ErrorState error={createList.error} />
      </main>

      <div className="shrink-0 bg-surface px-[18px] pt-3 pb-[18px]">
        <Button type="submit" className="w-full" disabled={!listTypeId || createList.isPending}>
          Create list
        </Button>
      </div>
    </form>
  )
}
