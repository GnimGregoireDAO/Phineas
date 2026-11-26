import { describe, expect, it } from 'vitest'
import { emptyTransactionFormValues, toTransactionInput, validateTransactionInput } from './transactionSchema'

const direct = { ...emptyTransactionFormValues({ clientId: 'c1', vehicleId: 'v1' }), amount: '25 000,50' }

describe('transactionSchema', () => {
  it('accepts a direct sale and converts the French decimal amount', () => {
    expect(validateTransactionInput(direct)).toEqual({})
    expect(toTransactionInput(direct)).toEqual({
      clientId: 'c1',
      vehicleId: 'v1',
      kind: 'Direct',
      amount: 25000.5,
      financing: null,
    })
  })

  it('requires the client, the vehicle and a positive amount with at most two decimals', () => {
    expect(validateTransactionInput(emptyTransactionFormValues())).toMatchObject({
      clientId: 'Choisissez un client.',
      vehicleId: 'Choisissez un véhicule.',
      amount: 'Entrez un montant valide.',
    })
    expect(validateTransactionInput({ ...direct, amount: '10.123' }).amount).toBe(
      'Le montant ne peut pas avoir plus de deux décimales.',
    )
    expect(validateTransactionInput({ ...direct, amount: '0' }).amount).toBe('Le montant doit être supérieur à 0.')
  })

  it('validates the financing terms like the API', () => {
    const errors = validateTransactionInput({
      ...direct,
      amount: '10000',
      kind: 'Financing',
      downPayment: '10000',
      termMonths: '121',
      interestRate: '101',
      lender: '  ',
    })

    expect(errors).toEqual({
      downPayment: 'La mise de fonds doit être inférieure au montant total.',
      termMonths: 'La durée doit être un nombre entier entre 1 et 120 mois.',
      interestRate: 'Le taux doit être entre 0 et 100 %.',
      lender: 'Le prêteur est obligatoire.',
    })
  })

  it('sends the financing terms for a financing transaction', () => {
    const values = {
      ...direct,
      amount: '30000',
      kind: 'Financing' as const,
      downPayment: '5000',
      termMonths: '60',
      interestRate: '6,99',
      lender: ' Banque Exemple ',
    }

    expect(validateTransactionInput(values)).toEqual({})
    expect(toTransactionInput(values).financing).toEqual({
      downPayment: 5000,
      termMonths: 60,
      interestRate: 6.99,
      lender: 'Banque Exemple',
    })
  })
})