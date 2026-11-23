import type { VehicleStatus } from './types'

export const statusLabels: Record<VehicleStatus, string> = {
  InInspection: 'Inspection en cours',
  Cleaning: 'Nettoyage en cours',
  Available: 'Prêt à vendre',
  Reserved: 'Réservé',
  Sold: 'Vendu',
}

const plural = (count: number) => (count > 1 ? 's' : '')

export const messages = {
  breadcrumbHome: 'Accueil',
  breadcrumbInventory: 'Inventaire',
  title: 'Inventaire',
  subtitle: (count: number) =>
    `${count} véhicule${plural(count)} · un code QR unique est créé à chaque ajout`,
  searchLabel: 'Recherche',
  searchPlaceholder: 'Marque, modèle, VIN ou n° de stock — essayez « Tesla »',
  statusLabel: 'Statut',
  statusAll: 'Toutes',
  sortLabel: 'Trier par',
  sortFields: {
    make: 'Marque',
    model: 'Modèle',
    year: 'Année',
    mileage: 'Kilométrage',
    status: 'Statut',
  },
  orderAscending: 'Croissant',
  orderDescending: 'Décroissant',
  columnVehicle: 'Véhicule',
  columnStatus: 'Statut',
  columnVin: 'VIN',
  columnYear: 'Année',
  columnMileage: 'Kilométrage',
  open: 'Ouvrir',
  loading: 'Chargement de l’inventaire…',
  errorTitle: 'Impossible de charger l’inventaire',
  emptyTitle: 'Aucun véhicule ne correspond',
  emptyMessage: 'Modifiez la recherche ou le filtre de statut.',
  showing: (from: number, to: number, total: number) =>
    `${from}–${to} véhicule${plural(to - from + 1)} affiché${plural(to - from + 1)} sur ${total}`,
  previous: 'Précédent',
  next: 'Suivant',
  pageOf: (page: number, totalPages: number) => `Page ${page} sur ${totalPages}`,
  detailLoading: 'Chargement du véhicule…',
  detailErrorTitle: 'Impossible de charger ce véhicule',
  notFoundTitle: 'Véhicule introuvable',
  notFoundMessage: 'Ce véhicule n’existe pas ou a été supprimé.',
  backToInventory: 'Retour à l’inventaire',
  fieldStock: 'N° de stock',
  fieldVin: 'VIN',
  fieldYear: 'Année',
  fieldMileage: 'Kilométrage',
  fieldColor: 'Couleur',
  fieldDescription: 'Description',
  fieldStatus: 'Statut',
  mileageUnit: 'km',
}
