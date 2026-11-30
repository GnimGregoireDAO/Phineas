import { localized } from '../../i18n'
import type { VehicleInput } from './api'

export const vehicleLimits = {
  minYear: 1886,
  maxMakeLength: 100,
  maxModelLength: 100,
  maxColorLength: 50,
  maxDescriptionLength: 2000,
  vinLength: 17,
} as const

const vinPattern = /^[A-HJ-NPR-Z0-9]{17}$/

export interface VehicleFormValues {
  make: string
  model: string
  year: string
  mileage: string
  vin: string
  color: string
  description: string
}

export const emptyVehicleFormValues: VehicleFormValues = {
  make: '',
  model: '',
  year: '',
  mileage: '',
  vin: '',
  color: '',
  description: '',
}

const messages = localized({
  fr: {
    makeRequired: 'Le champ Marque est obligatoire.',
    makeTooLong: `La marque ne peut pas dépasser ${vehicleLimits.maxMakeLength} caractères.`,
    modelRequired: 'Le champ Modèle est obligatoire.',
    modelTooLong: `Le modèle ne peut pas dépasser ${vehicleLimits.maxModelLength} caractères.`,
    yearInvalid: (max: number) => `L’année doit être un entier compris entre ${vehicleLimits.minYear} et ${max}.`,
    mileageInvalid: 'Le kilométrage doit être un nombre entier positif.',
    vinLength: (length: number) => `Le VIN doit contenir ${vehicleLimits.vinLength} caractères (${length} saisis).`,
    vinCharset: 'Le VIN ne peut contenir que des lettres (sauf I, O et Q) et des chiffres.',
    colorTooLong: `La couleur ne peut pas dépasser ${vehicleLimits.maxColorLength} caractères.`,
    descriptionTooLong: `La description ne peut pas dépasser ${vehicleLimits.maxDescriptionLength} caractères.`,
  },
  en: {
    makeRequired: 'The Make field is required.',
    makeTooLong: `The make cannot exceed ${vehicleLimits.maxMakeLength} characters.`,
    modelRequired: 'The Model field is required.',
    modelTooLong: `The model cannot exceed ${vehicleLimits.maxModelLength} characters.`,
    yearInvalid: (max: number) => `The year must be a whole number between ${vehicleLimits.minYear} and ${max}.`,
    mileageInvalid: 'The mileage must be a positive whole number.',
    vinLength: (length: number) => `The VIN must contain ${vehicleLimits.vinLength} characters (${length} entered).`,
    vinCharset: 'The VIN can only contain letters (except I, O and Q) and digits.',
    colorTooLong: `The color cannot exceed ${vehicleLimits.maxColorLength} characters.`,
    descriptionTooLong: `The description cannot exceed ${vehicleLimits.maxDescriptionLength} characters.`,
  },
  es: {
    makeRequired: 'El campo Marca es obligatorio.',
    makeTooLong: `La marca no puede superar los ${vehicleLimits.maxMakeLength} caracteres.`,
    modelRequired: 'El campo Modelo es obligatorio.',
    modelTooLong: `El modelo no puede superar los ${vehicleLimits.maxModelLength} caracteres.`,
    yearInvalid: (max: number) => `El año debe ser un número entero entre ${vehicleLimits.minYear} y ${max}.`,
    mileageInvalid: 'El kilometraje debe ser un número entero positivo.',
    vinLength: (length: number) => `El VIN debe contener ${vehicleLimits.vinLength} caracteres (${length} ingresados).`,
    vinCharset: 'El VIN solo puede contener letras (excepto I, O y Q) y dígitos.',
    colorTooLong: `El color no puede superar los ${vehicleLimits.maxColorLength} caracteres.`,
    descriptionTooLong: `La descripción no puede superar los ${vehicleLimits.maxDescriptionLength} caracteres.`,
  },
})

function isInteger(value: string) {
  return /^-?\d+$/.test(value.trim())
}

export function validateVehicleInput(
  values: VehicleFormValues,
): Record<string, string> {
  const errors: Record<string, string> = {}
  const maxYear = new Date().getFullYear() + 1

  if (!values.make.trim()) {
    errors.make = messages.makeRequired
  } else if (values.make.trim().length > vehicleLimits.maxMakeLength) {
    errors.make = messages.makeTooLong
  }

  if (!values.model.trim()) {
    errors.model = messages.modelRequired
  } else if (values.model.trim().length > vehicleLimits.maxModelLength) {
    errors.model = messages.modelTooLong
  }

  const year = values.year.trim()
  if (!isInteger(year) || Number(year) < vehicleLimits.minYear || Number(year) > maxYear) {
    errors.year = messages.yearInvalid(maxYear)
  }

  const mileage = values.mileage.trim()
  if (!isInteger(mileage) || Number(mileage) < 0) {
    errors.mileage = messages.mileageInvalid
  }

  const vin = values.vin.trim()
  if (vin.length > 0) {
    if (vin.length !== vehicleLimits.vinLength) {
      errors.vin = messages.vinLength(vin.length)
    } else if (!vinPattern.test(vin.toUpperCase())) {
      errors.vin = messages.vinCharset
    }
  }

  if (values.color.trim().length > vehicleLimits.maxColorLength) {
    errors.color = messages.colorTooLong
  }

  if (values.description.trim().length > vehicleLimits.maxDescriptionLength) {
    errors.description = messages.descriptionTooLong
  }

  return errors
}

export function toVehicleInput(values: VehicleFormValues): VehicleInput {
  const vin = values.vin.trim()

  return {
    make: values.make.trim(),
    model: values.model.trim(),
    year: Number(values.year.trim()),
    mileage: Number(values.mileage.trim()),
    vin: vin ? vin.toUpperCase() : null,
    color: values.color.trim() || null,
    description: values.description.trim() || null,
  }
}
