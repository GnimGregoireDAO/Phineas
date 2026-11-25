import i18n from '../../i18n'
import { useState } from 'react'
import type { RoleName } from '../../shared/roles'
import ErrorState from '../../shared/ui/ErrorState'
import LoadingState from '../../shared/ui/LoadingState'
import EmptyState from '../../shared/ui/EmptyState'
import { assignableRoles, messages } from './messages'
import { roleLabels } from '../../shared/roles'
import { useUsers } from './useUsers'
import type { User } from './types'

function RoleBadge({ roles }: { roles: string[] }) {
  if (roles.length === 0) {
    return <span className="user-role-pending">{messages.pendingRole}</span>
  }

  return (
    <>
      {roles.map((role) => (
        <span className="user-role" key={role}>
          {roleLabels[role] ?? role}
        </span>
      ))}
    </>
  )
}

function UserRow({
  user,
  submitting,
  onAssign,
}: {
  user: User
  submitting: boolean
  onAssign: (userId: string, roleName: string) => void
}) {
  const [selected, setSelected] = useState<RoleName>('SalesAdvisor')
  const label = messages.roleLabel(user.displayName)

  return (
    <tr>
      <td data-label={messages.columnUser}>
        <strong>{user.displayName}</strong>
      </td>
      <td data-label={messages.columnEmail}>{user.email}</td>
      <td data-label={messages.columnRole}>
        <RoleBadge roles={user.roles} />
      </td>
      <td data-label={messages.columnActions}>
        <label className="visually-hidden" htmlFor={`role-${user.id}`}>
          {label}
        </label>
        <select
          id={`role-${user.id}`}
          value={selected}
          onChange={(event) => setSelected(event.target.value as RoleName)}
        >
          {assignableRoles.map((role) => (
            <option key={role} value={role}>
              {roleLabels[role]}
            </option>
          ))}
        </select>
        <button
          className="user-assign"
          disabled={submitting}
          onClick={() => onAssign(user.id, selected)}
          type="button"
        >
          {submitting ? messages.submitting : messages.submit}
        </button>
      </td>
    </tr>
  )
}

function UsersPage() {
  const { users, error, submitting, assignError, reload, assignRole } = useUsers()

  return (
    <div className="vehicle-page">
      <nav aria-label={i18n.t('breadcrumb')} className="breadcrumb">
        <span>{messages.breadcrumbHome}</span>
        <span aria-hidden="true">›</span>
        <span aria-current="page">{messages.breadcrumbUsers}</span>
      </nav>

      <header className="vehicle-heading">
        <h1>{messages.title}</h1>
        {users ? <p>{messages.subtitle(users.length)}</p> : null}
      </header>

      {error ? (
        <ErrorState
          headingLevel="h2"
          message={error}
          onRetry={reload}
          title={messages.errorTitle}
        />
      ) : null}

      {!error && users === null ? (
        <LoadingState message={messages.loading} />
      ) : null}

      {!error && users !== null && users.length === 0 ? (
        <EmptyState message={messages.emptyMessage} title={messages.emptyTitle} />
      ) : null}

      {!error && users !== null && users.length > 0 ? (
        <>
          {assignError ? (
            <p className="user-assign-error" role="alert">
              {assignError}
            </p>
          ) : null}
          <div className="vehicle-table-wrap">
            <table className="vehicle-table">
              <thead>
                <tr>
                  <th scope="col">{messages.columnUser}</th>
                  <th scope="col">{messages.columnEmail}</th>
                  <th scope="col">{messages.columnRole}</th>
                  <th scope="col">{messages.columnActions}</th>
                </tr>
              </thead>
              <tbody>
                {users.map((user) => (
                  <UserRow
                    key={user.id}
                    onAssign={assignRole}
                    submitting={submitting}
                    user={user}
                  />
                ))}
              </tbody>
            </table>
          </div>
        </>
      ) : null}
    </div>
  )
}

export default UsersPage
