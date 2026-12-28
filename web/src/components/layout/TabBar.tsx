import { NavLink } from 'react-router'
import { Icon } from '@/components/ui/Icon'
import { cx } from '@/lib/cx'

const tabs = [
  { to: '/lists', label: 'Lists', icon: 'lists' },
  { to: '/today', label: 'Today', icon: 'today' },
  { to: '/types', label: 'Types', icon: 'types' },
] as const

export function TabBar() {
  return (
    <nav
      aria-label="Main"
      className="shrink-0 bg-surface px-4 pt-2 pb-[max(12px,env(safe-area-inset-bottom))]"
    >
      <ul className="flex">
        {tabs.map((tab) => (
          <li key={tab.to} className="flex-1">
            <NavLink
              to={tab.to}
              className={({ isActive }) =>
                cx(
                  'flex min-h-[56px] flex-col items-center justify-center gap-1 rounded-2xl transition-colors',
                  isActive ? 'text-accent' : 'text-ink/45',
                )
              }
            >
              <Icon name={tab.icon} size={22} />
              <span className="text-[10.5px] leading-none">{tab.label}</span>
            </NavLink>
          </li>
        ))}
      </ul>
    </nav>
  )
}
