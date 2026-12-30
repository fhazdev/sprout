import sproutMark from '@/assets/sprout-mark.svg'
import { signOut } from '@/auth/cognito'
import { PrivacyLink } from '@/components/layout/PrivacyLink'
import { Button } from '@/components/ui/Button'

export function NotApprovedScreen({ onCheckAgain }: { onCheckAgain: () => void }) {
  return (
    <main className="flex flex-1 flex-col items-center justify-center gap-4 px-7 pb-10 text-center">
      <img src={sproutMark} alt="" className="size-[84px]" />
      <h1 className="text-[26px]">Not approved yet</h1>
      <p className="text-ink/60">
        Sprout is only open to people who have been invited. Ask the person who told you about it to
        invite this Google account to a list.
      </p>
      <Button className="w-full" onClick={onCheckAgain}>
        Check again
      </Button>
      <Button variant="ghost" size="small" onClick={() => void signOut()}>
        Sign out
      </Button>
      <PrivacyLink />
    </main>
  )
}
