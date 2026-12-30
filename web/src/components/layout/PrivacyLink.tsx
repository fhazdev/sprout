import { Link } from 'react-router'

export function PrivacyLink() {
  return (
    <Link
      to="/privacy"
      className="inline-flex min-h-[44px] items-center self-center px-3 text-[13px] text-accent-700 hover:underline"
    >
      Privacy
    </Link>
  )
}
