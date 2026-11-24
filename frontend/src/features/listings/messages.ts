import type { ListingLanguage } from './types'

export const languageLabels: Record<ListingLanguage, string> = {
  fr: 'Français',
  en: 'English',
  es: 'Español',
}

export const listingMessages = {
  title: 'Annonce de vente',
  intro: 'Générez une proposition avec l’IA ou rédigez le texte vous-même. Rien n’est enregistré sans votre relecture.',
  languageLabel: 'Langue',
  toneLabel: 'Ton (facultatif)',
  tonePlaceholder: 'Ex. : dynamique, sobre',
  generate: 'Générer avec l’IA',
  regenerate: 'Régénérer',
  generating: 'Génération…',
  retry: 'Réessayer',
  suggestionReady: 'Nouvelle suggestion disponible : votre texte actuel est conservé.',
  replace: 'Remplacer par la nouvelle suggestion',
  titleLabel: 'Titre de l’annonce',
  descriptionLabel: 'Texte de l’annonce',
  counter: (length: number, max: number) => `${length} / ${max}`,
  reviewedLabel: 'J’ai relu et approuvé ce texte',
  save: 'Enregistrer le texte approuvé',
  saving: 'Enregistrement…',
  saved: 'Brouillon d’annonce enregistré.',
  titleTooLong: 'Le titre ne peut pas dépasser 200 caractères.',
  descriptionTooLong: 'Le texte ne peut pas dépasser 5000 caractères.',
  tooManyRequests: 'Trop de demandes, réessayez dans un instant.',
  unavailable: 'Service de génération indisponible — vous pouvez rédiger manuellement.',
  vehicleGone: 'Ce véhicule n’existe plus.',
  denied: 'Votre rôle ne permet pas cette action.',
  unexpected: 'Une erreur inattendue est survenue.',
}