import { type ReactNode, useEffect, useId, useRef } from 'react'

interface SheetProps {
  onClose: () => void
  title: string
  children: ReactNode
}

/**
 * A panel that slides over the bottom of the screen. It is open for as long as it is rendered. The browser's own
 * dialog keeps the keyboard inside it, and returns focus when it closes.
 */
export function Sheet({ onClose, title, children }: SheetProps) {
  const dialog = useRef<HTMLDialogElement>(null)
  const titleId = useId()

  useEffect(() => {
    const element = dialog.current
    element?.showModal()
    return () => element?.close()
  }, [])

  return (
    // biome-ignore lint/a11y/useKeyWithClickEvents: Escape already closes a dialog.
    <dialog
      ref={dialog}
      aria-labelledby={titleId}
      onCancel={(event) => {
        event.preventDefault()
        onClose()
      }}
      onClick={(event) => {
        // The panel fills the dialog, so a click on the dialog itself is a click outside it.
        if (event.target === event.currentTarget) onClose()
      }}
      className="mx-auto mt-auto mb-0 w-full max-w-[412px] rounded-t-[32px] bg-surface text-ink shadow-organic-lg backdrop:bg-neutral-900/45"
    >
      <div className="px-3.5 pt-[18px] pb-[max(26px,env(safe-area-inset-bottom))]">
        <h2 id={titleId} className="px-1 text-[19px]">
          {title}
        </h2>
        {children}
      </div>
    </dialog>
  )
}
