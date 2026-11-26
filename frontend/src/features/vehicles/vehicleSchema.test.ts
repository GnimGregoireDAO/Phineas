import { describe, expect, it } from 'vitest'
import {
  emptyVehicleFormValues,
  toVehicleInput,
  validateVehicleInput,
  vehicleLimits,
} from './vehicleSchema'

function validValues() {
  return {
    ...emptyVehicleFormValues,
    make: 'Honda',
    model: 'Civic',
    year: '2022',
    mileage: '38450',
    vin: 'HGCD5F7K0MR123456',
    color: 'Gris météore',
    description: 'Un seul propriétaire.',
  }
}

describe('validateVehicleInput', () => {
  it('accepts a complete valid vehicle', () => {
    expect(validateVehicleInput(validValues())).toEqual({})
  })

  it('rejects an empty make', () => {
    const errors = validateVehicleInput({ ...validValues(), make: '   ' })
    expect(errors.make).toBeDefined()
  })

  it(`rejects a make longer than ${vehicleLimits.maxMakeLength} characters`, () => {
    const errors = validateVehicleInput({ ...validValues(), make: 'x'.repeat(101) })
    expect(errors.make).toBeDefined()
  })

  it('rejects an empty model', () => {
    const errors = validateVehicleInput({ ...validValues(), model: '' })
    expect(errors.model).toBeDefined()
  })

  it('rejects a year before the minimum', () => {
    const errors = validateVehicleInput({ ...validValues(), year: '1885' })
    expect(errors.year).toBeDefined()
  })

  it('rejects a non-numeric year', () => {
    const errors = validateVehicleInput({ ...validValues(), year: 'deux-mille' })
    expect(errors.year).toBeDefined()
  })

  it('rejects a negative mileage', () => {
    const errors = validateVehicleInput({ ...validValues(), mileage: '-1' })
    expect(errors.mileage).toBeDefined()
  })

  it('rejects a decimal mileage', () => {
    const errors = validateVehicleInput({ ...validValues(), mileage: '12,5' })
    expect(errors.mileage).toBeDefined()
  })

  it('accepts an empty VIN', () => {
    const errors = validateVehicleInput({ ...validValues(), vin: '' })
    expect(errors.vin).toBeUndefined()
  })

  it('rejects a VIN shorter than 17 characters', () => {
    const errors = validateVehicleInput({ ...validValues(), vin: 'HGCD5F7K0MR12345' })
    expect(errors.vin).toContain('16')
  })

  it('rejects a VIN containing an invalid letter', () => {
    const errors = validateVehicleInput({ ...validValues(), vin: 'IGCD5F7K0MR123456' })
    expect(errors.vin).toBeDefined()
  })

  it(`rejects a colour longer than ${vehicleLimits.maxColorLength} characters`, () => {
    const errors = validateVehicleInput({ ...validValues(), color: 'c'.repeat(51) })
    expect(errors.color).toBeDefined()
  })

  it(`rejects a description longer than ${vehicleLimits.maxDescriptionLength} characters`, () => {
    const errors = validateVehicleInput({ ...validValues(), description: 'd'.repeat(2001) })
    expect(errors.description).toBeDefined()
  })
})

describe('toVehicleInput', () => {
  it('upper-cases the VIN and trims optional fields', () => {
    const input = toVehicleInput({
      ...validValues(),
      vin: ' hgcd5f7k0mr123456 ',
      color: '  Gris météore  ',
    })

    expect(input.vin).toBe('HGCD5F7K0MR123456')
    expect(input.color).toBe('Gris météore')
    expect(input.year).toBe(2022)
    expect(input.mileage).toBe(38450)
  })

  it('turns blank optional fields into null', () => {
    const input = toVehicleInput({ ...validValues(), vin: '', color: '', description: ' ' })

    expect(input.vin).toBeNull()
    expect(input.color).toBeNull()
    expect(input.description).toBeNull()
  })
})
