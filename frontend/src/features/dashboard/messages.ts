import type { VehicleStatus } from './types'

export const statusLabels: Record<VehicleStatus, string> = {
  InInspection: 'Inspection en cours',
  Cleaning: 'Nettoyage en cours',
  Available: 'Prêt à vendre',
  Reserved: 'Réservé',
  Sold: 'Vendu',
}

export const messages = {
  greeting: (name: string) => `Bonjour ${name}`,
  summaryTitle: 'Inventaire par statut',
  recentTitle: 'Activité récente',
  recentCaption: 'Derniers changements de statut',
  quickActionsTitle: 'Actions rapides',
  loading: 'Chargement du tableau de bord…',
  errorTitle: 'Impossible de charger le tableau de bord',
  emptyInventoryTitle: 'Aucun véhicule en inventaire',
  emptyInventoryMessage: 'Les véhicules ajoutés apparaîtront ici.',
  emptyRecentTitle: 'Aucun changement récent',
  emptyRecentMessage: 'Les changements de statut apparaîtront ici.',
  addVehicle: 'Ajouter un véhicule',
  scanQr: 'Scanner un code QR',
  viewInventory: 'Voir l’inventaire',
  connectionReconnecting: 'Mises à jour en direct interrompues – reconnexion…',
  connectionInterrupted: 'Mises à jour en direct interrompues.',
  connectionRetry: 'Recharger maintenant',
}
