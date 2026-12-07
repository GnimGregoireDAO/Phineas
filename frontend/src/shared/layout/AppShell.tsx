import { useCalling } from '../../features/calling/callingContext'
import { UserButton } from '@clerk/react'
import { useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { useCurrentProfile } from '../../features/auth/currentProfile'
import { useMessaging } from '../../features/messaging/messagingContext'
import { messagingMessages } from '../../features/messaging/messages'
import { UnreadBadge } from '../../features/messaging/components/UnreadBadge'
import LanguageSelector from '../../i18n/LanguageSelector'
import { useApiClient } from '../api/useApiClient'
import { roleLabels, type RoleName } from '../roles'

interface NavItem {
  labelKey: string
  to: string
  roles: RoleName[]
  icon: ReactNode
}

const allRoles: RoleName[] = ['Director', 'SalesAdvisor', 'MechanicPreparer']

const icon = (path: ReactNode) => (
  <svg
    aria-hidden="true"
    fill="none"
    height="20"
    stroke="currentColor"
    strokeLinecap="round"
    strokeLinejoin="round"
    strokeWidth="1.8"
    viewBox="0 0 24 24"
    width="20"
  >
    {path}
  </svg>
)

const navItems: NavItem[] = [
  {
    labelKey: 'nav.dashboard',
    to: '/dashboard',
    roles: allRoles,
    icon: icon(<path d="M4 4h7v7H4zM13 4h7v4h-7zM13 11h7v9h-7zM4 14h7v6H4z" />),
  },
  {
    labelKey: 'nav.inventory',
    to: '/vehicles',
    roles: allRoles,
    icon: icon(<path d="M5 16V11l2-5h10l2 5v5M3 16h18v3H3zM7 13h.01M17 13h.01" />),
  },
  {
    labelKey: 'nav.scan',
    to: '/scan',
    roles: allRoles,
    icon: icon(<path d="M4 8V4h4M16 4h4v4M20 16v4h-4M8 20H4v-4M4 12h16" />),
  },
  {
    labelKey: 'nav.clients',
    to: '/clients',
    roles: ['Director', 'SalesAdvisor'],
    icon: icon(<path d="M3 5h18v14H3zM9 11a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM5.5 16a3.5 3.5 0 0 1 7 0M15 9h3M15 13h3" />),
  },
  {
    labelKey: 'nav.transactions',
    to: '/transactions',
    roles: ['Director', 'SalesAdvisor'],
    icon: icon(<path d="M7 7h13l-4-4M17 17H4l4 4" />),
  },
  {
    labelKey: 'nav.messaging',
    to: '/messaging',
    roles: allRoles,
    icon: icon(
      <path d="M21 11.5a8.38 8.38 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.38 8.38 0 0 1-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 0 1-.9-3.8 8.5 8.5 0 0 1 4.7-7.6 8.38 8.38 0 0 1 3.8-.9h.5a8.48 8.48 0 0 1 8 8z" />,
    ),
  },
  {
    labelKey: 'nav.users',
    to: '/users',
    roles: ['Director'],
    icon: icon(<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75" />),
  },
]

function initials(name: string) {
  return name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join('')
}


function AppShell() {
  const { unreadCount } = useMessaging()
  const missedCalls = useCalling()?.missedCount ?? 0
  const { t } = useTranslation()
  const { state, hasRole } = useCurrentProfile()
  const client = useApiClient()
  const [menuOpen, setMenuOpen] = useState(false)
  const [pendingCount, setPendingCount] = useState<number | null>(null)
  const isDirector = hasRole('Director')
  const profile = state.status === 'ready' ? state.profile : null
  const roleText = profile?.roles.map((role) => roleLabels[role] ?? role).join(', ') ?? ''

  useEffect(() => {
    if (!isDirector) {
      return
    }

    const controller = new AbortController()

    client
      .get<{ roles: string[] }[]>('/users', { signal: controller.signal })
      .then((users) => {
        if (!controller.signal.aborted) {
          setPendingCount(users.filter((user) => user.roles.length === 0).length)
        }
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setPendingCount(null)
        }
      })

    return () => controller.abort()
  }, [client, isDirector])

  const pendingBadge = (to: string) =>
    to === '/users' && isDirector && pendingCount !== null && pendingCount > 0 ? pendingCount : undefined

  return (
    <div className="app-shell">
      <a className="skip-link" href="#main-content">
        {t('skipToContent')}
      </a>
      <aside className="app-sidebar">
        <div className="app-sidebar-top">
          <Link className="app-brand" to="/dashboard">
            <span className="auth-brand-mark" aria-hidden="true">P</span>
            <span>
              <span className="app-brand-name">Phineas</span>
              <span className="app-brand-caption">{t('brandCaption')}</span>
            </span>
          </Link>
          <button
            aria-controls="app-nav"
            aria-expanded={menuOpen}
            className="app-menu-toggle"
            onClick={() => setMenuOpen((open) => !open)}
            type="button"
          >
            {t('menu')}
          </button>
        </div>
        <nav
          aria-label={t('mainNavigation')}
          className={menuOpen ? 'app-nav app-nav-open' : 'app-nav'}
          id="app-nav"
        >
          <p className="app-nav-group">{t('operations')}</p>
          {navItems
            .filter((item) => hasRole(...item.roles))
            .map((item) => (
              <NavLink
                className="app-nav-link"
                key={item.to}
                onClick={() => setMenuOpen(false)}
                to={item.to}
              >
                {item.icon}
                {item.to === '/messaging'
                  ? messagingMessages.title
                  : t(item.labelKey)}
                {item.to === '/messaging' && (unreadCount !== null || missedCalls > 0) && (
                  <UnreadBadge count={(unreadCount ?? 0) + missedCalls} />
                )}
                {pendingBadge(item.to) !== undefined ? (
                  <span className="app-nav-badge">{pendingBadge(item.to)}</span>
                ) : null}
              </NavLink>
            ))}
        </nav>
        <LanguageSelector />
        {profile ? (
          <div className="app-user">
            <span aria-hidden="true" className="app-user-avatar">
              {initials(profile.displayName)}
            </span>
            <span className="app-user-text">
              <span className="app-user-name">{profile.displayName}</span>
              <span className="app-user-role">{roleText}</span>
            </span>
            <UserButton />
          </div>
        ) : null}
      </aside>
      <main className="app-main" id="main-content">
        <Outlet />
      </main>
    </div>
  )
}

export default AppShell