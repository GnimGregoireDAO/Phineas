import { UserButton } from '@clerk/react'
import { useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { useCurrentProfile } from '../../features/auth/currentProfile'
import { roleLabels, type RoleName } from '../roles'

interface NavItem {
  label: string
  to: string
  roles: RoleName[]
}

const allRoles: RoleName[] = ['Director', 'SalesAdvisor', 'MechanicPreparer']

// Clients, documents and transactions links are added by their own features.
const navItems: NavItem[] = [
  { label: 'Tableau de bord', to: '/dashboard', roles: allRoles },
  { label: 'Inventaire', to: '/vehicles', roles: allRoles },
  { label: 'Scan', to: '/scan', roles: allRoles },
]

function AppShell() {
  const { state, hasRole } = useCurrentProfile()
  const [menuOpen, setMenuOpen] = useState(false)
  const roles = state.status === 'ready' ? state.profile.roles : []

  return (
    <div className="dashboard-page">
      <header className="app-header">
        <Link className="auth-brand dashboard-brand" to="/dashboard">
          <span className="auth-brand-mark" aria-hidden="true">P</span>
          <span>
            <span className="auth-brand-name">Phineas</span>
            <span className="auth-brand-caption">Concession Rive-Nord</span>
          </span>
        </Link>
        <button
          aria-controls="app-nav"
          aria-expanded={menuOpen}
          className="app-menu-toggle"
          onClick={() => setMenuOpen((open) => !open)}
          type="button"
        >
          Menu
        </button>
        <nav
          aria-label="Navigation principale"
          className={menuOpen ? 'app-nav app-nav-open' : 'app-nav'}
          id="app-nav"
        >
          {navItems
            .filter((item) => hasRole(...item.roles))
            .map((item) => (
              <NavLink
                className="app-nav-link"
                key={item.to}
                onClick={() => setMenuOpen(false)}
                to={item.to}
              >
                {item.label}
              </NavLink>
            ))}
        </nav>
        <div className="dashboard-account">
          <span className="dashboard-role">
            {roles.map((role) => roleLabels[role] ?? role).join(', ')}
          </span>
          <UserButton />
        </div>
      </header>
      <Outlet />
    </div>
  )
}

export default AppShell
