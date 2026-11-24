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

const messages = {
  makeRequired: 'Le champ Marque est obligatoire.',
  makeTooLong: `La marque ne peut pas dépasser ${vehicleLimits.maxMakeLength} caractères.`,
  modelRequired: 'Le champ Modèle est obligatoire.',
  modelTooLong: `Le modèle ne peut pas dépasser ${vehicleLimits.maxModelLength} caractères.`,
  yearInvalid: (max: number) =>
    `L’année doit être un entier compris entre ${vehicleLimits.minYear} et ${max}.`,
  mileageInvalid: 'Le kilométrage doit être un nombre entier positif.',
  vinLength: (length: number) =>
    `Le VIN doit contenir ${vehicleLimits.vinLength} caractères (${length} saisis).`,
  vinCharset:
    'Le VIN ne peut contenir que des lettres (sauf I, O et Q) et des chiffres.',
  colorTooLong: `La couleur ne peut pas dépasser ${vehicleLimits.maxColorLength} caractères.`,
  descriptionTooLong: `La description ne peut pas dépasser ${vehicleLimits.maxDescriptionLength} caractères.`,
}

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
