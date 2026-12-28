import { Link } from 'react-router'
import { useLists } from '@/api/hooks'
import { CardSkeleton, EmptyState, ErrorState } from '@/components/ui/States'
import { TypeIcon } from '@/components/ui/TypeIcon'

/** The lists that still have something to do. */
export function TodayScreen() {
  const { data: lists, isPending, error, refetch } = useLists()
  const active = lists?.filter((list) => list.openCount > 0)

  return (
    <>
      <header className="shrink-0 px-5 pt-[22px] pb-2">
        <h1 className="text-[29px]">Today</h1>
        <p className="text-[12.5px] text-ink/55">Lists with something still open.</p>
      </header>

      <main className="scrollbar-none flex-1 overflow-y-auto px-5 pb-4">
        {isPending && <CardSkeleton rows={2} />}
        <ErrorState error={error} onRetry={() => void refetch()} />
        {active?.length === 0 && (
          <EmptyState title="Nothing open" hint="Everything on every list is ticked off." />
        )}

        <ul className="flex flex-col gap-3">
          {active?.map((list) => (
            <li key={list.id}>
              <Link
                to={`/lists/${list.id}`}
                className="flex min-h-[68px] items-center gap-3.5 rounded-card bg-surface p-3.5 transition-colors hover:bg-neutral-300/40"
              >
                <TypeIcon color={list.typeColor} className="size-10" />
                <span className="min-w-0 flex-1">
                  <span className="font-heading block truncate text-[16px]">{list.name}</span>
                  <span className="block text-[11.5px] text-ink/55">{list.openCount} left</span>
                </span>
              </Link>
            </li>
          ))}
        </ul>
      </main>
    </>
  )
}
