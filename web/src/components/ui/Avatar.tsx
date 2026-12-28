import type { Member } from '@/api/types'
import { cx } from '@/lib/cx'

/** The overlapping circles of initials. */
export function AvatarStack({ members, large = false }: { members: Member[]; large?: boolean }) {
  return (
    <span className="flex items-center">
      {members.map((member) => (
        <span
          key={member.id}
          title={member.displayName}
          className={cx(
            'grid place-items-center rounded-full border-2 border-surface font-bold text-ground',
            large
              ? 'size-[30px] text-[11px] not-first:-ml-[9px]'
              : 'size-[26px] text-[10px] not-first:-ml-2',
          )}
          style={{ background: member.avatarColor }}
        >
          {member.initials}
        </span>
      ))}
    </span>
  )
}
