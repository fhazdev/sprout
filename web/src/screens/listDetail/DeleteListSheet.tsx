import { useNavigate } from 'react-router'
import { useDeleteList } from '@/api/hooks'
import type { List } from '@/api/types'
import { Button } from '@/components/ui/Button'
import { Sheet } from '@/components/ui/Sheet'
import { ErrorState } from '@/components/ui/States'
import { countOthers } from '@/lib/countOthers'
import { plural } from '@/lib/plural'

/** Says what will be lost, because deleting a list cannot be undone. */
function warning(list: List): string {
  const others = countOthers(list.members)
  const parts = [
    list.items.length > 0 && `its ${plural(list.items.length, 'item')} will be deleted`,
    others > 0 && `${plural(others, 'other person', 'other people')} will lose it too`,
  ].filter(Boolean)

  return parts.length > 0
    ? `The list and everything on it goes for good: ${parts.join(', and ')}. This cannot be undone.`
    : 'The list goes for good. This cannot be undone.'
}

export function DeleteListSheet({ list, onClose }: { list: List; onClose: () => void }) {
  const navigate = useNavigate()
  const deleteList = useDeleteList()

  return (
    <Sheet onClose={onClose} title={`Delete ${list.name}?`}>
      <p className="mt-2 mb-4 px-1 text-[13.5px] text-ink/70">{warning(list)}</p>
      <ErrorState error={deleteList.error} />

      <div className="mt-4 flex flex-col gap-2 px-1">
        <Button
          variant="danger"
          disabled={deleteList.isPending}
          onClick={() =>
            deleteList.mutate(list.id, {
              onSuccess: () => void navigate('/lists', { replace: true }),
            })
          }
        >
          {deleteList.isPending ? 'Deleting…' : 'Delete list'}
        </Button>
        <Button variant="secondary" onClick={onClose}>
          Cancel
        </Button>
      </div>
    </Sheet>
  )
}
