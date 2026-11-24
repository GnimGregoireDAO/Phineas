import { describe, expect, it } from 'vitest'
import { clientLimits, toClientInput, validateClientInput, type ClientFormValues } from './clientSchema'

const valid: ClientFormValues = {
    name: 'Client Alpha',
    email: 'alpha@example.com',
    phone: '+1 (514) 555-0000',
    address: '1 rue Exemple',
}

describe('validateClientInput', () => {
    it('accepts a valid client', () => {
        expect(validateClientInput(valid)).toEqual({})
    })

    it('requires a name and a valid e-mail', () => {
        const errors = validateClientInput({ ...valid, name: '  ', email: 'pas-un-courriel' })

        expect(errors.name).toBe('Le nom est obligatoire.')
        expect(errors.email).toBe('Le courriel n’est pas valide.')
    })

    it('rejects letters in the phone number', () => {
        expect(validateClientInput({ ...valid, phone: '514-ABC-0000' }).phone).toBeDefined()
    })

    it('enforces the length limits', () => {
        const errors = validateClientInput({
            name: 'a'.repeat(clientLimits.maxNameLength + 1),
            email: `${'a'.repeat(clientLimits.maxEmailLength)}@example.com`,
            phone: '1'.repeat(clientLimits.maxPhoneLength + 1),
            address: 'a'.repeat(clientLimits.maxAddressLength + 1),
        })

        expect(Object.keys(errors).sort()).toEqual(['address', 'email', 'name', 'phone'])
    })

    it('allows empty optional fields', () => {
        expect(validateClientInput({ ...valid, phone: '', address: '' })).toEqual({})
    })
})

describe('toClientInput', () => {
    it('trims, lower-cases the e-mail and turns blanks into null', () => {
        expect(
            toClientInput({ name: ' Client Alpha ', email: ' Alpha@Example.COM ', phone: '  ', address: '' }),
        ).toEqual({ name: 'Client Alpha', email: 'alpha@example.com', phone: null, address: null })
    })
})