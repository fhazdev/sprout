import type { Member } from '@/api/types'

/** How many people are on a list besides you. */
export function countOthers(members: Member[]): number {
  return members.filter((member) => !member.isYou).length
}
