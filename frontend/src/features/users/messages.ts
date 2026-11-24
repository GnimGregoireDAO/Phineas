import type { RoleName } from '../../shared/roles'

// The API owns the exact role names; this order only drives the select display.
export const assignableRoles: readonly RoleName[] = [
  'Director',
  'SalesAdvisor',
  'MechanicPreparer',
]

export const messages = {
  breadcrumbHome: 'Tableau de bord',
  breadcrumbUsers: 'Utilisateurs',
  title: 'Utilisateurs',
  subtitle: (count: number) =>
    `${count} compte${count > 1 ? 's' : ''} utilisateur${count > 1 ? 's' : ''}`,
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
