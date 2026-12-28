import { type SubmitEvent, useState } from 'react'
import { fieldMessage } from '@/api/client'
import { Button } from './Button'
import { Input } from './Input'

interface RenameFormProps {
  name: string
  maxLength: number
  error: Error | null
  isSaving: boolean
  /** Not called if the name is blank or has not changed. Close the form once it is saved. */
  onSave: (name: string) => void
  onClose: () => void
}

export function RenameForm({ name, maxLength, error, isSaving, onSave, onClose }: RenameFormProps) {
  const [draft, setDraft] = useState(name)

  function save(event: SubmitEvent) {
    event.preventDefault()
    const newName = draft.trim()
    if (!newName || newName === name) onClose()
    else onSave(newName)
  }

  return (
    <form onSubmit={save} className="flex min-w-0 flex-1 items-start gap-2">
      <Input
        autoFocus
        className="bg-ground"
        value={draft}
        onChange={(event) => setDraft(event.target.value)}
        onKeyDown={(event) => {
          if (event.key === 'Escape') onClose()
        }}
        aria-label={`Rename ${name}`}
        maxLength={maxLength}
        error={fieldMessage(error, 'name')}
      />
      <Button type="submit" size="small" className="mt-[3px] shrink-0" disabled={isSaving}>
        Save
      </Button>
      <Button variant="quiet" size="small" className="mt-[3px] shrink-0" onClick={onClose}>
        Cancel
      </Button>
    </form>
  )
}
