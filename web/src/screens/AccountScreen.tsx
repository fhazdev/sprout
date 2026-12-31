import { useState } from 'react'
import { Link } from 'react-router'
import { signOut } from '@/auth/cognito'
import { useAccount } from '@/auth/useAccount'
import { BackLink } from '@/components/layout/BackLink'
import { PrivacyLink } from '@/components/layout/PrivacyLink'
import { Button } from '@/components/ui/Button'
import { DeleteAccountSheet } from './account/DeleteAccountSheet'

export function AccountScreen() {
  const { data: account } = useAccount()
  const [deleting, setDeleting] = useState(false)

  if (!account) return null

  return (
    <>
      <header className="shrink-0 px-5 pt-3">
        <BackLink to="/lists" label="Lists" />
        <h1 className="mt-1 text-[26px]">Account</h1>
      </header>

      <main className="scrollbar-none flex flex-1 flex-col gap-3 overflow-y-auto px-5 pt-4 pb-6">
        <div className="mb-2 flex items-center gap-3.5 rounded-card bg-surface p-3.5">
          <span
            aria-hidden
            className="grid size-11 shrink-0 place-items-center rounded-full text-[14px] font-bold text-ground"
            style={{ background: account.avatarColor }}
          >
            {account.initials}
          </span>
          <span className="min-w-0 flex-1">
            <span className="block truncate text-[15px]">{account.displayName}</span>
            <span className="block truncate text-[12.5px] text-ink/55">{account.email}</span>
          </span>
        </div>

        {account.isAppOwner && (
          <Link
            to="/report"
            className="flex min-h-[52px] items-center justify-between rounded-full bg-surface px-5 text-[15px] hover:bg-ink/7"
          >
            Report
            <span aria-hidden>›</span>
          </Link>
        )}
        <Button variant="secondary" onClick={() => void signOut()}>
          Sign out
        </Button>
        <Button variant="ghost" onClick={() => setDeleting(true)}>
          Delete account
        </Button>
        <PrivacyLink />
      </main>

      {deleting && <DeleteAccountSheet account={account} onClose={() => setDeleting(false)} />}
    </>
  )
}
