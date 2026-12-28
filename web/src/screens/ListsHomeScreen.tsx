import { Link, useNavigate } from 'react-router'
import { useLists } from '@/api/hooks'
import type { ListSummary } from '@/api/types'
import { signOut } from '@/auth/cognito'
import { useAccount } from '@/auth/useAccount'
import { AvatarStack } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { CardSkeleton, EmptyState, ErrorState } from '@/components/ui/States'
import { TypeIcon } from '@/components/ui/TypeIcon'
import { countOthers } from '@/lib/countOthers'

/** "5 left · shared with 2", or "5 left · just you". */
function summary(list: ListSummary): string {
  const others = countOthers(list.members)
  return `${list.openCount} left · ${others > 0 ? `shared with ${others}` : 'just you'}`
}

export function ListsHomeScreen() {
  const { data: account } = useAccount()
  const { data: lists, isPending, error, refetch } = useLists()
  const navigate = useNavigate()

  return (
    <>
      <header className="flex shrink-0 items-start gap-3 px-5 pt-[22px] pb-2">
        <div className="min-w-0 flex-1">
          <h1 className="text-[29px]">My lists</h1>
          <p className="truncate text-[12.5px] text-ink/55">{account?.email}</p>
        </div>
        <Button
          variant="quiet"
          size="small"
          className="mt-1 -mr-2 shrink-0"
          onClick={() => void signOut()}
        >
          Sign out
        </Button>
      </header>

      <main className="scrollbar-none flex-1 overflow-y-auto px-5 pb-4">
        {isPending && <CardSkeleton />}
        <ErrorState error={error} onRetry={() => void refetch()} />
        {lists?.length === 0 && (
          <EmptyState title="No lists yet" hint="Make one, pick its type, and start adding." />
        )}

        <ul className="flex flex-col gap-3">
          {lists?.map((list) => (
            <li key={list.id}>
              <Link
                to={`/lists/${list.id}`}
                className="flex min-h-[82px] items-center gap-3.5 rounded-card bg-surface p-[15px] transition-colors hover:bg-neutral-300/40"
              >
                <TypeIcon color={list.typeColor} className="size-11" />
                <span className="min-w-0 flex-1">
                  <span className="font-heading block truncate text-[17px]">{list.name}</span>
                  <span className="mt-1 flex flex-wrap items-center gap-2">
                    <span
                      className="rounded-full px-[9px] py-[2px] text-[10.5px]"
                      style={{ background: list.typeTint, color: list.typeDeep }}
                    >
                      {list.typeName}
                    </span>
                    <span className="text-xs text-ink/55">{summary(list)}</span>
                  </span>
                </span>
                <AvatarStack members={list.members} />
              </Link>
            </li>
          ))}
        </ul>
      </main>

      <div className="shrink-0 px-5 pb-3">
        <Button className="w-full" onClick={() => void navigate('/lists/new')}>
          <span aria-hidden>＋</span> New list
        </Button>
      </div>
    </>
  )
}
