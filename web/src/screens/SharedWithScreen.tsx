import { type SubmitEvent, useState } from 'react'
import { useParams } from 'react-router'
import { fieldMessage } from '@/api/client'
import { useInviteMember, useList, useRemoveMember } from '@/api/hooks'
import type { Member } from '@/api/types'
import { BackLink } from '@/components/layout/BackLink'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { RoundButton } from '@/components/ui/RoundButton'
import { ErrorState, RowSkeleton } from '@/components/ui/States'

function role(member: Member): string {
  if (member.role === 'Owner') return member.isYou ? 'Owner · you' : 'Owner'
  if (member.status === 'Invited') return 'Invited'
  return member.isYou ? 'Can edit · you' : 'Can edit'
}

export function SharedWithScreen() {
  const { listId = '' } = useParams()
  const { data: list, isPending, error, refetch } = useList(listId)
  const invite = useInviteMember(listId)
  const removeMember = useRemoveMember(listId)
  const [email, setEmail] = useState('')

  const isOwner = list?.myRole === 'Owner'

  function send(event: SubmitEvent) {
    event.preventDefault()
    if (!email.trim()) return

    invite.mutate(email.trim(), { onSuccess: () => setEmail('') })
  }

  return (
    <>
      <header className="shrink-0 bg-surface px-5 pt-3 pb-4">
        <BackLink to={`/lists/${listId}`} label={list?.name ?? 'Back'} />
        <h1 className="mt-1 text-[26px]">Shared with</h1>
      </header>

      <main className="scrollbar-none flex-1 overflow-y-auto px-5 pt-4 pb-4">
        {isPending && <RowSkeleton rows={3} />}
        <ErrorState error={error} onRetry={() => void refetch()} />

        <ul className="flex flex-col gap-2.5">
          {list?.members.map((member) => (
            <li
              key={member.id}
              className="flex min-h-[68px] items-center gap-3.5 rounded-card bg-surface px-3.5 py-3"
            >
              <span
                aria-hidden
                className="grid size-10 shrink-0 place-items-center rounded-full text-[13px] font-bold text-ground"
                style={{ background: member.avatarColor }}
              >
                {member.initials}
              </span>
              <span className="min-w-0 flex-1">
                <span className="block truncate text-[14.5px]">{member.displayName}</span>
                <span className="block text-[11.5px] text-ink/55">{role(member)}</span>
              </span>
              {isOwner && member.role !== 'Owner' && (
                <RoundButton
                  label={`Remove ${member.displayName}`}
                  circle="size-11 text-ink/45"
                  disabled={removeMember.isPending}
                  onClick={() => removeMember.mutate(member.id)}
                >
                  ×
                </RoundButton>
              )}
            </li>
          ))}
        </ul>

        <div className="mt-3">
          <ErrorState error={removeMember.error} />
        </div>
      </main>

      {isOwner && (
        <form onSubmit={send} noValidate className="flex shrink-0 flex-col gap-2 px-5 pb-4">
          <Input
            type="email"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            placeholder="name@email.com"
            aria-label="Invite by email"
            error={fieldMessage(invite.error, 'email')}
          />
          <Button type="submit" disabled={!email.trim() || invite.isPending}>
            Invite by email
          </Button>
        </form>
      )}
    </>
  )
}
