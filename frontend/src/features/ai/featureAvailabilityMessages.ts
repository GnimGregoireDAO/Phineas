import { localized } from '../../i18n'

export type UnavailableAiFeature = 'assistant' | 'listing'

const fr = {
  assistant: {
    title: 'Assistant inventaire indisponible',
    body: 'Le serveur IA du projet scolaire est hors ligne afin d’éviter des frais récurrents. Aucune question ne sera envoyée à ce service.',
    alternative: 'Vous pouvez continuer à consulter et filtrer l’inventaire normalement.',
    close: 'Ouvrir l’inventaire',
  },
  listing: {
    title: 'Génération d’annonces indisponible',
    body: 'Le serveur IA du projet scolaire est hors ligne afin d’éviter des frais récurrents. Aucune donnée de véhicule ne sera envoyée à ce service.',
    alternative: 'Vous pouvez rédiger, relire et enregistrer une annonce manuellement.',
    close: 'Continuer manuellement',
  },
}

const en: typeof fr = {
  assistant: {
    title: 'Inventory assistant unavailable',
    body: 'The school project’s AI server is offline to avoid recurring costs. No question will be sent to that service.',
    alternative: 'You can still browse and filter the inventory as usual.',
    close: 'Open inventory',
  },
  listing: {
    title: 'Listing generation unavailable',
    body: 'The school project’s AI server is offline to avoid recurring costs. No vehicle data will be sent to that service.',
    alternative: 'You can write, review, and save a listing manually.',
    close: 'Continue manually',
  },
}

const es: typeof fr = {
  assistant: {
    title: 'Asistente de inventario no disponible',
    body: 'El servidor de IA del proyecto escolar está desconectado para evitar gastos recurrentes. No se enviará ninguna pregunta a ese servicio.',
    alternative: 'Puede consultar y filtrar el inventario normalmente.',
    close: 'Abrir inventario',
  },
  listing: {
    title: 'Generación de anuncios no disponible',
    body: 'El servidor de IA del proyecto escolar está desconectado para evitar gastos recurrentes. No se enviarán datos del vehículo a ese servicio.',
    alternative: 'Puede redactar, revisar y guardar un anuncio manualmente.',
    close: 'Continuar manualmente',
  },
}

export const featureAvailabilityMessages = localized<
  Record<UnavailableAiFeature, {
    title: string
    body: string
    alternative: string
    close: string
  }>
>({ fr, en, es })
