import { localized } from '../i18n'

export type RoleName = 'Director' | 'SalesAdvisor' | 'MechanicPreparer'

export const roleLabels = localized<Record<string, string>>({
  fr: {
    Director: 'Directeur ventes / F&A',
    SalesAdvisor: 'Conseiller aux ventes',
    MechanicPreparer: 'Mécanicien / préparateur',
  },
  en: {
    Director: 'Sales / F&I director',
    SalesAdvisor: 'Sales advisor',
    MechanicPreparer: 'Mechanic / preparer',
  },
  es: {
    Director: 'Director de ventas / F&I',
    SalesAdvisor: 'Asesor de ventas',
    MechanicPreparer: 'Mecánico / preparador',
  },
})