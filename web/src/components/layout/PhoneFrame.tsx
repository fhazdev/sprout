import type { ReactNode } from 'react'

/** Fills a phone's screen. On a wider one, the app is a centred column of the design's width. */
export function PhoneFrame({ children }: { children: ReactNode }) {
  return (
    <div className="flex h-dvh justify-center bg-neutral-200">
      <div className="relative flex w-full max-w-[412px] flex-col overflow-hidden bg-ground shadow-organic-md">
        {children}
      </div>
    </div>
  )
}
