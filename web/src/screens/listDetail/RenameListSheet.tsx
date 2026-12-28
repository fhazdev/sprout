import { useRenameList } from '@/api/hooks'
import type { List } from '@/api/types'
import { RenameForm } from '@/components/ui/RenameForm'
import { Sheet } from '@/components/ui/Sheet'

export function RenameListSheet({ list, onClose }: { list: List; onClose: () => void }) {
  const rename = useRenameList(list.id)

  return (
    <Sheet onClose={onClose} title="Rename list">
      <div className="mt-3 flex px-1">
        <RenameForm
          name={list.name}
          maxLength={120}
          error={rename.error}
          isSaving={rename.isPending}
          onSave={(name) => rename.mutate(name, { onSuccess: onClose })}
          onClose={onClose}
        />
      </div>
    </Sheet>
  )
}
