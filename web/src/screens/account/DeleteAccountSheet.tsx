import { useDeleteAccount, useLists } from '@/api/hooks'
import type { Account, ListSummary } from '@/api/types'
import { Button } from '@/components/ui/Button'
import { Sheet } from '@/components/ui/Sheet'
import { ErrorState } from '@/components/ui/States'
import { countOthers } from '@/lib/countOthers'
import { plural } from '@/lib/plural'

/** Says what will be lost. It has no numbers if the lists have not loaded. */
function lostLists(lists: ListSummary[] = []): string {
  const own = lists.filter((list) =>
    list.members.some((member) => member.isYou && member.role === 'Owner'),
  )
  const shared = own.filter((list) => countOthers(list.members) > 0).length
  if (own.length === 0) return 'Your account, your lists and your types go for good.'

  const lost = `Your account, your types and your ${plural(own.length, 'list')} go for good.`
  if (shared === 0) return lost
  return `${lost} You share ${shared} of them, and the other people will lose ${shared === 1 ? 'it' : 'them'} too.`
}

export function DeleteAccountSheet({
  account,
  onClose,
}: {
  account: Account
  onClose: () => void
}) {
  const { data: lists } = useLists()
  const deleteAccount = useDeleteAccount()
  // Afterwards the page is on its way to sign out, so there is nothing left to press.
  const busy = deleteAccount.isPending || deleteAccount.isSuccess

  return (
    <Sheet onClose={onClose} title="Delete your account?">
      <div className="mt-2 mb-4 flex flex-col gap-2 px-1 text-[13.5px] text-ink/70">
        <p>{lostLists(lists)}</p>
        <p>Items you added to other people's lists stay, without your name.</p>
        <p>
          This cannot be undone.
          {!account.isAppOwner && ' To use Sprout again, you would need a new invitation.'}
        </p>
      </div>
      <ErrorState error={deleteAccount.error} />

      <div className="mt-4 flex flex-col gap-2 px-1">
        <Button variant="danger" disabled={busy} onClick={() => deleteAccount.mutate()}>
          {busy ? 'Deleting…' : 'Delete account'}
        </Button>
        <Button variant="secondary" disabled={busy} onClick={onClose}>
          Cancel
        </Button>
      </div>
    </Sheet>
  )
}
