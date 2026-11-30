import { localized } from '../../i18n'
import type { RoleName } from '../../shared/roles'

export const assignableRoles: readonly RoleName[] = ['Director', 'SalesAdvisor', 'MechanicPreparer']

const fr = {
  breadcrumbHome: 'Tableau de bord',
  breadcrumbUsers: 'Utilisateurs',
  title: 'Utilisateurs',
  subtitle: (count: number) => `${count} compte${count > 1 ? 's' : ''} utilisateur${count > 1 ? 's' : ''}`,
  loading: 'Chargement des comptes…',
  errorTitle: 'Impossible de charger les utilisateurs',
  emptyTitle: 'Aucun compte utilisateur',
  emptyMessage: 'Les profils créés par Clerk apparaîtront ici.',
  columnUser: 'Utilisateur',
  columnEmail: 'Courriel',
  columnRole: 'Rôle',
  columnActions: 'Attribution',
  pendingRole: 'En attente d’accès',
  roleLabel: (displayName: string) => `Rôle de ${displayName}`,
  submit: 'Attribuer',
  submitting: 'Attribution…',
}

const en: typeof fr = {
  breadcrumbHome: 'Dashboard',
  breadcrumbUsers: 'Users',
  title: 'Users',
  subtitle: (count: number) => `${count} user account${count === 1 ? '' : 's'}`,
  loading: 'Loading accounts…',
  errorTitle: 'Unable to load users',
  emptyTitle: 'No user accounts',
  emptyMessage: 'Profiles created by Clerk will appear here.',
  columnUser: 'User',
  columnEmail: 'Email',
  columnRole: 'Role',
  columnActions: 'Assignment',
  pendingRole: 'Awaiting access',
  roleLabel: (displayName: string) => `Role of ${displayName}`,
  submit: 'Assign',
  submitting: 'Assigning…',
}

const es: typeof fr = {
  breadcrumbHome: 'Tablero',
  breadcrumbUsers: 'Usuarios',
  title: 'Usuarios',
  subtitle: (count: number) => `${count} cuenta${count > 1 ? 's' : ''} de usuario`,
  loading: 'Cargando cuentas…',
  errorTitle: 'No se pueden cargar los usuarios',
  emptyTitle: 'Ninguna cuenta de usuario',
  emptyMessage: 'Los perfiles creados por Clerk aparecerán aquí.',
  columnUser: 'Usuario',
  columnEmail: 'Correo',
  columnRole: 'Rol',
  columnActions: 'Asignación',
  pendingRole: 'Acceso pendiente',
  roleLabel: (displayName: string) => `Rol de ${displayName}`,
  submit: 'Asignar',
  submitting: 'Asignando…',
}

export const messages = localized({ fr, en, es })