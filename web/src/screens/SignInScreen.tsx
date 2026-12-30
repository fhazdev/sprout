import { useMutation } from '@tanstack/react-query'
import { Navigate, useLocation } from 'react-router'
import sproutMark from '@/assets/sprout-mark.svg'
import { signIn } from '@/auth/cognito'
import { saveDestination } from '@/auth/destination'
import { useAccount } from '@/auth/useAccount'
import { PrivacyLink } from '@/components/layout/PrivacyLink'
import { Button } from '@/components/ui/Button'

export interface SignInState {
  /** Where to go after signing in. */
  from?: string
  /** True after coming back from Google without signing in. */
  failed?: boolean
}

export function SignInScreen() {
  const { data: account, error } = useAccount()
  const state = useLocation().state as SignInState | null
  const start = useMutation({
    mutationFn: () => {
      // After a failed attempt, the first destination is still saved.
      if (!state?.failed) saveDestination(state?.from)
      return signIn()
    },
  })

  // An error means that they have signed in, but cannot use Sprout. The other screens explain why.
  if (account || error) return <Navigate to="/lists" replace />

  const failed = start.isError || (state?.failed && start.isIdle)

  return (
    <main className="flex flex-1 flex-col justify-center gap-6 px-7 pb-10">
      <div className="flex flex-col items-center gap-4 text-center">
        <img src={sproutMark} alt="" className="size-[84px]" />
        <div>
          <h1 className="text-[38px] leading-[1.05]">Sprout</h1>
          <p className="text-ink/60">Lists you keep together.</p>
        </div>
      </div>

      {failed && (
        <p role="alert" className="text-center text-[12.5px] text-accent-700">
          Signing in did not finish. Try again.
        </p>
      )}

      <Button
        variant="secondary"
        className="w-full bg-surface!"
        disabled={start.isPending}
        onClick={() => start.mutate()}
      >
        <span
          aria-hidden
          className="mr-1 grid size-6 place-items-center rounded-full bg-ground font-body text-[12px] font-bold text-ink/70"
        >
          G
        </span>
        Continue with Google
      </Button>
      <PrivacyLink />
    </main>
  )
}
