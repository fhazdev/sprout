import type { ReactNode } from 'react'
import { BackLink } from '@/components/layout/BackLink'

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-2 text-[14px] leading-relaxed text-ink/75">
      <h2 className="text-[18px] text-ink">{title}</h2>
      {children}
    </section>
  )
}

/** Must stay true to what Sprout stores and logs. The log lines are listed in docs/plan.md, under "Telemetry". */
export function PrivacyScreen() {
  return (
    <>
      <header className="shrink-0 px-5 pt-3">
        <BackLink to="/" label="Sprout" />
        <h1 className="mt-1 text-[26px]">Privacy</h1>
      </header>

      <main className="scrollbar-none flex flex-1 flex-col gap-6 overflow-y-auto px-5 pt-3 pb-8">
        <p className="text-[14px] leading-relaxed text-ink/75">
          Sprout is a small app for sharing lists, open only to people who have been invited. It has
          no ads, does not sell anything about you, and does not follow you to other sites.
        </p>

        <Section title="What Sprout keeps">
          <ul className="flex list-disc flex-col gap-1.5 pl-5">
            <li>
              Your name and email address, which come from Google when you sign in. Sprout never
              sees your Google password.
            </li>
            <li>Your lists, items, types and categories, and who you share them with.</li>
            <li>The email addresses of people who have been invited, even before they sign in.</li>
          </ul>
          <p>
            If you sign in without having been invited, the sign-in service still keeps your name
            and email address.
          </p>
        </Section>

        <Section title="Who can see it">
          <p>
            Everyone on a list can see what is on it, and the names and email addresses of the other
            people on it. The person who runs Sprout looks after the database, so they could see
            what is in it.
          </p>
        </Section>

        <Section title="What is recorded about use">
          <p>
            To keep Sprout working, each request is recorded: what kind it was, whether it worked,
            how long it took, technical details if it failed, and the app's version. These records
            never include your name, your email address, your IP address or anything you typed. They
            are deleted after 30 days at most.
          </p>
          <p>
            Once a day they are added up into totals, such as how many requests there were and how
            long they took. The totals are kept, and do not say who did what. A short note of each
            failed request is kept for 90 days: when it was, what kind of request, and the type of
            error.
          </p>
          <p>
            Visits are counted, without recording whose they are. For this, a cookie holds the time
            you last did something in Sprout, and nothing else. It is deleted when you close your
            browser.
          </p>
          <p>
            When Sprout loads, the time it took is recorded. If something in it breaks, so are the
            type of error and the place in Sprout's own code. Neither says who you are or what was
            on your screen.
          </p>
          <p>Your browser also keeps you signed in, until you sign out or 30 days have passed.</p>
        </Section>

        <Section title="Where it is kept">
          <p>
            In the United States, with two companies: Amazon Web Services runs the app and its
            sign-in, and Neon runs the database. Google handles your sign-in and supplies the fonts.
            Like any website, these services receive your IP address when your browser contacts
            them.
          </p>
        </Section>

        <Section title="Deleting your account">
          <p>
            Open <strong>Account</strong> from your lists, then <strong>Delete account</strong>.
            Your account, your lists and your types are deleted at once, along with your email
            address in invitations and in the sign-in service. People you shared your lists with
            lose them too. Items you added to other people's lists stay, without your name.
          </p>
          <p>
            Backups of the database are made by hand from time to time, and can hold a copy until
            they are replaced.
          </p>
          <p>If you cannot sign in, ask the person who invited you.</p>
        </Section>
      </main>
    </>
  )
}
